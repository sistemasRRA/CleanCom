using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using CleanCom.Application.Common;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// The whole cycle of a service through the real endpoints, as the pilot will run it: the office registers the
/// invitado and schedules the recolección with the agenda; on that day the chofer works it in the app; planta captures
/// the ticket and marks it ready; the office schedules the entrega; on that day the chofer delivers it and closes the
/// shift. Then the corte de caja, the CRM and Clientes y fuentes see it. The API's clock moves from day to day.
/// </summary>
[Collection("api")]
public class EndToEndTests(ApiFactory api)
{
    private const string Code = "E2E";
    private const string Fuente = "Prueba de punta a punta";
    // Inside the zona of this test only (Centro), away from the shared scenario.
    private const double Lat = 19.432;
    private const double Lng = -99.133;

    [Fact]
    public async Task A_service_goes_from_the_agenda_to_the_entrega_and_reaches_caja_crm_and_fuentes()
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
        // Day 0, in the evening: the office schedules (past the cortes, so the agenda offers a later day).
        var today = DateOnly.FromDateTime(BusinessToday());
        api.Clock.MoveTo(today, new TimeOnly(18, 0));
        var admin = await api.AdminNowAsync();
        var (rutaId, unidadId) = await RutaAsync(admin);
        var lineaId = (await admin.GetOkAsync("/lineas-servicio")).EnumerateArray().First(l => l.GetProperty("active").GetBoolean()).GetProperty("id").GetInt32();
        // Motivos de no realizada: a list for recolecciones and another for entregas (Operación › Otros catálogos).
        var motivoRecoleccion = (await admin.PostOkAsync("/motivos", new { type = "FailedRecoleccion", text = "E2E: no había nadie para entregar la ropa", active = true })).GetProperty("id").GetInt32();
        var motivoEntrega = (await admin.PostOkAsync("/motivos", new { type = "FailedEntrega", text = "E2E: no había nadie para recibir", active = true })).GetProperty("id").GetInt32();

        var invitado = await admin.PostOkAsync("/invitados", new
        {
            name = "Paula Punta a Punta",
            whatsAppPhone = "5532000101",
            otherPhone = (string?)null,
            email = (string?)null,
            type = "ClienteFinal",
            howFoundUs = Fuente,
            campaign = (string?)null,
            notes = (string?)null,
            receivesWhatsApp = true,
            address = new
            {
                label = "Casa", street = "República de Uruguay", exteriorNumber = "45", interiorNumber = (string?)null, postalCode = "06000",
                neighborhood = "Centro", borough = "Cuauhtémoc", references = (string?)null, lat = Lat, lng = Lng, zonaId = (int?)null,
            },
        });
        var invitadoId = invitado.GetProperty("id").GetInt32();
        var addressId = invitado.GetProperty("addresses")[0].GetProperty("id").GetInt32();

        // The office notes 3 camisas from the price list (an estimate of what the chofer picks up).
        var camisaPrecioId = (await admin.GetOkAsync("/precios")).GetProperty("groups").EnumerateArray()
            .SelectMany(g => g.GetProperty("items").EnumerateArray()).First(i => i.GetProperty("name").GetString() == "Camisa / blusa")
            .GetProperty("id").GetInt32();

        var availability = await admin.PostOkAsync("/agenda/disponibilidad", new { addressId, turno = "CualquierHora" });
        Assert.False(availability.GetProperty("outOfCoverage").GetBoolean());
        var recoleccionDay = DateOnly.Parse(availability.GetProperty("date").GetString()!);
        Assert.True(recoleccionDay > today);
        var scheduled = await admin.PostOkAsync("/agenda/agendar", new
        {
            invitadoId, addressId, turno = "CualquierHora", specificTime = (string?)null, priority = false, garmentsApprox = 6,
            driverNotes = "Tocar en el 2.", lineaServicioIds = new[] { lineaId }, registeredAt = (string?)null, date = recoleccionDay.ToString("yyyy-MM-dd"),
            prendas = new[] { new { precioId = camisaPrecioId, quantity = 3m } },
        });
        var pedidoId = scheduled.GetProperty("pedidoId").GetInt32();
        Assert.Equal("Agendado", await EtapaAsync(admin, pedidoId));

