using System.Net.Http.Json;
using System.Text.Json;
using CleanCom.Application.Common;
using CleanCom.Application.Rutas;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetTopologySuite.Geometries;

namespace CleanCom.IntegrationTests;

/// <summary>
/// docs/03-reglas-de-negocio.md, Rutas y optimización, rule 5: before the shift the ruta orders itself when its paradas
/// change, every ruta of the day is optimized at Ruta.OptimizacionHora with a notice in the bell, and during the shift
/// only a suggested order is offered, which Logística applies or discards.
/// </summary>
[Collection("api")]
public class RutaAutoOptimizeTests(ApiFactory api)
{
    private const double LeonesLat = 19.3608092;
    private const double LeonesLng = -99.1968494;

    [Fact]
    public async Task Before_the_shift_the_ruta_orders_itself_and_the_daily_run_tells_the_bell()
    {
        var day = WorkingDay(20);
        api.Clock.MoveTo(day, new TimeOnly(6, 30));
        var (rutaId, rutaDiaId, _) = await RutaAsync("RAUTO1", day, [("Norte", 5), ("Sur", -5), ("Norte lejos", 6)]);
        try
        {
            var admin = await api.AdminNowAsync();
            // Added in Rutas: ordered at once.
            var plan = await PlanAsync(admin, day, rutaId);
            Assert.True(plan.GetProperty("optimized").GetBoolean());
            Assert.DoesNotContain(Alerts(plan), a => a.Contains("sin acomodar"));

            // Added elsewhere (agenda, invitado app, paradas fijas): the job orders it on its next run.
            await AddParadaInDatabaseAsync(rutaDiaId, "Agendada", 5.5);
            Assert.Contains(Alerts(await PlanAsync(admin, day, rutaId)), a => a.Contains("1 parada(s) nueva(s) sin acomodar"));
            var result = await RunAsync();
            Assert.True(result.Reordered >= 1);
            Assert.True((await PlanAsync(admin, day, rutaId)).GetProperty("optimized").GetBoolean());
            Assert.Empty(await NoticesAsync(rutaDiaId));

            // 7:05 with the daily run off: nothing; the reorder on changes still works.
            api.Clock.MoveTo(day, new TimeOnly(7, 5));
            await SwitchAsync("Ruta.OptimizacionDiaria", false);
            await AddParadaInDatabaseAsync(rutaDiaId, "Agendada 2", -3);
            Assert.True((await RunAsync()).Reordered >= 1);
            Assert.Empty(await NoticesAsync(rutaDiaId));

            // On: the daily run optimizes it once and says so in the bell (no chofer: to review).
            await SwitchAsync("Ruta.OptimizacionDiaria", true);
            await RunAsync();
            await RunAsync();
            var notice = Assert.Single(await NoticesAsync(rutaDiaId));
            Assert.Equal(AvisoOficinaKind.RutaPorRevisar, notice.Kind);
            Assert.StartsWith("Ruta RAUTO1 optimizada automáticamente, pero hay que revisarla: Sin chofer asignado.", notice.Text);
            var bell = (await (await api.AdminNowAsync()).GetOkAsync("/avisos-oficina")).GetProperty("avisos").EnumerateArray()
                .Single(a => a.GetProperty("id").GetInt32() == notice.Id);
            Assert.Equal(day.ToString("yyyy-MM-dd"), bell.GetProperty("rutaDate").GetString());
        }
        finally
        {
            await SwitchAsync("Ruta.OptimizacionDiaria", true);
            api.Clock.Reset();
            await DeactivateAsync(rutaId);
        }
    }

