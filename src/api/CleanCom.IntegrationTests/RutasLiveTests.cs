using System.Net.Http.Json;
using System.Text.Json;
using CleanCom.Application.Common;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// docs/pantallas/oficina/rutas.md, Actualización en vivo: every saved change to the plan of a ruta del día (by hand,
/// Optimizar, added or removed paradas) is pushed to the office (event "rutas"), so a second user's screen reloads
/// instead of showing an old order. Inside a transaction, only after the commit.
/// </summary>
[Collection("api")]
public class RutasLiveTests(ApiFactory api)
{
    [Fact]
    public async Task Moving_optimizing_and_removing_paradas_tell_the_office_which_ruta_and_day_changed()
    {
        var (rutaId, rutaDiaId, date, paradas) = await RutaWithParadasAsync("RLIVE1");
        var admin = await api.AdminAsync();
        try
        {
            // A move by hand and the order after it are one push.
            await PushedAsync(rutaDiaId, date, async () =>
                await (await admin.PatchAsync($"/paradas/{paradas[2]}", JsonContent.Create(new { position = 1, @fixed = false }, options: Http.Json))).ReadOkAsync());

            // Without the automatic optimization the move stays, so Optimizar puts it back (a save that changes nothing pushes nothing).
            await AutoOptimizeAsync(admin, false);
            await PushedAsync(rutaDiaId, date, async () =>
                await (await admin.PatchAsync($"/paradas/{paradas[2]}", JsonContent.Create(new { position = 1, @fixed = false }, options: Http.Json))).ReadOkAsync());
            await PushedAsync(rutaDiaId, date, () => admin.PostOkAsync($"/rutas/dia/{rutaDiaId}/optimizar"));
            await PushedAsync(rutaDiaId, date, async () => await (await admin.DeleteAsync($"/paradas/{paradas[0]}")).ReadOkAsync());

            // Reading the plan changes nothing: nothing is pushed.
            var before = api.Pushed.Rutas.Count;
            await admin.GetOkAsync($"/rutas/dia?fecha={date:yyyy-MM-dd}");
            Assert.DoesNotContain(api.Pushed.Rutas.Skip(before), c => c.RutaDiaIds.Contains(rutaDiaId));
        }
        finally
        {
            await AutoOptimizeAsync(admin, true);
            await DeactivateAsync(rutaId);
        }
    }

    private static Task AutoOptimizeAsync(HttpClient admin, bool on) =>
        admin.PutOkAsync("/configuracion", new { key = "Ruta.OptimizacionAutomatica", value = on ? "true" : "false", effectiveFrom = (DateTimeOffset?)null, note = "Prueba de Optimizar a mano" });

    [Fact]
    public async Task Inside_a_transaction_the_office_hears_after_the_commit_and_nothing_after_a_rollback()
    {
        var (rutaId, rutaDiaId, date, paradas) = await RutaWithParadasAsync("RLIVE2");
        try
        {
            foreach (var commit in new[] { false, true })
            {
                await using var scope = api.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
                var before = api.Pushed.Rutas.Count;
                await using var transaction = await db.Database.BeginTransactionAsync();
                var parada = await db.Paradas.SingleAsync(p => p.Id == paradas[1]);
                parada.PositionFixed = !parada.PositionFixed;
                await db.SaveChangesAsync();
                Assert.DoesNotContain(api.Pushed.Rutas.Skip(before), c => c.RutaDiaIds.Contains(rutaDiaId));

                if (commit)
                {
                    await transaction.CommitAsync();
                    var change = Assert.Single(api.Pushed.Rutas.Skip(before), c => c.RutaDiaIds.Contains(rutaDiaId));
                    Assert.Contains(date, change.Dates);
                }
                else
                {
                    await transaction.RollbackAsync();
                    Assert.DoesNotContain(api.Pushed.Rutas.Skip(before), c => c.RutaDiaIds.Contains(rutaDiaId));
                }
            }
        }
        finally
        {
            await DeactivateAsync(rutaId);
        }
    }

    /// <summary>Runs <paramref name="action"/> and checks that it pushed the ruta del día with its date.</summary>
    private async Task PushedAsync(int rutaDiaId, DateOnly date, Func<Task<JsonElement>> action)
    {
        var before = api.Pushed.Rutas.Count;
        await action();
        var change = Assert.Single(api.Pushed.Rutas.Skip(before), c => c.RutaDiaIds.Contains(rutaDiaId));
        Assert.Contains(date, change.Dates);
    }

    /// <summary>The test rutas end inactive: other tests (KPIs) count on their ruta being the only active one.</summary>
    private async Task DeactivateAsync(int rutaId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICleanComDbContext>().Rutas.Where(r => r.Id == rutaId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Active, false));
    }

    /// <summary>A new ruta with three paradas de un día around Leones, on a coming working day.</summary>
    private async Task<(int RutaId, int RutaDiaId, DateOnly Date, List<int> Paradas)> RutaWithParadasAsync(string code)
    {
        var admin = await api.AdminAsync();
        var ruta = await admin.PostOkAsync("/rutas", new { code, name = $"Ruta {code}", color = "#3949ab", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = true });
        var rutaId = ruta.GetProperty("id").GetInt32();
        var day = BusinessTime.Date(DateTimeOffset.UtcNow).AddDays(10);
        if (day.DayOfWeek == DayOfWeek.Sunday)
        {
            day = day.AddDays(1);
        }
        JsonElement plan = default;
        foreach (var (name, lat, lng) in new[] { ("Insumos norte", 0.03, 0.0), ("Insumos oriente", 0.0, 0.04), ("Insumos sur", -0.02, 0.01) })
        {
            plan = await admin.PostOkAsync("/paradas", new
            {
                rutaId, date = day, name, category = "Insumos", kind = "Entrega", turno = "CualquierHora", placement = "Automatica",
                carried = (string?)null, driverNotes = (string?)null,
                pasos = new[] { new { lugarId = (int?)null, address = $"{name}, CDMX", lat = 19.3608092 + lat, lng = -99.1968494 + lng, mapsLink = (string?)null, kind = (string?)null, turno = (string?)null, before = (string?)null, activity = (string?)null, notes = (string?)null } },
            });
        }
        var ids = plan.GetProperty("paradas").EnumerateArray().Select(p => p.GetProperty("id").GetInt32()).ToList();
        return (rutaId, plan.GetProperty("rutaDiaId").GetInt32(), day, ids);
    }
}
