using System.Net;
using System.Text.Json;
using CleanCom.Application.Checklist;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// The checklist of the chofer's shift (docs/03-reglas-de-negocio.md, Checklist del turno) over a real SQL Server: its
/// points in Operación, no shift without it, the photos after the shift and the notice when something is missing.
/// </summary>
[Collection("api")]
public class ChecklistTests(ApiFactory api)
{
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

    [Fact]
    public async Task Operacion_edits_the_points_of_the_checklist()
    {
        var admin = await api.AdminAsync();
        var items = (await admin.GetOkAsync("/checklist-chofer")).EnumerateArray().ToList();
        // The 12 points CleanCom asked for, the selfie with the front camera.
        Assert.True(items.Count(i => i.GetProperty("id").GetInt32() <= 12) == 12);
        Assert.Equal("Frontal", items.Single(i => i.GetProperty("name").GetString() == "Selfie con uniforme").GetProperty("camera").GetString());

        var neither = await admin.PostJsonAsync("/checklist-chofer", Item("Extintor", atStart: false, atEnd: false));
        Assert.Contains("al iniciar el turno, al cerrarlo o en los dos", (await neither.ReadProblemAsync(HttpStatusCode.BadRequest)).GetRawText());
        var repeated = await admin.PostJsonAsync("/checklist-chofer", Item("Estado de las llantas"));
        await repeated.ReadProblemAsync(HttpStatusCode.Conflict);

        var created = await admin.PostOkAsync("/checklist-chofer", Item("Extintor vigente", atEnd: false));
        var id = created.GetProperty("id").GetInt32();
        try
        {
            Assert.True(created.GetProperty("atStart").GetBoolean());
            Assert.False(created.GetProperty("atEnd").GetBoolean());
            var listed = (await admin.GetOkAsync("/checklist-chofer")).EnumerateArray().Single(i => i.GetProperty("id").GetInt32() == id);
            Assert.Equal("Extintor vigente", listed.GetProperty("name").GetString());
        }
        finally
        {
            // Taken out, so the other tests' shifts do not ask for it.
            var removed = await admin.PutOkAsync($"/checklist-chofer/{id}", Item("Extintor vigente", atEnd: false, active: false));
            Assert.False(removed.GetProperty("active").GetBoolean());
        }
    }

    [Fact]
    public async Task No_shift_without_the_start_checklist_and_what_is_missing_is_notified_once()
    {
        try
        {
            await RunAsync();
        }
        finally
        {
            api.Clock.Reset();
        }
    }