    [Fact]
    public async Task During_the_shift_a_change_only_suggests_and_Logistica_applies_or_discards_it()
    {
        var day = WorkingDay(21);
        api.Clock.MoveTo(day, new TimeOnly(10, 0));
        var (rutaId, rutaDiaId, ids) = await RutaAsync("RAUTO2", day, [("Norte", 5), ("Sur", -5), ("Norte lejos", 6)]);
        try
        {
            var admin = await api.AdminNowAsync();
            // The chofer started at 9:00 with a bad order (north, south, far north).
            await using (var scope = api.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
                var rutaDia = await db.RutaDias.SingleAsync(d => d.Id == rutaDiaId);
                rutaDia.ShiftStartedAt = BusinessTime.ToUtc(day, new TimeOnly(9, 0));
                foreach (var parada in await db.Paradas.Where(p => p.RutaDiaId == rutaDiaId).ToListAsync())
                {
                    parada.Position = ids.IndexOf(parada.Id) + 1;
                }
                await db.SaveChangesAsync();
            }

            // The daily run comes late: it does not touch a ruta already on shift and leaves it to review.
            await RunAsync();
            var started = Assert.Single(await NoticesAsync(rutaDiaId));
            Assert.Equal(AvisoOficinaKind.RutaPorRevisar, started.Kind);
            Assert.Contains("no se optimizó automáticamente porque el chofer ya había iniciado el turno a las 9:00", started.Text);
            Assert.Equal(ids, Order(await PlanAsync(admin, day, rutaId)));

            // A new parada: the order does not change, Logística gets a suggestion.
            var added = await AddParadaInDatabaseAsync(rutaDiaId, "Nueva norte", 5.5);
            Assert.Equal(1, (await RunAsync()).Suggested);
            var plan = await PlanAsync(admin, day, rutaId);
            Assert.Equal([.. ids, added], Order(plan));
            var suggestion = plan.GetProperty("suggestion");
            Assert.StartsWith("Parada nueva: Nueva norte.", suggestion.GetProperty("text").GetString());
            Assert.Contains("Regreso estimado a las", suggestion.GetProperty("text").GetString());
            Assert.Equal(4, suggestion.GetProperty("paradas").GetArrayLength());
            var notice = Assert.Single(await NoticesAsync(rutaDiaId), n => n.Kind == AvisoOficinaKind.OrdenSugerido);
            Assert.Null(notice.AttendedAt);

            // Discarded: the ruta keeps its order and the notice is attended.
            plan = await (await admin.DeleteAsync($"/rutas/dia/{rutaDiaId}/orden-sugerido")).ReadOkAsync();
            Assert.Equal(JsonValueKind.Null, plan.GetProperty("suggestion").ValueKind);
            Assert.Equal([.. ids, added], Order(plan));
            Assert.NotNull(Assert.Single(await NoticesAsync(rutaDiaId), n => n.Kind == AvisoOficinaKind.OrdenSugerido).AttendedAt);
            Assert.Equal(0, (await RunAsync()).Suggested);

            // Another one: this time Logística applies it.
            var other = await AddParadaInDatabaseAsync(rutaDiaId, "Nueva sur", -4);
            Assert.Equal(1, (await RunAsync()).Suggested);
            var suggested = (await PlanAsync(admin, day, rutaId)).GetProperty("suggestion").GetProperty("paradas").EnumerateArray()
                .Select(p => p.GetProperty("id").GetInt32()).ToList();
            plan = await admin.PostOkAsync($"/rutas/dia/{rutaDiaId}/orden-sugerido");
            Assert.Equal(suggested, Order(plan));
            Assert.Contains(other, suggested);
            Assert.Equal(JsonValueKind.Null, plan.GetProperty("suggestion").ValueKind);
            Assert.All(await NoticesAsync(rutaDiaId), n => Assert.True(n.Kind != AvisoOficinaKind.OrdenSugerido || n.AttendedAt is not null));
            var gone = await admin.PostJsonAsync($"/rutas/dia/{rutaDiaId}/orden-sugerido");
            Assert.Contains("ya no tiene un orden sugerido", (await gone.ReadProblemAsync(System.Net.HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

            // Late to the next parada: with Ruta.SugerenciaPorRetraso off it is not even checked.
            await using (var scope = api.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
                var next = await db.Paradas.SingleAsync(p => p.Id == suggested[0]);
                next.EstimatedArrival = api.Clock.GetUtcNow().AddMinutes(-20);
                await db.SaveChangesAsync();
            }
            await SwitchAsync("Ruta.SugerenciaPorRetraso", false);
            await RunAsync();
            await using (var scope = api.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
                Assert.Null((await db.RutaDias.SingleAsync(d => d.Id == rutaDiaId)).LateCheckedParadaId);
            }

            // On: checked once; the order is already the best, so nothing is suggested.
            await SwitchAsync("Ruta.SugerenciaPorRetraso", true);
            Assert.Equal(0, (await RunAsync()).Suggested);
            await using (var scope = api.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
                Assert.Equal(suggested[0], (await db.RutaDias.SingleAsync(d => d.Id == rutaDiaId)).LateCheckedParadaId);
            }
        }
        finally
        {
            await SwitchAsync("Ruta.SugerenciaPorRetraso", true);
            api.Clock.Reset();
            await DeactivateAsync(rutaId);
        }
    }

    /// <summary>Turns a switch of Operación › Reglas on or off from now (the test clock).</summary>
    private async Task SwitchAsync(string key, bool on) =>
        await (await api.AdminNowAsync()).PutOkAsync("/configuracion", new { key, value = on ? "true" : "false", effectiveFrom = (DateTimeOffset?)null, note = "Prueba de la optimización automática" });

    private static DateOnly WorkingDay(int daysAhead)
    {
        var day = BusinessTime.Date(DateTimeOffset.UtcNow).AddDays(daysAhead);
        return day.DayOfWeek == DayOfWeek.Sunday ? day.AddDays(1) : day;
    }

    private async Task<AutoOptimizeResult> RunAsync()
    {
        await using var scope = api.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RutaAutoOptimizer>().RunAsync(CancellationToken.None);
    }

    private async Task<List<AvisoOficina>> NoticesAsync(int rutaDiaId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICleanComDbContext>().AvisosOficina.AsNoTracking()
            .Where(a => a.RutaDiaId == rutaDiaId).OrderBy(a => a.Id).ToListAsync();
    }

    private static async Task<JsonElement> PlanAsync(HttpClient admin, DateOnly day, int rutaId) =>
        (await admin.GetOkAsync($"/rutas/dia?fecha={day:yyyy-MM-dd}")).GetProperty("rutas").EnumerateArray()
            .Single(r => r.GetProperty("rutaId").GetInt32() == rutaId);

    private static List<string> Alerts(JsonElement plan) =>
        plan.GetProperty("alerts").EnumerateArray().Select(a => a.GetString()!).ToList();

    private static List<int> Order(JsonElement plan) =>
        plan.GetProperty("paradas").EnumerateArray().Select(p => p.GetProperty("id").GetInt32()).ToList();

    /// <summary>A parada saved without Rutas (as the agenda or the paradas fijas do), <paramref name="kmNorth"/> km north of Leones.</summary>
    private async Task<int> AddParadaInDatabaseAsync(int rutaDiaId, string title, double kmNorth)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
        var parada = new Parada
        {
            RutaDiaId = rutaDiaId,
            Kind = ParadaKind.Entrega,
            Category = ParadaCategory.Insumos,
            Title = title,
            AddressText = $"{title}, CDMX",
            Location = new Point(LeonesLng, LeonesLat + kmNorth / 111.2) { SRID = 4326 },
        };
        db.Paradas.Add(parada);
        await db.SaveChangesAsync();
        return parada.Id;
    }

    /// <summary>A new ruta with paradas de un día <c>km</c> north (negative: south) of Leones, added in Rutas.</summary>
    private async Task<(int RutaId, int RutaDiaId, List<int> Paradas)> RutaAsync(string code, DateOnly day, (string Name, double Km)[] paradas)
    {
        var admin = await api.AdminNowAsync();
        var ruta = await admin.PostOkAsync("/rutas", new { code, name = $"Ruta {code}", color = "#3949ab", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = true });
        var rutaId = ruta.GetProperty("id").GetInt32();
        var ids = new List<int>();
        JsonElement plan = default;
        foreach (var (name, km) in paradas)
        {
            plan = await admin.PostOkAsync("/paradas", new
            {
                rutaId, date = day, name, category = "Insumos", kind = "Entrega", turno = "CualquierHora", placement = "Automatica",
                carried = (string?)null, driverNotes = (string?)null,
                pasos = new[] { new { lugarId = (int?)null, address = $"{name}, CDMX", lat = LeonesLat + km / 111.2, lng = LeonesLng, mapsLink = (string?)null, kind = (string?)null, turno = (string?)null, before = (string?)null, activity = (string?)null, notes = (string?)null } },
            });
            ids.Add(plan.GetProperty("paradas").EnumerateArray().Select(p => p.GetProperty("id").GetInt32()).Except(ids).Single());
        }
        return (rutaId, plan.GetProperty("rutaDiaId").GetInt32(), ids);
    }

    /// <summary>The test rutas end inactive: other tests (KPIs) count on their ruta being the only active one.</summary>
    private async Task DeactivateAsync(int rutaId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICleanComDbContext>().Rutas.Where(r => r.Id == rutaId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Active, false));
    }
}