        // Day of the recolección: the office assigns the unidad and the chofer works the visit.
        api.Clock.MoveTo(recoleccionDay, new TimeOnly(8, 30));
        admin = await api.AdminNowAsync();
        await admin.PutOkAsync($"/rutas/{rutaId}/dias/{recoleccionDay:yyyy-MM-dd}/unidad", new { unidadId, confirm = true });
        var chofer = await ChoferAsync();
        var paradaId = await ParadaAsync(chofer, pedidoId, "Recoleccion");
        await chofer.PostOkAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 30_010, localId = "e2e-inicio-1" });
        // The recolección comes with the recolecciones list only, and a motivo of entregas does not close it.
        var motivos = await MotivosAsync(chofer, paradaId);
        Assert.Contains(motivoRecoleccion, motivos);
        Assert.DoesNotContain(motivoEntrega, motivos);
        await (await chofer.PostAsync("/chofer/evidencias", PhotoForm(paradaId))).ReadOkAsync();
        var wrongMotivo = await chofer.PostJsonAsync($"/chofer/paradas/{paradaId}/no-realizada", new { localId = "e2e-no-1", reasonId = motivoEntrega, note = (string?)null, lat = Lat, lng = Lng });
        Assert.Contains("no es de recolecciones no realizadas", (await wrongMotivo.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        // The chofer checks the prendas the invitado chose: 2 of the 3 camisas, and 6 prendas in all.
        var camisaPrenda = Assert.Single((await chofer.GetOkAsync("/chofer/ruta")).GetProperty("paradas").EnumerateArray()
            .Single(p => p.GetProperty("id").GetInt32() == paradaId).GetProperty("prendas").EnumerateArray());
        Assert.Equal(3m, camisaPrenda.GetProperty("quantity").GetDecimal());
        var withoutChecklist = await chofer.PostJsonAsync($"/chofer/paradas/{paradaId}/cerrar", new { localId = "e2e-cierre-0", garments = 6, lat = Lat, lng = Lng });
        Assert.Contains("marca cuántas recibiste", (await withoutChecklist.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        await WorkVisitAsync(chofer, paradaId, signs: false, new
        {
            localId = "e2e-cierre-1", garments = 6, notes = (string?)null, payments = new[] { new { formaPagoId = 1, amount = 100m } }, lat = Lat, lng = Lng,
            prendas = new[] { new { id = camisaPrenda.GetProperty("id").GetInt32(), quantity = 2m } },
        });
        Assert.Equal("Recolectado", await EtapaAsync(admin, pedidoId));
        // The difference stays in the pedido and reaches the office bell.
        var checkedPrenda = Assert.Single((await admin.GetOkAsync($"/pedidos/{pedidoId}")).GetProperty("prendas").GetProperty("items").EnumerateArray());
        Assert.Equal(2m, checkedPrenda.GetProperty("received").GetDecimal());
        Assert.Equal("recibió 2 de 3", checkedPrenda.GetProperty("difference").GetString());
        var prendasNotice = Assert.Single((await admin.GetOkAsync("/avisos-oficina")).GetProperty("avisos").EnumerateArray(),
            a => a.GetProperty("kind").GetString() == "PrendasDiferentes" && a.GetProperty("pedidoId").GetInt32() == pedidoId);
        Assert.Equal("Prendas distintas en la recolección de Paula Punta a Punta (ruta E2E): Camisa / blusa: recibió 2 de 3; 4 prendas fuera de la lista.",
            prendasNotice.GetProperty("text").GetString());
        // The arrival promised when the shift started is kept for "Llegadas a tiempo"; the trip starts where the phone was.
        await using (var scope = api.Services.CreateAsyncScope())
        {
            var visit = await scope.ServiceProvider.GetRequiredService<ICleanComDbContext>().Paradas.AsNoTracking().SingleAsync(p => p.Id == paradaId);
            Assert.NotNull(visit.EstimatedArrival);
            Assert.Equal(19.44, visit.EnCaminoLocation!.Y, 5);
        }
        // Back at Leones: what was collected is left at the sucursal, with its photo, before closing the shift.
        await SucursalAsync(chofer, pedidoId, "EntregaEnSucursal");
        await chofer.PostOkAsync("/chofer/turno/cerrar", new { checklist = await chofer.ChecklistAsync("Fin"), km = 30_060, declared = new[] { new { formaPagoId = 1, amount = 100m } }, localId = "e2e-fin-1" });

        // That afternoon, past the cortes. Planta: the ticket of the POS (captured by hand while it is not connected), then ready.
        api.Clock.MoveTo(recoleccionDay, new TimeOnly(18, 0));
        admin = await api.AdminNowAsync();
        await admin.PostOkAsync("/planta/tickets", new { folio = "E2E-0001", pedidoId, lineaServicioId = lineaId, garments = 6, amount = 480m });
        Assert.Equal("EnPlanta", await EtapaAsync(admin, pedidoId));
        await admin.PostOkAsync("/planta/tickets/E2E-0001/listo");
        Assert.Equal("Listo", await EtapaAsync(admin, pedidoId));

        // The office schedules the entrega on the first day the agenda offers.
        await admin.PostOkAsync($"/pedidos/{pedidoId}/programar-entrega", new { date = (string?)null, turno = "CualquierHora" });
        var card = (await admin.GetOkAsync($"/pedidos/{pedidoId}")).GetProperty("card");
        var entregaDay = DateOnly.Parse(card.GetProperty("entregaDate").GetString()!);
        Assert.True(entregaDay > recoleccionDay);

        // Day of the entrega: the chofer delivers with the signature and closes the shift declaring the cash.
        api.Clock.MoveTo(entregaDay, new TimeOnly(8, 30));
        admin = await api.AdminNowAsync();
        await admin.PutOkAsync($"/rutas/{rutaId}/dias/{entregaDay:yyyy-MM-dd}/unidad", new { unidadId, confirm = true });
        chofer = await ChoferAsync();
        paradaId = await ParadaAsync(chofer, pedidoId, "Entrega");
        await chofer.PostOkAsync("/chofer/turno/iniciar", new { checklist = await chofer.ChecklistAsync(), km = 30_070, localId = "e2e-inicio-2" });
        motivos = await MotivosAsync(chofer, paradaId);
        Assert.Contains(motivoEntrega, motivos);
        Assert.DoesNotContain(motivoRecoleccion, motivos);
        // The pedido is taken from the sucursal before delivering it.
        await SucursalAsync(chofer, pedidoId, "RecibeDeSucursal");
        // The chofer puts their photo from the app; on the way, the invitado sees their name, the plate and the photo.
        await (await chofer.PostAsync("/perfil/foto", PngForm("file"))).ReadOkAsync();
        var app = await api.InvitadoAsync("5532000101");
        // The total is the price list by what the chofer received (2 camisas at $89 = $178), less the $100 paid at the
        // recolección (cobro anticipado): $78 left, and the payment is no longer required.
        var entrega = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("paradas").EnumerateArray().Single(p => p.GetProperty("id").GetInt32() == paradaId);
        Assert.Equal(78m, entrega.GetProperty("chargeTotal").GetDecimal());
        Assert.Equal(100m, entrega.GetProperty("paidBefore").GetDecimal());
        Assert.Equal("Optional", entrega.GetProperty("payment").GetString());
        // Paid in two formas de pago, more than what was left.
        var payments = new[] { new { formaPagoId = 1, amount = 100m }, new { formaPagoId = 2, amount = 80m } };
        await WorkVisitAsync(chofer, paradaId, signs: true, new { localId = "e2e-cierre-2", garments = 6, notes = (string?)null, payments, lat = Lat, lng = Lng }, async () =>
        {
            var seguimiento = (await app.GetOkAsync($"/yo/pedidos/{pedidoId}/seguimiento")).GetProperty("chofer");
            Assert.Equal("Chofer", seguimiento.GetProperty("name").GetString());
            Assert.Equal("NY9E2E1", seguimiento.GetProperty("plate").GetString());
            Assert.False(string.IsNullOrEmpty(seguimiento.GetProperty("photoVersion").GetString()));
            var photo = await app.GetAsync($"/yo/pedidos/{pedidoId}/chofer/foto");
            Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
            Assert.Equal("image/png", photo.Content.Headers.ContentType?.MediaType);
        });
        Assert.Equal("Entregado", await EtapaAsync(admin, pedidoId));
        var cobroNotice = Assert.Single((await admin.GetOkAsync("/avisos-oficina")).GetProperty("avisos").EnumerateArray(),
            a => a.GetProperty("kind").GetString() == "CobroDiferente" && a.GetProperty("pedidoId").GetInt32() == pedidoId);
        Assert.Equal("Cobro distinto en la entrega de Paula Punta a Punta (ruta E2E): Cobró $180 más $100 en la recolección de $178 (sobran $102).", cobroNotice.GetProperty("text").GetString());
        await chofer.PostOkAsync("/chofer/turno/cerrar", new { checklist = await chofer.ChecklistAsync("Fin"), km = 30_120, declared = payments, localId = "e2e-fin-2" });

        // The invitado was told at every step, once each (prendas en proceso is off by default).
        var avisos = (await admin.GetOkAsync($"/avisos?pedidoId={pedidoId}")).GetProperty("avisos").EnumerateArray()
            .Select(a => a.GetProperty("evento").GetString()).ToList();
        Assert.Equal(["RecoleccionAgendada", "ChoferEnCamino", "RecoleccionRealizada", "EntregaConfirmada", "EntregaEnCamino", "Entregado"], EventOrder(avisos));
        // The en-camino notices name the chofer and the plate of the unidad, as ride apps do.
        var enCamino = (await admin.GetOkAsync($"/avisos?pedidoId={pedidoId}")).GetProperty("avisos").EnumerateArray()
            .Where(a => a.GetProperty("evento").GetString() is "ChoferEnCamino" or "EntregaEnCamino").Select(a => a.GetProperty("text").GetString()!).ToList();
        Assert.Equal(2, enCamino.Count);
        Assert.All(enCamino, text =>
        {
            Assert.Contains("Chofer, tu chofer de CleanCom", text);
            Assert.Contains("NY9E2E1", text);
        });

        // Evidencias y caja: both visits done at the address, with their photo; the entrega signed.
        var visitas = await admin.GetOkAsync($"/visitas?desde={recoleccionDay:yyyy-MM-dd}&hasta={entregaDay:yyyy-MM-dd}&ruta={rutaId}");
        var rows = visitas.GetProperty("rows").EnumerateArray().ToList();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, v =>
        {
            Assert.Equal("Realizada", v.GetProperty("state").GetString());
            Assert.False(v.GetProperty("arrivedOutsideRadius").GetBoolean());
            Assert.Single(v.GetProperty("photos").EnumerateArray());
            Assert.Equal(pedidoId, v.GetProperty("pedidoId").GetInt32());
        });
        var entregaRow = rows.Single(v => v.GetProperty("kind").GetString() == "Entrega");
        Assert.NotEqual(JsonValueKind.Null, entregaRow.GetProperty("signatureId").ValueKind);
        Assert.Contains("E2E-0001", entregaRow.GetProperty("tickets").EnumerateArray().Select(t => t.GetString()));
        Assert.Equal("Efectivo $100 + Tarjeta de crédito $80", entregaRow.GetProperty("formaPago").GetString());
        Assert.Equal(180m, entregaRow.GetProperty("paymentAmount").GetDecimal());
        Assert.Equal(280m, visitas.GetProperty("totals").GetProperty("collected").GetDecimal());

        // Caja: the corte of the day, with the cash recorded in the visit and declared at the end of the shift.
        var corte = (await admin.GetOkAsync($"/cortes?fecha={entregaDay:yyyy-MM-dd}")).GetProperty("cortes").EnumerateArray()
            .Single(c => c.GetProperty("rutaCode").GetString() == Code);
        Assert.Equal("PorRevisar", corte.GetProperty("state").GetString());
        var efectivo = corte.GetProperty("lines").EnumerateArray().Single(l => l.GetProperty("formaPago").GetString() == "Efectivo");
        Assert.Equal(0m, efectivo.GetProperty("vsRegistered").GetDecimal());

        // Panel del día of the entrega: the ruta delivered its one entrega.
        var panel = (await admin.GetOkAsync($"/panel?fecha={entregaDay:yyyy-MM-dd}")).GetProperty("rutas").EnumerateArray()
            .Single(r => r.GetProperty("code").GetString() == Code);
        Assert.Equal(1, panel.GetProperty("entregas").GetInt32());
        Assert.Equal(1, panel.GetProperty("entregasPlanned").GetInt32());
        Assert.Equal(180m, panel.GetProperty("collected").GetDecimal());

        // KPIs: the pedido counts in each indicator of its day (the month of the recolección or of the entrega).
        async Task<JsonElement[]> KpiAsync(string key, DateOnly day) =>
            [.. (await admin.GetOkAsync($"/kpis/{key}/detalle?periodo=Mes&fecha={day:yyyy-MM-dd}")).GetProperty("rows").EnumerateArray()
                .Where(r => r.GetProperty("pedidoId").ValueKind == JsonValueKind.Number && r.GetProperty("pedidoId").GetInt32() == pedidoId)];
        Assert.Equal("Primer servicio", Assert.Single(await KpiAsync("clientes-nuevos", recoleccionDay)).GetProperty("text").GetString());
        Assert.Equal("Recolección realizada", Assert.Single(await KpiAsync("recolecciones-por-ruta-dia", recoleccionDay)).GetProperty("text").GetString());
        Assert.Equal("Cobrado en la recolección", Assert.Single(await KpiAsync("cobro-anticipado", recoleccionDay)).GetProperty("text").GetString());
        Assert.Equal(480m, Assert.Single(await KpiAsync("facturacion-sin-convenios", recoleccionDay)).GetProperty("numerator").GetDecimal());
        Assert.Equal(6m, Assert.Single(await KpiAsync("prendas-por-ticket", recoleccionDay)).GetProperty("numerator").GetDecimal());
        Assert.Equal("Entrega con firma", Assert.Single(await KpiAsync("tickets-firmados", entregaDay)).GetProperty("text").GetString());
        var conFoto = (await KpiAsync("visitas-con-foto", recoleccionDay)).Concat(await KpiAsync("visitas-con-foto", entregaDay))
            .Select(r => r.ToString()).Distinct().Count();
        Assert.Equal(2, conFoto);

        // CRM: a new client with one service, the one of the recolección day.
        var crm = await admin.GetOkAsync($"/invitados?q={Uri.EscapeDataString("Paula Punta")}");
        var row = Assert.Single(crm.GetProperty("rows").EnumerateArray());
        Assert.Equal("Nuevo", row.GetProperty("status").GetString());
        Assert.Equal(1, row.GetProperty("serviceCount").GetInt32());
        Assert.Equal(recoleccionDay.ToString("yyyy-MM-dd"), row.GetProperty("lastService").GetString());

        // Clientes y fuentes: one new client from this source, with the sale of its ticket.
        var fuentes = await admin.GetOkAsync($"/gerencia/clientes?periodo=Mes&fecha={recoleccionDay:yyyy-MM-dd}");
        var fuente = fuentes.GetProperty("fuentes").EnumerateArray().Single(f => f.GetProperty("fuente").GetString() == Fuente);
        Assert.Equal(1, fuente.GetProperty("nuevos").GetInt32());
        Assert.Equal(480m, fuente.GetProperty("venta").GetDecimal());
    }

    /// <summary>En camino, llegué at the address, the photo (and the signature on an entrega), and the close.</summary>
    private static async Task WorkVisitAsync(HttpClient chofer, int paradaId, bool signs, object close, Func<Task>? onTheWay = null)
    {
        await chofer.PostOkAsync($"/chofer/paradas/{paradaId}/en-camino", new { lat = 19.44, lng = -99.14, localId = $"e2e-camino-{paradaId}" });
        if (onTheWay is not null) await onTheWay();
        await chofer.PostOkAsync($"/chofer/paradas/{paradaId}/llegue", new { lat = Lat, lng = Lng, confirmOutsideRadius = false, localId = $"e2e-llegue-{paradaId}" });
        await (await chofer.PostAsync("/chofer/evidencias", PhotoForm(paradaId))).ReadOkAsync();
        if (signs)
        {
            await chofer.PostOkAsync("/chofer/evidencias/firma", new
            {
                paradaId, localId = $"e2e-firma-{paradaId}", width = 300.0, height = 150.0,
                strokes = new[] { new[] { 10.0, 10.0, 120.0, 80.0, 200.0, 40.0 } }, takenAt = (string?)null,
            });
        }
        await chofer.PostOkAsync($"/chofer/paradas/{paradaId}/cerrar", close);
    }

    /// <summary>The chofer leaves the pedido at Leones or takes it from there, with a photo.</summary>
    private static async Task SucursalAsync(HttpClient chofer, int pedidoId, string kind)
    {
        var leones = (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("sucursal").GetProperty("lugares").EnumerateArray()
            .First(l => l.GetProperty("name").GetString() == "Leones").GetProperty("id").GetInt32();
        var png = new ByteArrayContent(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
        png.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        var form = new MultipartFormDataContent
        {
            { new StringContent(pedidoId.ToString()), "PedidoId" },
            { new StringContent(kind), "Kind" },
            { new StringContent($"e2e-suc-foto-{kind}"), "LocalId" },
            { png, "File", "sucursal.png" },
        };
        await (await chofer.PostAsync("/chofer/sucursal/fotos", form)).ReadOkAsync();
        await chofer.PostOkAsync("/chofer/sucursal", new { pedidoId, kind, lugarId = leones, localId = $"e2e-suc-{kind}" });
    }

    private static async Task<int> ParadaAsync(HttpClient chofer, int pedidoId, string kind)
    {
        var ruta = await chofer.GetOkAsync("/chofer/ruta");
        return ruta.GetProperty("paradas").EnumerateArray()
            .Single(p => p.TryGetProperty("pedidoId", out var id) && id.ValueKind == JsonValueKind.Number && id.GetInt32() == pedidoId
                && p.GetProperty("kind").GetString() == kind)
            .GetProperty("id").GetInt32();
    }

    /// <summary>The ids of the motivos de no realizada that come with a parada in the chofer's ruta.</summary>
    private static async Task<List<int>> MotivosAsync(HttpClient chofer, int paradaId) =>
        (await chofer.GetOkAsync("/chofer/ruta")).GetProperty("paradas").EnumerateArray()
            .Single(p => p.GetProperty("id").GetInt32() == paradaId).GetProperty("motivos").EnumerateArray()
            .Select(m => m.GetProperty("id").GetInt32()).ToList();

    private static async Task<string?> EtapaAsync(HttpClient admin, int pedidoId) =>
        (await admin.GetOkAsync($"/pedidos/{pedidoId}")).GetProperty("card").GetProperty("etapa").GetString();

    private async Task<HttpClient> ChoferAsync() =>
        api.WithToken(await api.SignInOfficeAsync("chofer.e2e", "Chofer.Pruebas2026", "Chofer.Pruebas2026"));

    /// <summary>Ruta E2E with its zona (Centro) visited every day, its chofer and a unidad.</summary>
    private async Task<(int RutaId, int UnidadId)> RutaAsync(HttpClient admin)
    {
        var ruta = await admin.PostOkAsync("/rutas", new { code = Code, name = "Ruta punta a punta", color = "#00897b", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = true });
        var rutaId = ruta.GetProperty("id").GetInt32();
        var zona = await admin.PostOkAsync("/zonas", new
        {
            code = "E2E1", rutaId, zonaNucleoId = (int?)null, active = true,
            polygon = new[] { new { lat = 19.445, lng = -99.145 }, new { lat = 19.445, lng = -99.120 }, new { lat = 19.420, lng = -99.120 }, new { lat = 19.420, lng = -99.145 } },
        });
        await admin.PutOkAsync($"/zonas/{zona.GetProperty("id").GetInt32()}/dias", new { days = Enum.GetNames<DayOfWeek>() });
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Chofer Punta a Punta", userName = "chofer.e2e", email = (string?)null, phone = (string?)null, role = "Chofer",
            initialPassword = "Chofer.Inicial2026", operadorId = (int?)null, createOperador = true, usualRutaId = rutaId,
        });
        await api.SignInOfficeAsync("chofer.e2e", "Chofer.Inicial2026", "Chofer.Pruebas2026");
        var unidad = await admin.PostOkAsync("/unidades", new
        {
            plate = "NY9E2E1", brand = "Nissan", model = "NV200", year = 2023, garmentCapacity = (int?)null, km = 30_000,
            serviceEveryKm = (int?)null, serviceEveryMonths = (int?)null, state = "Activa", notes = (string?)null,
        });
        return (rutaId, unidad.GetProperty("card").GetProperty("id").GetInt32());
    }

    /// <summary>A 1×1 PNG in a form field.</summary>
    private static MultipartFormDataContent PngForm(string field)
    {
        var png = new ByteArrayContent(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
        png.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent { { png, field, "foto.png" } };
    }

    /// <summary>A 1×1 PNG taken at the address.</summary>
    private static MultipartFormDataContent PhotoForm(int paradaId)
    {
        var png = new ByteArrayContent(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
        png.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent
        {
            { new StringContent(paradaId.ToString()), "ParadaId" },
            { new StringContent($"e2e-foto-{paradaId}"), "LocalId" },
            { new StringContent(Lat.ToString(System.Globalization.CultureInfo.InvariantCulture)), "Lat" },
            { new StringContent(Lng.ToString(System.Globalization.CultureInfo.InvariantCulture)), "Lng" },
            { png, "File", "visita.png" },
        };
    }

    /// <summary>The events in the order the steps happen, to compare with the expected list.</summary>
    private static List<string?> EventOrder(IEnumerable<string?> events)
    {
        string[] order = ["RecoleccionAgendada", "ChoferEnCamino", "RecoleccionRealizada", "EntregaConfirmada", "EntregaEnCamino", "Entregado"];
        return events.OrderBy(e => Array.IndexOf(order, e)).ToList();
    }

    private static DateTime BusinessToday() =>
        TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Mexico_City").Date;
}

file static class JsonArray
{
    public static JsonElement First(this JsonElement.ArrayEnumerator items, Func<JsonElement, bool> predicate) => Enumerable.First(items, predicate);
}