    private async Task RunAsync()
    {
        // A day of its own, far ahead, so the job only finds this ruta.
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, BusinessTime.TimeZone).DateTime).AddDays(500);
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            day = day.AddDays(1);
        }
        api.Clock.MoveTo(day, new TimeOnly(8, 0));
        var admin = await api.AdminNowAsync();
        var (chofer, rutaDiaId, unidadId) = await ShiftAsync(admin, day);

        // No shift without the checklist: it says what is missing.
        var without = await chofer.PostJsonAsync("/chofer/turno/iniciar", new { km = 50_010 });
        Assert.StartsWith("Completa el checklist: falta Tablero: kilometraje, Tablero: nivel de gasolina",
            (await without.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

        // A point "Con problemas" says what.
        var answers = (await chofer.ChecklistAsync()).Select(a => JsonSerializer.SerializeToElement(a)).ToList();
        var llantas = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("shift").GetProperty("checklistItems").EnumerateArray()
            .Single(i => i.GetProperty("name").GetString() == "Estado de las llantas").GetProperty("id").GetInt32();
        object Answer(JsonElement a, string? comment) => a.GetProperty("itemId").GetInt32() == llantas
            ? new { itemId = llantas, result = "ConProblemas", comment }
            : new { itemId = a.GetProperty("itemId").GetInt32(), result = "Bien", comment = (string?)null };
        var noComment = await chofer.PostJsonAsync("/chofer/turno/iniciar", new { km = 50_010, checklist = answers.Select(a => Answer(a, null)).ToArray() });
        Assert.Equal("Escribe qué problema tiene Estado de las llantas.", (await noComment.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

        var started = await chofer.PostOkAsync("/chofer/turno/iniciar",
            new { km = 50_010, localId = "checklist-inicio-1", checklist = answers.Select(a => Answer(a, "Trasera izquierda baja")).ToArray() });
        var startChecklist = started.GetProperty("shift").GetProperty("startChecklist").EnumerateArray().ToList();
        Assert.Equal(answers.Count, startChecklist.Count);
        Assert.All(startChecklist, a => Assert.Equal(JsonValueKind.Null, a.GetProperty("photoId").ValueKind));

        // The photos follow the shift; a resend is not saved twice.
        var first = answers[0].GetProperty("itemId").GetInt32();
        await (await chofer.PostAsync("/chofer/turno/checklist/foto", PhotoForm("Inicio", first, "checklist-foto-1"))).ReadOkAsync();
        var resent = await (await chofer.PostAsync("/chofer/turno/checklist/foto", PhotoForm("Inicio", first, "checklist-foto-1"))).ReadOkAsync();
        var photoId = resent.GetProperty("shift").GetProperty("startChecklist").EnumerateArray()
            .Single(a => a.GetProperty("itemId").GetInt32() == first).GetProperty("photoId").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/checklist/fotos/{photoId}")).StatusCode);
        // The end checklist cannot get photos before the shift is closed.
        var early = await chofer.PostAsync("/chofer/turno/checklist/foto", PhotoForm("Fin", first, "checklist-foto-2"));
        Assert.Contains("Primero cierra tu turno", (await early.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

        // Before 9:20 (departure 9:00 + 20 minutes) nothing is due yet.
        Assert.Equal(0, await CheckAsync());
        var office = await TurnoAsync(admin, day, rutaDiaId);
        Assert.False(office.GetProperty("start").GetProperty("due").GetBoolean());
        Assert.Equal(1, office.GetProperty("start").GetProperty("problems").GetInt32());

        // At 9:25 the photos still missing are notified once, by email (test mode) and in the bell.
        api.Clock.MoveTo(day, new TimeOnly(9, 25));
        Assert.Equal(1, await CheckAsync());
        Assert.Equal(0, await CheckAsync());
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
            var alert = await db.ShiftChecklistAlerts.SingleAsync(a => a.RutaDiaId == rutaDiaId);
            Assert.Equal(ShiftMoment.Inicio, alert.Moment);
            Assert.StartsWith("faltan fotos del checklist de inicio: Tablero: nivel de gasolina", alert.Detail);
            Assert.DoesNotContain("Tablero: kilometraje", alert.Detail);
            Assert.False(alert.EmailSent);
            Assert.Contains("Modo de prueba", alert.EmailDetail);
            Assert.Equal("hola@cleancom.mx, marketing@7clean.mx, administracion@7clean.mx, luismiguel@ruizripol.mx", alert.Recipients);
            var bell = await db.AvisosOficina.SingleAsync(a => a.Kind == CleanCom.Domain.Avisos.AvisoOficinaKind.ChecklistTurno && a.UnidadId == unidadId);
            Assert.StartsWith("Checklist de inicio: Ruta CHECK · Chofer CHECK · unidad NY9050C: faltan fotos", bell.Text);
        }

        // At 18:25 (return 18:00 + 20) the shift is still open: notified too.
        api.Clock.MoveTo(day, new TimeOnly(18, 25));
        Assert.Equal(1, await CheckAsync());
        admin = await api.AdminNowAsync();
        office = await TurnoAsync(admin, day, rutaDiaId);
        var end = office.GetProperty("end");
        Assert.True(end.GetProperty("due").GetBoolean());
        Assert.Equal("no ha cerrado su turno ni hecho el checklist de cierre", end.GetProperty("missing").GetString());
        Assert.Contains("Correo no enviado", end.GetProperty("alertDetail").GetString());
        // The unidad shows it in its history.
        var history = Assert.Single((await admin.GetOkAsync($"/unidades/{unidadId}/checklists?dias=1")).EnumerateArray());
        Assert.Equal(rutaDiaId, history.GetProperty("rutaDiaId").GetInt32());
    }

    private async Task<int> CheckAsync()
    {
        using var scope = api.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ShiftChecklistMonitor>().CheckAsync(CancellationToken.None);
    }

    private static async Task<JsonElement> TurnoAsync(HttpClient admin, DateOnly day, int rutaDiaId) =>
        (await admin.GetOkAsync($"/checklist/turnos?fecha={day:yyyy-MM-dd}")).GetProperty("turnos").EnumerateArray()
            .Single(t => t.GetProperty("rutaDiaId").GetInt32() == rutaDiaId);

    private static object Item(string name, bool atStart = true, bool atEnd = true, bool active = true) =>
        new { name, hint = (string?)null, sortOrder = 500, requiresPhoto = true, camera = "Trasera", atStart, atEnd, active };

    private static MultipartFormDataContent PhotoForm(string moment, int itemId, string localId)
    {
        var png = new ByteArrayContent(Convert.FromBase64String(Png));
        png.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent
        {
            { new StringContent(moment), "Moment" },
            { new StringContent(itemId.ToString()), "ItemId" },
            { new StringContent(localId), "LocalId" },
            { png, "File", "checklist.png" },
        };
    }

    /// <summary>
    /// A ruta of its own with a chofer (signed in on the moved clock), a unidad the office assigns that day and one
    /// parada (straight to the database: the agenda is not the subject).
    /// </summary>
    private async Task<(HttpClient Chofer, int RutaDiaId, int UnidadId)> ShiftAsync(HttpClient admin, DateOnly day)
    {
        var ruta = await admin.PostOkAsync("/rutas", new { code = "CHECK", name = "Ruta CHECK", color = "#8e24aa", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = true });
        var rutaId = ruta.GetProperty("id").GetInt32();
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Chofer CHECK",
            userName = "chofer.checklist",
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
            plate = "NY9050C",
            brand = "Nissan",
            model = "NV200",
            year = 2023,
            garmentCapacity = (int?)null,
            km = 50_000,
            serviceEveryKm = (int?)null,
            serviceEveryMonths = (int?)null,
            state = "Activa",
            notes = (string?)null,
        });
        var unidadId = unidad.GetProperty("card").GetProperty("id").GetInt32();
        await admin.PutOkAsync($"/rutas/{rutaId}/dias/{day:yyyy-MM-dd}/unidad", new { unidadId, confirm = true });
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
        var rutaDia = await db.RutaDias.SingleAsync(d => d.RutaId == rutaId && d.Date == day);
        db.Paradas.Add(new Parada { RutaDiaId = rutaDia.Id, Kind = ParadaKind.Insumos, Title = "Bobinas a Leones", AddressText = "Calz. de los Leones 165" });
        await db.SaveChangesAsync();
        var chofer = api.WithToken(await api.SignInOfficeAsync("chofer.checklist", "Chofer.Inicial2026", "Chofer.Pruebas2026"));
        return (chofer, rutaDia.Id, unidadId);
    }
}
