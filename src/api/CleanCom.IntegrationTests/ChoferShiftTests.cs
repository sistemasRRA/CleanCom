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
/// Inicio and fin de turno and fallas of the unidad in the chofer app (docs/pantallas/apps/chofer.md) over a real
/// SQL Server: a chofer of their own ruta and a unidad the office assigns to it today.
/// </summary>
[Collection("api")]
public class ChoferShiftTests(ApiFactory api)
{
    [Fact]
    public async Task A_shift_records_the_km_of_the_unidad_and_the_declared_payments()
    {
        var (chofer, rutaId, unidadId, plate) = await ChoferAsync("TURNO", "chofer.turno", "NY9001B", 45_200);
        var admin = await api.AdminAsync();

        // The unidad is always the office's: without it the shift does not start.
        var shift = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("shift");
        Assert.Equal(JsonValueKind.Null, shift.GetProperty("unidad").ValueKind);
        var missing = await chofer.PostJsonAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 45_210 });
        Assert.Contains("Oficina no te ha asignado unidad", (await missing.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        var paradaId = await AssignAndAddParadaAsync(rutaId, unidadId);
        shift = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("shift");
        Assert.Equal(plate, shift.GetProperty("unidad").GetProperty("plate").GetString());

        // The shift is required before working the paradas.
        var early = await chofer.PostJsonAsync($"/chofer/paradas/{paradaId}/en-camino", new { lat = (double?)null, lng = (double?)null });
        Assert.Contains("Inicia tu turno", (await early.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

        // Lower than the unidad is rejected; one digit more asks to confirm.
        var lower = await chofer.PostJsonAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 45_150 });
        Assert.Contains("45,200 km", (await lower.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        var typo = await chofer.PostJsonAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 452_100 });
        await typo.ReadProblemAsync(HttpStatusCode.Conflict);

        var started = await chofer.PostOkAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 45_210, localId = "turno-inicio-1" });
        shift = started.GetProperty("shift");
        Assert.Equal(45_210, shift.GetProperty("startKm").GetInt32());
        Assert.Equal($"Turno iniciado con la unidad {plate}.", started.GetProperty("message").GetString());
        // A resend after losing signal is answered without an error; starting again is not.
        await chofer.PostOkAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 45_210, localId = "turno-inicio-1" });
        var again = await chofer.PostJsonAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 45_220, localId = "turno-inicio-2" });
        Assert.Contains("Ya iniciaste tu turno", (await again.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        Assert.Equal(45_210, (await admin.GetOkAsync($"/unidades/{unidadId}")).GetProperty("card").GetProperty("km").GetInt32());
        await chofer.PostOkAsync($"/chofer/paradas/{paradaId}/en-camino", new { lat = (double?)null, lng = (double?)null });

        var declared = new[] { new { method = "Efectivo", amount = 350m }, new { method = "Tarjeta", amount = 0m } };
        var below = await chofer.PostJsonAsync("/chofer/turno/cerrar", new { checklist = await chofer.ChecklistAsync("Fin"), km = 45_200, declared });
        await below.ReadProblemAsync(HttpStatusCode.BadRequest);
        // A long shift and the parada still open are asked together.
        var longShift = await chofer.PostJsonAsync("/chofer/turno/cerrar", new { checklist = await chofer.ChecklistAsync("Fin"), km = 45_700, declared });
        var question = (await longShift.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("detail").GetString();
        Assert.Contains("Recorriste 490 km", question);
        Assert.Contains("Te queda 1 parada sin cerrar", question);

        var ended = await chofer.PostOkAsync("/chofer/turno/cerrar", new { checklist = await chofer.ChecklistAsync("Fin"), km = 45_700, declared, notes = "Faltan $20 de cambio", confirm = true, localId = "turno-fin-1" });
        shift = ended.GetProperty("shift");
        Assert.Equal(45_700, shift.GetProperty("endKm").GetInt32());
        var efectivo = shift.GetProperty("declared").EnumerateArray().Single(d => d.GetProperty("method").GetString() == "Efectivo");
        Assert.Equal(350m, efectivo.GetProperty("amount").GetDecimal());
        await chofer.PostOkAsync("/chofer/turno/cerrar", new { checklist = await chofer.ChecklistAsync("Fin"), km = 45_700, declared, confirm = true, localId = "turno-fin-1" });
        Assert.Equal(45_700, (await admin.GetOkAsync($"/unidades/{unidadId}")).GetProperty("card").GetProperty("km").GetInt32());
    }

    [Fact]
    public async Task A_falla_reported_from_the_app_stays_open_in_Unidades_once()
    {
        var (chofer, rutaId, unidadId, _) = await ChoferAsync("FALLA", "chofer.falla", "NY9002B", 10_000);
        var admin = await api.AdminAsync();

        // Before the office assigns a unidad there is nothing to report on.
        var early = await chofer.PostAsync("/chofer/fallas", Form("No enciende la luz de freno", "Media", "falla-0"));
        await early.ReadProblemAsync(HttpStatusCode.BadRequest);

        await AssignAndAddParadaAsync(rutaId, unidadId);
        await chofer.PostOkAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 10_050 });
        // The Falla rule emails this address (Correo channel).
        var rule = (await admin.GetOkAsync("/avisos-flota/reglas")).EnumerateArray().First(r => r.GetProperty("event").GetString() == "Falla");
        object Rule(string recipients, string channels) =>
            new { @event = "Falla", daysBefore = rule.GetProperty("daysBefore").GetString(), recipients, channels };
        await admin.PutOkAsync("/avisos-flota/reglas", new[] { Rule("falla.pruebas@example.com", "Correo,Web") });
        try
        {
            var reported = await (await chofer.PostAsync("/chofer/fallas", Form("No enciende la luz de freno", "Media", "falla-1"))).ReadOkAsync();
            Assert.Contains("Falla reportada", reported.GetProperty("message").GetString());
            // The app sends it again from its queue: nothing repeats, not even the email.
            await (await chofer.PostAsync("/chofer/fallas", Form("No enciende la luz de freno", "Media", "falla-1"))).ReadOkAsync();

            var email = Assert.Single(api.Emails.To("falla.pruebas@example.com"));
            Assert.Equal("Falla media en la unidad NY9002B (Ruta FALLA)", email.Subject);
            Assert.Contains("reportó una falla media en la unidad NY9002B", email.Body);
            Assert.Contains("No enciende la luz de freno", email.Body);
            Assert.Contains("Sin foto.", email.Body);
        }
        finally
        {
            await admin.PutOkAsync("/avisos-flota/reglas", new[] { Rule(rule.GetProperty("recipients").GetString()!, rule.GetProperty("channels").GetString()!) });
        }

        var unidad = await admin.GetOkAsync($"/unidades/{unidadId}");
        var falla = Assert.Single(unidad.GetProperty("events").EnumerateArray(), e => e.GetProperty("kind").GetString() == "Falla");
        Assert.StartsWith("No enciende la luz de freno (reportó", falla.GetProperty("description").GetString());
        Assert.Equal(1, unidad.GetProperty("card").GetProperty("openFailures").GetInt32());
        // The office sees it right away in the bell, once, with its unidad.
        var bell = (await admin.GetOkAsync("/avisos-oficina")).GetProperty("avisos").EnumerateArray()
            .Where(a => a.GetProperty("kind").GetString() == "FallaUnidad" && a.GetProperty("unidadId").GetInt32() == unidadId).ToList();
        var notice = Assert.Single(bell);
        Assert.Equal("NY9002B", notice.GetProperty("unidadPlate").GetString());
        Assert.StartsWith("Falla media en la unidad NY9002B (Ruta FALLA)", notice.GetProperty("text").GetString());
        // The chofer sees it as a warning on the unidad of the day.
        var shift = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("shift");
        Assert.Contains(shift.GetProperty("unidad").GetProperty("issues").EnumerateArray(), i => i.GetString()!.Contains("Falla abierta"));
    }

    [Fact]
    public async Task Lunch_moves_the_pending_paradas_and_the_dashboard_photo_goes_to_Unidades_once()
    {
        var (chofer, rutaId, unidadId, _) = await ChoferAsync("COMIDA", "chofer.comida", "NY9013C", 20_000);
        var admin = await api.AdminAsync();
        var paradaId = await AssignAndAddParadaAsync(rutaId, unidadId);

        // Lunch needs the shift.
        var early = await chofer.PostJsonAsync("/chofer/comida/iniciar", new { localId = "comida-0" });
        Assert.Contains("Inicia tu turno", (await early.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        await chofer.PostOkAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 20_010 });

        // The optional photo of the dashboard, once even if the app sends it again.
        var photo = await (await chofer.PostAsync("/chofer/turno/foto", PhotoForm("Inicio", "foto-inicio-1"))).ReadOkAsync();
        Assert.True(photo.GetProperty("shift").GetProperty("startPhoto").GetBoolean());
        await (await chofer.PostAsync("/chofer/turno/foto", PhotoForm("Inicio", "foto-inicio-1"))).ReadOkAsync();
        var documents = (await admin.GetOkAsync($"/unidades/{unidadId}")).GetProperty("documents").EnumerateArray()
            .Where(d => d.GetProperty("kind").GetString() == "FotoTablero").ToList();
        Assert.Contains("20,010 km", Assert.Single(documents).GetProperty("description").GetString());

        var lunch = await chofer.PostOkAsync("/chofer/comida/iniciar", new { localId = "comida-1" });
        Assert.NotEqual(JsonValueKind.Null, lunch.GetProperty("shift").GetProperty("lunchStartedAt").ValueKind);
        await chofer.PostOkAsync("/chofer/comida/iniciar", new { localId = "comida-1" });
        var twice = await chofer.PostJsonAsync("/chofer/comida/iniciar", new { localId = "comida-2" });
        Assert.Contains("Ya tomaste tu comida", (await twice.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

        // While eating, the pending parada waits for the return (start + Comida.Minutos), never before the departure.
        var startedAt = BusinessTime.TimeOfDay(lunch.GetProperty("shift").GetProperty("lunchStartedAt").GetDateTimeOffset());
        var parada = lunch.GetProperty("paradas").EnumerateArray().Single(p => p.GetProperty("id").GetInt32() == paradaId);
        var expected = Math.Min(Math.Max(9 * 60, startedAt.Hour * 60 + startedAt.Minute + 60), 23 * 60 + 59);
        var arrival = TimeOnly.Parse(parada.GetProperty("estimatedArrival").GetString()!);
        Assert.True(arrival.Hour * 60 + arrival.Minute >= expected, $"{arrival} antes de {expected / 60}:{expected % 60:00}");

        // Leaving for a parada ends the lunch the chofer forgot to end.
        var enCamino = await chofer.PostOkAsync($"/chofer/paradas/{paradaId}/en-camino", new { lat = (double?)null, lng = (double?)null });
        Assert.NotEqual(JsonValueKind.Null, enCamino.GetProperty("shift").GetProperty("lunchEndedAt").ValueKind);
        var back = await chofer.PostJsonAsync("/chofer/comida/terminar", new { localId = "comida-fin-1" });
        Assert.Contains("Ya regresaste", (await back.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
    }

    /// <summary>A 1×1 PNG as the dashboard photo.</summary>
    [Fact]
    public async Task Without_an_assigned_unidad_the_chofer_takes_their_usual_one()
    {
        var (chofer, rutaId, unidadId, plate) = await ChoferAsync("HABI", "chofer.habitual", "NY9H4B1", 12_000);
        var admin = await api.AdminAsync();
        try
        {
            var operador = (await admin.GetOkAsync("/operadores?includeInactive=true")).EnumerateArray()
                .Single(o => o.GetProperty("name").GetString() == "Chofer HABI");
            var operadorId = operador.GetProperty("id").GetInt32();
            await admin.PutOkAsync($"/operadores/{operadorId}", new { name = "Chofer HABI", phone = (string?)null, usualRutaId = rutaId, active = true, usualUnidadId = unidadId });
            Assert.Equal(unidadId, (await admin.GetOkAsync("/operadores")).EnumerateArray()
                .Single(o => o.GetProperty("id").GetInt32() == operadorId).GetProperty("usualUnidadId").GetInt32());

            // Two choferes cannot count on the same unidad every day.
            var other = await admin.PostJsonAsync("/operadores", new { name = "Otro chofer", phone = (string?)null, usualRutaId = (int?)null, active = true, usualUnidadId = unidadId });
            Assert.Contains($"{plate} ya es la unidad habitual de Chofer HABI", (await other.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("detail").GetString());

            // The office assigns no unidad today: the plan and the app show the usual one.
            var paradaId = await AddParadaAsync(rutaId);
            var plan = (await admin.GetOkAsync("/rutas/dia")).GetProperty("rutas").EnumerateArray().Single(r => r.GetProperty("rutaId").GetInt32() == rutaId);
            Assert.Equal(plate, plan.GetProperty("unidadPlate").GetString());
            Assert.True(plan.GetProperty("unidadIsUsual").GetBoolean());
            Assert.Equal(plate, (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("shift").GetProperty("unidad").GetProperty("plate").GetString());

            // Starting the shift fixes it in the day, so the notices and the km use it.
            var started = await chofer.PostOkAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 12_010, localId = "habitual-inicio" });
            Assert.Equal($"Turno iniciado con la unidad {plate}.", started.GetProperty("message").GetString());
            using (var scope = api.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
                Assert.Equal(unidadId, (await db.Paradas.Include(p => p.RutaDia).SingleAsync(p => p.Id == paradaId)).RutaDia!.UnidadId);
            }
            plan = (await admin.GetOkAsync("/rutas/dia")).GetProperty("rutas").EnumerateArray().Single(r => r.GetProperty("rutaId").GetInt32() == rutaId);
            Assert.False(plan.GetProperty("unidadIsUsual").GetBoolean());
            Assert.Equal(12_010, (await admin.GetOkAsync($"/unidades/{unidadId}")).GetProperty("card").GetProperty("km").GetInt32());
            await chofer.PostOkAsync("/chofer/turno/cerrar", new { checklist = await chofer.ChecklistAsync("Fin"), km = 12_020, declared = Array.Empty<object>(), confirm = true, localId = "habitual-fin" });
        }
        finally
        {
            // Other tests count the active rutas.
            await admin.PutOkAsync($"/rutas/{rutaId}", new { code = "HABI", name = "Ruta HABI", color = "#43a047", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = false });
        }
    }

    private static MultipartFormDataContent PhotoForm(string moment, string localId)
    {
        var png = new ByteArrayContent(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
        png.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent
        {
            { new StringContent(moment), "Moment" },
            { new StringContent(localId), "LocalId" },
            { png, "File", "tablero.png" },
        };
    }

    private static MultipartFormDataContent Form(string description, string severity, string localId) => new()
    {
        { new StringContent(description), "Description" },
        { new StringContent(severity), "Severity" },
        { new StringContent(localId), "LocalId" },
    };

    /// <summary>
    /// The office assigns the unidad to the ruta today (Rutas), and the ruta gets one parada of insumos (written
    /// straight to the database: the agenda is not the subject). Returns the parada.
    /// </summary>
    private async Task<int> AssignAndAddParadaAsync(int rutaId, int unidadId)
    {
        var admin = await api.AdminAsync();
        using var scope = api.Services.CreateScope();
        var today = scope.ServiceProvider.GetRequiredService<IBusinessClock>().Today;
        await admin.PutOkAsync($"/rutas/{rutaId}/dias/{today:yyyy-MM-dd}/unidad", new { unidadId, confirm = true });
        var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
        var rutaDia = await db.RutaDias.SingleAsync(d => d.RutaId == rutaId && d.Date == today);
        var parada = new Parada { RutaDiaId = rutaDia.Id, Kind = ParadaKind.Insumos, Title = "Bobinas a Leones", AddressText = "Calz. de los Leones 165" };
        db.Paradas.Add(parada);
        await db.SaveChangesAsync();
        return parada.Id;
    }

    /// <summary>Today's day of the ruta, without unidad, with one parada of insumos. Returns the parada.</summary>
    private async Task<int> AddParadaAsync(int rutaId)
    {
        using var scope = api.Services.CreateScope();
        var today = scope.ServiceProvider.GetRequiredService<IBusinessClock>().Today;
        var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
        var rutaDia = new RutaDia { RutaId = rutaId, Date = today };
        db.RutaDias.Add(rutaDia);
        var parada = new Parada { RutaDia = rutaDia, Kind = ParadaKind.Insumos, Title = "Bobinas a Leones", AddressText = "Calz. de los Leones 165" };
        db.Paradas.Add(parada);
        await db.SaveChangesAsync();
        return parada.Id;
    }

    /// <summary>A ruta of its own, a chofer whose usual ruta it is and a unidad with its km.</summary>
    private async Task<(HttpClient Chofer, int RutaId, int UnidadId, string Plate)> ChoferAsync(string rutaCode, string userName, string plate, int km)
    {
        var admin = await api.AdminAsync();
        var ruta = await admin.PostOkAsync("/rutas", new { code = rutaCode, name = $"Ruta {rutaCode}", color = "#43a047", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = true });
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = $"Chofer {rutaCode}",
            userName,
            email = (string?)null,
            phone = (string?)null,
            role = "Chofer",
            initialPassword = "Chofer.Inicial2026",
            operadorId = (int?)null,
            createOperador = true,
            usualRutaId = ruta.GetProperty("id").GetInt32(),
        });
        var unidad = await admin.PostOkAsync("/unidades", new
        {
            plate,
            brand = "Nissan",
            model = "NV200",
            year = 2023,
            garmentCapacity = (int?)null,
            km,
            serviceEveryKm = (int?)null,
            serviceEveryMonths = (int?)null,
            state = "Activa",
            notes = (string?)null,
        });
        var chofer = api.WithToken(await api.SignInOfficeAsync(userName, "Chofer.Inicial2026", "Chofer.Pruebas2026"));
        return (chofer, ruta.GetProperty("id").GetInt32(), unidad.GetProperty("card").GetProperty("id").GetInt32(), plate);
    }
}
