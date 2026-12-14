using System.Net;
using System.Text.Json;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.People;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// Entregas en sucursal (docs/03-reglas-de-negocio.md#entregas-en-sucursal) over a real SQL Server: the chofer leaves
/// at a sucursal what they collected and takes from one what they deliver, pedido by pedido, with photos; the office
/// sees it in the pedido's file.
/// </summary>
[Collection("api")]
public class SucursalTests(ApiFactory api)
{
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";
    private int rutaId;

    [Fact]
    public async Task The_chofer_leaves_and_takes_pedidos_at_a_sucursal_with_photos()
    {
        try
        {
            await RunAsync();
        }
        finally
        {
            api.Clock.Reset();
            if (rutaId != 0)
            {
                // Inactive again, so the KPI tests keep seeing only their own ruta.
                var admin = await api.AdminAsync();
                await admin.PutOkAsync($"/rutas/{rutaId}", new { code = "SUCU", name = "Ruta SUCU", color = "#00897b", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = false });
            }
        }
    }

    private async Task RunAsync()
    {
        // A day of its own, far ahead, so only this ruta's pedidos are involved.
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, BusinessTime.TimeZone).DateTime).AddDays(600);
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            day = day.AddDays(1);
        }
        // The shared session is opened on the real day, before the clock moves (the other tests keep using it).
        await api.AdminAsync();
        api.Clock.MoveTo(day, new TimeOnly(8, 0));
        var admin = await api.AdminNowAsync();
        var tienda = (await admin.PostOkAsync("/lugares", new { name = "Tienda SUC", type = "Tienda", address = "Av. Florida 10", lat = 19.36, lng = -99.18, openingHours = (string?)null, active = true }))
            .GetProperty("id").GetInt32();
        var (chofer, collected, toDeliver) = await ScenarioAsync(admin, day);

        // Before the shift there is nothing to record.
        var early = await chofer.PostJsonAsync("/chofer/sucursal", new { pedidoId = collected, kind = "EntregaEnSucursal", lugarId = tienda });
        Assert.Equal("Inicia tu turno antes de salir a tus paradas.", (await early.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        await chofer.PostOkAsync("/chofer/turno/iniciar", new { km = 60_010, checklist = await chofer.ChecklistAsync() });

        // What the chofer has to leave (what they collected) and to take (today's entregas).
        var sucursal = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("sucursal");
        Assert.True(sucursal.GetProperty("photoRequired").GetBoolean());
        Assert.Contains(sucursal.GetProperty("lugares").EnumerateArray(), l => l.GetProperty("name").GetString() == "Leones");
        var entregar = Assert.Single(sucursal.GetProperty("entregar").EnumerateArray());
        Assert.Equal(collected, entregar.GetProperty("pedidoId").GetInt32());
        Assert.StartsWith("Recolectado el", entregar.GetProperty("detail").GetString());
        Assert.True(entregar.GetProperty("mustLeave").GetBoolean());
        Assert.Equal(toDeliver, Assert.Single(sucursal.GetProperty("recibir").EnumerateArray()).GetProperty("pedidoId").GetInt32());

        // Without leaving what was collected today, the shift does not close; without taking the pedido, no entrega.
        var closing = await chofer.PostJsonAsync("/chofer/turno/cerrar", new { km = 60_050, declared = Array.Empty<object>(), checklist = await chofer.ChecklistAsync("Fin"), confirm = true });
        Assert.Equal($"Antes de cerrar tu turno, registra en Sucursal que dejaste lo que recolectaste: pedido {collected} (Invitado Sucursal).",
            (await closing.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        var entregaId = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("paradas").EnumerateArray()
            .Single(p => p.GetProperty("kind").GetString() == "Entrega").GetProperty("id").GetInt32();
        var delivering = await chofer.PostJsonAsync($"/chofer/paradas/{entregaId}/cerrar", new { localId = "suc-entrega-1" });
        Assert.Equal($"Primero registra en Sucursal que recibiste el pedido {toDeliver}; sin eso no se puede cerrar la entrega.",
            (await delivering.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

        // A pedido the chofer has is not taken again; without a photo it is not left.
        var again = await chofer.PostJsonAsync("/chofer/sucursal", new { pedidoId = collected, kind = "RecibeDeSucursal", lugarId = tienda });
        Assert.Equal("Ya traes este pedido.", (await again.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        var noPhoto = await chofer.PostJsonAsync("/chofer/sucursal", new { pedidoId = collected, kind = "EntregaEnSucursal", lugarId = tienda });
        Assert.Equal("Toma la foto de cómo entregas el pedido en la sucursal.", (await noPhoto.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

        // Photo (a resend is not saved twice), then left at the tienda; a resend of the handoff answers the same.
        await (await chofer.PostAsync("/chofer/sucursal/fotos", PhotoForm(collected, "EntregaEnSucursal", "suc-foto-1"))).ReadOkAsync();
        await (await chofer.PostAsync("/chofer/sucursal/fotos", PhotoForm(collected, "EntregaEnSucursal", "suc-foto-1"))).ReadOkAsync();
        var left = await chofer.PostOkAsync("/chofer/sucursal", new { pedidoId = collected, kind = "EntregaEnSucursal", lugarId = tienda, notes = "Bolsa cerrada", localId = "suc-1" });
        Assert.Equal($"Pedido {collected} entregado en Tienda SUC.", left.GetProperty("message").GetString());
        await chofer.PostOkAsync("/chofer/sucursal", new { pedidoId = collected, kind = "EntregaEnSucursal", lugarId = tienda, localId = "suc-1" });
        Assert.Empty(left.GetProperty("sucursal").GetProperty("entregar").EnumerateArray());
        var done = Assert.Single(left.GetProperty("sucursal").GetProperty("hechas").EnumerateArray());
        Assert.Equal("Tienda SUC", done.GetProperty("lugarName").GetString());
        Assert.Equal(1, done.GetProperty("photos").GetInt32());

        // Taken from the tienda for today's entrega: now the chofer has it, until they deliver it.
        await (await chofer.PostAsync("/chofer/sucursal/fotos", PhotoForm(toDeliver, "RecibeDeSucursal", "suc-foto-2"))).ReadOkAsync();
        var taken = (await chofer.PostOkAsync("/chofer/sucursal", new { pedidoId = toDeliver, kind = "RecibeDeSucursal", lugarId = tienda, localId = "suc-2" }))
            .GetProperty("sucursal");
        Assert.Empty(taken.GetProperty("recibir").EnumerateArray());
        Assert.Equal(toDeliver, Assert.Single(taken.GetProperty("entregar").EnumerateArray()).GetProperty("pedidoId").GetInt32());

        // The office sees it in the pedido's file: where, when, the photo and the history.
        var ficha = await admin.GetOkAsync($"/pedidos/{collected}");
        var handoff = Assert.Single(ficha.GetProperty("sucursal").EnumerateArray());
        Assert.Equal("EntregaEnSucursal", handoff.GetProperty("kind").GetString());
        Assert.Equal("Tienda SUC", handoff.GetProperty("lugarName").GetString());
        Assert.Equal("Bolsa cerrada", handoff.GetProperty("notes").GetString());
        var photoId = Assert.Single(handoff.GetProperty("photos").EnumerateArray()).GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/sucursal/fotos/{photoId}")).StatusCode);
        Assert.Contains(ficha.GetProperty("history").EnumerateArray(),
            e => e.GetProperty("text").GetString()!.StartsWith("Entregó en sucursal Tienda SUC (", StringComparison.Ordinal));
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
        Assert.Equal(1, await db.SucursalHandoffs.CountAsync(h => h.PedidoId == collected));
        Assert.Equal(1, await db.SucursalHandoffPhotos.CountAsync(f => f.PedidoId == collected));
    }

    private static MultipartFormDataContent PhotoForm(int pedidoId, string kind, string localId)
    {
        var png = new ByteArrayContent(Convert.FromBase64String(Png));
        png.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent
        {
            { new StringContent(pedidoId.ToString()), "PedidoId" },
            { new StringContent(kind), "Kind" },
            { new StringContent(localId), "LocalId" },
            { png, "File", "sucursal.png" },
        };
    }

    /// <summary>
    /// A ruta of its own with a chofer, a unidad assigned that day, a recolección already closed and an entrega pending
    /// (straight to the database: the agenda is not the subject).
    /// </summary>
    private async Task<(HttpClient Chofer, int Collected, int ToDeliver)> ScenarioAsync(HttpClient admin, DateOnly day)
    {
        var ruta = await admin.PostOkAsync("/rutas", new { code = "SUCU", name = "Ruta SUCU", color = "#00897b", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = true });
        rutaId = ruta.GetProperty("id").GetInt32();
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Chofer SUCU",
            userName = "chofer.sucursal",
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
            plate = "NY9051S",
            brand = "Nissan",
            model = "NV200",
            year = 2023,
            garmentCapacity = (int?)null,
            km = 60_000,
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
        var invitado = new Invitado { Name = "Invitado Sucursal", WhatsAppPhone = "5532009901" };
        var address = new Address { Invitado = invitado, Street = "Calle Sucursal 1", PostalCode = "03100" };
        var collected = new Pedido
        {
            Invitado = invitado, Address = address, Etapa = PedidoEtapa.Recolectado,
            RegisteredAt = BusinessTime.ToUtc(day, new TimeOnly(7, 0)), RecoleccionDate = day,
        };
        var toDeliver = new Pedido
        {
            Invitado = invitado, Address = address, Etapa = PedidoEtapa.EntregaConfirmada,
            RegisteredAt = BusinessTime.ToUtc(day.AddDays(-5), new TimeOnly(9, 0)), RecoleccionDate = day.AddDays(-5), EntregaDate = day,
        };
        db.Pedidos.AddRange(collected, toDeliver);
        db.Paradas.AddRange(
            new Parada
            {
                RutaDiaId = rutaDia.Id, Kind = ParadaKind.Recoleccion, Pedido = collected, Address = address,
                State = ParadaState.Realizada, ClosedAt = BusinessTime.ToUtc(day, new TimeOnly(7, 30)),
            },
            new Parada { RutaDiaId = rutaDia.Id, Kind = ParadaKind.Entrega, Pedido = toDeliver, Address = address });
        await db.SaveChangesAsync();
        var chofer = api.WithToken(await api.SignInOfficeAsync("chofer.sucursal", "Chofer.Inicial2026", "Chofer.Pruebas2026"));
        return (chofer, collected.Id, toDeliver.Id);
    }
}
