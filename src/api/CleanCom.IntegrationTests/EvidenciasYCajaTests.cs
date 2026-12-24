using System.Net;
using System.Text.Json;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// Evidencias y caja (docs/pantallas/oficina/evidencias-y-caja.md) over a real SQL Server: a chofer's day with one
/// visit paid in cash and a photo far from the parada, the shift closed declaring less cash, and the office closing
/// the corte.
/// </summary>
[Collection("api")]
public class EvidenciasYCajaTests(ApiFactory api)
{
    [Fact]
    public async Task The_office_sees_the_visits_and_closes_the_corte_with_its_differences()
    {
        var admin = await api.AdminAsync();
        var (chofer, rutaId, today) = await DayAsync("CAJA", "chofer.caja", "NY9003B");
        await chofer.PostOkAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 20_000 });
        await chofer.PostOkAsync("/chofer/turno/cerrar", new
        {
            km = 20_080,
            declared = new[] { new { formaPagoId = 1, amount = 330m } },
            notes = "Di $20 de cambio de más",
        });

        // Visits: the cash visit with its photo marked outside the radius.
        var visitas = await admin.GetOkAsync($"/visitas?desde={today:yyyy-MM-dd}&hasta={today:yyyy-MM-dd}&ruta={rutaId}");
        var row = Assert.Single(visitas.GetProperty("rows").EnumerateArray());
        Assert.Equal("Efectivo", row.GetProperty("formaPago").GetString());
        Assert.Equal(350m, row.GetProperty("paymentAmount").GetDecimal());
        Assert.True(Assert.Single(row.GetProperty("photos").EnumerateArray()).GetProperty("outsideRadius").GetBoolean());
        var totals = visitas.GetProperty("totals");
        Assert.Equal(1, totals.GetProperty("done").GetInt32());
        Assert.Equal(350m, totals.GetProperty("collected").GetDecimal());
        Assert.Equal(1, totals.GetProperty("outsideRadius").GetInt32());
        var tarjeta = await admin.GetOkAsync($"/visitas?desde={today:yyyy-MM-dd}&ruta={rutaId}&formaPago=2");
        Assert.Equal(0, tarjeta.GetProperty("rowCount").GetInt32());

        var excel = await admin.GetAsync($"/visitas/exportar?desde={today:yyyy-MM-dd}&ruta={rutaId}");
        Assert.Equal(HttpStatusCode.OK, excel.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", excel.Content.Headers.ContentType?.MediaType);
        var bytes = await excel.Content.ReadAsByteArrayAsync();
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);

        // Corte: $350 recorded, $330 declared.
        var corte = await CorteAsync(admin, today);
        Assert.Equal("PorRevisar", corte.GetProperty("state").GetString());
        var efectivo = corte.GetProperty("lines").EnumerateArray().Single(l => l.GetProperty("formaPago").GetString() == "Efectivo");
        Assert.Equal(-20m, efectivo.GetProperty("vsRegistered").GetDecimal());
        Assert.True(corte.GetProperty("hasDifference").GetBoolean());
        var corteId = corte.GetProperty("corteId").GetInt32();

        var pos = new[] { new { formaPagoId = 1, amount = (decimal?)350m } };
        var withoutNote = await admin.PostJsonAsync($"/cortes/{corteId}/cerrar", new { pos, notes = (string?)null });
        Assert.Contains("anota qué pasó", (await withoutNote.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        await admin.PostOkAsync($"/cortes/{corteId}/cerrar", new { pos, notes = "Se le descuentan $20." });

        corte = await CorteAsync(admin, today);
        Assert.Equal("Cerrado", corte.GetProperty("state").GetString());
        Assert.Equal($"CC-{today:yyyyMMdd}-CAJA", corte.GetProperty("folio").GetString());
        Assert.False(string.IsNullOrEmpty(corte.GetProperty("closedBy").GetString()));
        efectivo = corte.GetProperty("lines").EnumerateArray().Single(l => l.GetProperty("formaPago").GetString() == "Efectivo");
        Assert.Equal(-20m, efectivo.GetProperty("vsPos").GetDecimal());
        var again = await admin.PostJsonAsync($"/cortes/{corteId}/cerrar", new { pos, notes = "otra vez" });
        await again.ReadProblemAsync(HttpStatusCode.BadRequest);

        // Reopening needs the special permission (SuperUser has it) and a reason.
        var noReason = await admin.PostJsonAsync($"/cortes/{corteId}/reabrir", new { reason = "" });
        await noReason.ReadProblemAsync(HttpStatusCode.BadRequest);
        await admin.PostOkAsync($"/cortes/{corteId}/reabrir", new { reason = "Se capturó mal el punto de venta." });
        corte = await CorteAsync(admin, today);
        Assert.Equal("PorRevisar", corte.GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, corte.GetProperty("folio").ValueKind);
        Assert.Equal("Se capturó mal el punto de venta.", corte.GetProperty("reopenReason").GetString());
        Assert.False(string.IsNullOrEmpty(corte.GetProperty("reopenedBy").GetString()));
        await admin.PostOkAsync($"/cortes/{corteId}/cerrar", new { pos, notes = "Se le descuentan $20." });
        Assert.Equal("Cerrado", (await CorteAsync(admin, today)).GetProperty("state").GetString());
    }

    [Fact]
    public async Task The_office_closes_a_shift_the_chofer_left_open_only_with_the_permission()
    {
        var admin = await api.AdminAsync();
        var (chofer, _, today) = await DayAsync("CAJB", "chofer.cajb", "NY9004B");
        await chofer.PostOkAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 20_000 });
        var rutaDiaId = (await CorteAsync(admin, today, "CAJB")).GetProperty("rutaDiaId").GetInt32();
        var declared = new[] { new { formaPagoId = 1, amount = 350m } };

        // A role without the special permission (Gerencia sees Evidencias y caja) cannot.
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Gerente Pruebas",
            userName = "gerencia.caja",
            email = (string?)null,
            phone = (string?)null,
            role = "Gerencia",
            initialPassword = "Gerencia.Inicial2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var gerencia = api.WithToken(await api.SignInOfficeAsync("gerencia.caja", "Gerencia.Inicial2026", "Gerencia.Pruebas2026"));
        var forbidden = await gerencia.PostJsonAsync($"/rutas/dia/{rutaDiaId}/turno/cerrar", new { km = (int?)null, declared, notes = "x" });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var withoutNote = await admin.PostJsonAsync($"/rutas/dia/{rutaDiaId}/turno/cerrar", new { km = (int?)null, declared, notes = "" });
        await withoutNote.ReadProblemAsync(HttpStatusCode.BadRequest);
        await admin.PostOkAsync($"/rutas/dia/{rutaDiaId}/turno/cerrar", new { km = (int?)null, declared, notes = "El chofer olvidó cerrar su turno." });

        var corte = await CorteAsync(admin, today, "CAJB");
        Assert.Equal("PorRevisar", corte.GetProperty("state").GetString());
        Assert.False(string.IsNullOrEmpty(corte.GetProperty("shiftClosedBy").GetString()));
        Assert.Equal(JsonValueKind.Null, corte.GetProperty("endKm").ValueKind);
        // The chofer's day is closed: the app shows it and no longer works the paradas.
        var shift = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("shift");
        Assert.NotEqual(JsonValueKind.Null, shift.GetProperty("endedAt").ValueKind);
        var twice = await admin.PostJsonAsync($"/rutas/dia/{rutaDiaId}/turno/cerrar", new { km = (int?)null, declared, notes = "otra vez" });
        await twice.ReadProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Operacion_edits_the_formas_de_pago_and_a_turned_off_one_still_counts_in_the_corte()
    {
        var admin = await api.AdminAsync();
        var activas = (await admin.GetOkAsync("/formas-pago?activas=true")).EnumerateArray().Select(f => f.GetProperty("name").GetString()).ToList();
        Assert.Equal(["Efectivo", "Tarjeta de crédito", "Tarjeta de débito", "CoDi", "Transferencia"], activas.Take(5));
        Assert.DoesNotContain("Tarjeta", activas);

        var vales = await admin.PostOkAsync("/formas-pago", new { name = "Vales de despensa", sortOrder = 70, active = true });
        var valesId = vales.GetProperty("id").GetInt32();
        var twice = await admin.PostJsonAsync("/formas-pago", new { name = "vales de despensa", sortOrder = 80, active = true });
        await twice.ReadProblemAsync(HttpStatusCode.Conflict);

        // The chofer gets the active ones with the ruta, to charge without signal.
        var (chofer, _, today) = await DayAsync("CAJC", "chofer.cajc", "NY9005B");
        var formas = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("formasPago").EnumerateArray().Select(f => f.GetProperty("id").GetInt32()).ToList();
        Assert.Contains(valesId, formas);
        Assert.DoesNotContain(6, formas);

        // Turned off, it leaves the lists; what was recorded with it keeps its name.
        await admin.PutOkAsync($"/formas-pago/{valesId}", new { name = "Vales de despensa", sortOrder = 70, active = false });
        Assert.DoesNotContain(valesId, (await admin.GetOkAsync("/formas-pago?activas=true")).EnumerateArray().Select(f => f.GetProperty("id").GetInt32()));
        Assert.Contains(valesId, (await admin.GetOkAsync("/formas-pago")).EnumerateArray().Select(f => f.GetProperty("id").GetInt32()));

        // A payment made with the old "Tarjeta" (turned off) still shows in the corte; the other turned-off one does not.
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
            var paradaId = await db.Paradas.Where(p => p.RutaDia!.Ruta!.Code == "CAJC").Select(p => p.Id).SingleAsync();
            db.ReferencePayments.Add(new ReferencePayment { ParadaId = paradaId, FormaPagoId = 6, Amount = 120 });
            await db.SaveChangesAsync();
        }
        var lines = (await CorteAsync(admin, today, "CAJC")).GetProperty("lines").EnumerateArray().ToList();
        Assert.Equal(120m, lines.Single(l => l.GetProperty("formaPago").GetString() == "Tarjeta").GetProperty("registered").GetDecimal());
        Assert.DoesNotContain(lines, l => l.GetProperty("formaPagoId").GetInt32() == valesId);
        Assert.Contains(lines, l => l.GetProperty("formaPago").GetString() == "CoDi");
    }

    private static async Task<System.Text.Json.JsonElement> CorteAsync(HttpClient admin, DateOnly day, string code = "CAJA") =>
        (await admin.GetOkAsync($"/cortes?fecha={day:yyyy-MM-dd}")).GetProperty("cortes").EnumerateArray()
            .Single(c => c.GetProperty("rutaCode").GetString() == code);

    /// <summary>
    /// Ruta CAJA today with its chofer and unidad, and one visit already closed: paid $350 in cash with a photo taken
    /// 450 m from the parada. The visit is written straight to the database: the chofer app is not the subject.
    /// </summary>
    private async Task<(HttpClient Chofer, int RutaId, DateOnly Today)> DayAsync(string code, string userName, string plate)
    {
        var admin = await api.AdminAsync();
        var ruta = await admin.PostOkAsync("/rutas", new { code, name = $"Ruta {code}", color = "#8e24aa", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = true });
        var rutaId = ruta.GetProperty("id").GetInt32();
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = $"Chofer {code}",
            userName,
            email = (string?)null,
            phone = (string?)null,
            role = "Chofer",
            initialPassword = "Chofer.Inicial2026",
            operadorId = (int?)null,
            createOperador = true,
            usualRutaId = rutaId,
        });
        var unidad = await admin.PostOkAsync("/unidades", new
        {
            plate, brand = "Nissan", model = "NV200", year = 2023, garmentCapacity = (int?)null, km = 20_000,
            serviceEveryKm = (int?)null, serviceEveryMonths = (int?)null, state = "Activa", notes = (string?)null,
        });

        using var scope = api.Services.CreateScope();
        var today = scope.ServiceProvider.GetRequiredService<IBusinessClock>().Today;
        await admin.PutOkAsync($"/rutas/{rutaId}/dias/{today:yyyy-MM-dd}/unidad", new { unidadId = unidad.GetProperty("card").GetProperty("id").GetInt32(), confirm = true });
        var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
        var rutaDia = await db.RutaDias.SingleAsync(d => d.RutaId == rutaId && d.Date == today);
        var at = BusinessTime.ToUtc(today, new TimeOnly(0, 30));
        var parada = new Parada
        {
            RutaDiaId = rutaDia.Id,
            Kind = ParadaKind.Insumos,
            Title = "Bobinas a Leones",
            State = ParadaState.Realizada,
            EnCaminoAt = at,
            ArrivedAt = at,
            ClosedAt = at,
        };
        parada.Evidence.Add(new Evidence { Kind = EvidenceKind.Foto, FilePath = "evidencias/prueba.jpg", ContentType = "image/jpeg", SizeBytes = 10, TakenAt = at, DistanceMeters = 450 });
        db.Paradas.Add(parada);
        await db.SaveChangesAsync();
        db.ReferencePayments.Add(new ReferencePayment { ParadaId = parada.Id, FormaPagoId = 1, Amount = 350 });
        await db.SaveChangesAsync();

        var chofer = api.WithToken(await api.SignInOfficeAsync(userName, "Chofer.Inicial2026", "Chofer.Pruebas2026"));
        return (chofer, rutaId, today);
    }
}
