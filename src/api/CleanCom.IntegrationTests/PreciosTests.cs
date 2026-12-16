using System.Net;
using System.Text.Json;
using CleanCom.IntegrationTests.Infrastructure;

namespace CleanCom.IntegrationTests;

/// <summary>
/// Precios and Responder rápido (docs/pantallas/oficina/precios.md, responder-rapido.md) over a real SQL Server: the
/// original list loaded at startup, the quote, editing the list and "¿Llegamos?" with the agenda's date.
/// </summary>
[Collection("api")]
public class PreciosTests(ApiFactory api)
{
    [Fact]
    public async Task The_office_quotes_with_the_original_list_and_a_promotion()
    {
        var admin = await api.AdminAsync();
        var list = await admin.GetOkAsync("/precios");
        var groups = list.GetProperty("groups").EnumerateArray().ToList();
        Assert.Equal(["Tintorería", "Planchado", "Lavandería", "Blancos y hogar", "Calzado (7shoes)", "Sastrería", "Piel y especiales"],
            groups.Select(g => g.GetProperty("name").GetString()).Take(7));
        var camisa = Item(groups[0], "Camisa / blusa");
        Assert.Equal(89m, camisa.GetProperty("amount").GetDecimal());
        var kilo = Item(groups[2], "Lavandería por kilo");
        Assert.Equal("Kg", kilo.GetProperty("unit").GetString());
        // The promotions of Promociones in percentage or pesos are the buttons of the quote.
        var promo = list.GetProperty("promociones").EnumerateArray().First(p => p.GetProperty("name").GetString() == "Docena con 15%");

        var quote = await admin.PostOkAsync("/precios/cotizar", new
        {
            items = new[] { new { precioId = Id(camisa), quantity = 2m }, new { precioId = Id(kilo), quantity = 3m } },
            promocionId = (int?)null, discountPercent = 10m, discountAmount = (decimal?)null,
        });
        Assert.Equal(385m, quote.GetProperty("subtotal").GetDecimal());
        Assert.Equal(38.5m, quote.GetProperty("discount").GetDecimal());
        Assert.Equal(346.5m, quote.GetProperty("total").GetDecimal());
        Assert.Equal(2, quote.GetProperty("garments").GetInt32());
        Assert.Contains("2 × Camisa / blusa: $178", quote.GetProperty("text").GetString());

        // "Docena con 15%" is for Planchado: a quote of tintorería and lavandería does not get it, and says why.
        quote = await admin.PostOkAsync("/precios/cotizar", new
        {
            items = new[] { new { precioId = Id(camisa), quantity = 1m } }, promocionId = Id(promo), discountPercent = (decimal?)null, discountAmount = (decimal?)null,
        });
        Assert.Equal(0m, quote.GetProperty("discount").GetDecimal());
        Assert.Contains("es para Planchado", quote.GetProperty("discountNotApplied").GetString());
    }

    [Fact]
    public async Task The_invitado_sees_the_prices_and_quotes_without_discounts()
    {
        var invitado = await api.InvitadoAsync("5530000301");
        var list = await invitado.GetOkAsync("/precios");
        Assert.Empty(list.GetProperty("promociones").EnumerateArray());
        var camisa = Item(list.GetProperty("groups")[0], "Camisa / blusa");
        var quote = await invitado.PostOkAsync("/precios/cotizar", new { items = new[] { new { precioId = Id(camisa), quantity = 3m } } });
        Assert.Equal(267m, quote.GetProperty("total").GetDecimal());
        var discounted = await invitado.PostJsonAsync("/precios/cotizar", new { items = new[] { new { precioId = Id(camisa), quantity = 3m } }, discountPercent = 50m });
        await discounted.ReadProblemAsync(HttpStatusCode.BadRequest);
        // Editing the list and Responder rápido are for the office.
        Assert.Equal(HttpStatusCode.Forbidden, (await invitado.PostJsonAsync("/precios/restaurar", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await invitado.GetAsync("/responder/llegamos?q=03300")).StatusCode);
    }

    [Fact]
    public async Task The_office_edits_the_list_and_can_go_back_to_the_original()
    {
        var admin = await api.AdminAsync();
        try
        {
            var groups = (await admin.GetOkAsync("/precios")).GetProperty("groups").EnumerateArray().ToList();
            // Camisa goes up to $95, "Falda" is removed, a new garment and a new group are added, and a note is set.
            var body = groups.Select((g, i) => new
            {
                lineaServicioId = (int?)Id(g, "lineaServicioId"),
                name = g.GetProperty("name").GetString()!,
                icon = g.GetProperty("icon").GetString(),
                items = g.GetProperty("items").EnumerateArray()
                    .Where(x => !(i == 0 && x.GetProperty("name").GetString() == "Falda"))
                    .Select(x => new
                    {
                        id = (int?)Id(x),
                        name = x.GetProperty("name").GetString()!,
                        amount = i == 0 && x.GetProperty("name").GetString() == "Camisa / blusa" ? 95m : x.GetProperty("amount").GetDecimal(),
                        unit = x.GetProperty("unit").GetString()!,
                    })
                    .Concat(i == 0 ? [new { id = (int?)null, name = "Gorra", amount = 79m, unit = "Pieza" }] : [])
                    .ToList(),
            }).ToList();
            body.Add(new { lineaServicioId = (int?)null, name = "Mascotas", icon = (string?)"🐶", items = new[] { new { id = (int?)null, name = "Cama de mascota", amount = 199m, unit = "Pieza" } }.ToList() });
            var saved = await admin.PutOkAsync("/precios", new { groups = body, note = "Pago al recibir." });
            var tintoreria = saved.GetProperty("groups")[0];
            Assert.Equal(95m, Item(tintoreria, "Camisa / blusa").GetProperty("amount").GetDecimal());
            Assert.DoesNotContain(tintoreria.GetProperty("items").EnumerateArray(), x => x.GetProperty("name").GetString() == "Falda");
            Assert.Equal("Gorra", tintoreria.GetProperty("items").EnumerateArray().Last().GetProperty("name").GetString());
            Assert.Equal("Pago al recibir.", saved.GetProperty("note").GetString());
            // A new group is a new línea de servicio, which Agendar offers too.
            Assert.Equal("Mascotas", saved.GetProperty("groups").EnumerateArray().Last().GetProperty("name").GetString());
            Assert.Contains((await admin.GetOkAsync("/lineas-servicio")).EnumerateArray(), l => l.GetProperty("name").GetString() == "Mascotas" && l.GetProperty("active").GetBoolean());

            var duplicated = await admin.PutAsync("/precios", Json(new { groups = new[] { new { name = "A", items = Array.Empty<object>() }, new { name = "a", items = Array.Empty<object>() } } }));
            Assert.Equal(HttpStatusCode.BadRequest, duplicated.StatusCode);
        }
        finally
        {
            // Back to the original list; the group left out (Mascotas) is given de baja.
            var restored = await admin.PostOkAsync("/precios/restaurar", new { });
            var groups = restored.GetProperty("groups").EnumerateArray().ToList();
            Assert.Equal(89m, Item(groups[0], "Camisa / blusa").GetProperty("amount").GetDecimal());
            Assert.Contains(groups[0].GetProperty("items").EnumerateArray(), x => x.GetProperty("name").GetString() == "Falda");
            var body = groups.Where(g => g.GetProperty("name").GetString() != "Mascotas").Select(g => new
            {
                lineaServicioId = (int?)Id(g, "lineaServicioId"),
                name = g.GetProperty("name").GetString()!,
                icon = g.GetProperty("icon").GetString(),
                items = g.GetProperty("items").EnumerateArray().Select(x => new
                {
                    id = (int?)Id(x), name = x.GetProperty("name").GetString()!, amount = x.GetProperty("amount").GetDecimal(), unit = x.GetProperty("unit").GetString()!,
                }).ToList(),
            });
            var final = await admin.PutOkAsync("/precios", new { groups = body, note = "" });
            Assert.DoesNotContain(final.GetProperty("groups").EnumerateArray(), g => g.GetProperty("name").GetString() == "Mascotas");
            Assert.Equal("", final.GetProperty("note").GetString());
        }
    }

    [Fact]
    public async Task Llegamos_answers_with_the_days_and_the_date_of_the_agenda()
    {
        var admin = await api.AdminAsync();
        var scenario = await api.ScenarioAsync();
        await admin.PostOkAsync("/cobertura", new { postalCode = "03300", neighborhood = "Portales Sur", borough = "Benito Juárez", zonaId = scenario.ZonaId });

        var found = await admin.GetOkAsync("/responder/llegamos?q=03300");
        var result = found.GetProperty("results")[0];
        Assert.True(result.GetProperty("covered").GetBoolean());
        Assert.Equal(["Portales Sur"], result.GetProperty("colonias").EnumerateArray().Select(c => c.GetString()));
        // The date is the agenda's own, for the same zona.
        var agenda = await admin.PostOkAsync("/agenda/disponibilidad", new { zonaId = scenario.ZonaId, turno = "CualquierHora" });
        Assert.Equal(agenda.GetProperty("date").GetString(), result.GetProperty("nextDate").GetString());
        Assert.StartsWith("¡Sí llegamos a Portales Sur (CP 03300)! Pasamos ", result.GetProperty("text").GetString());

        // By colonia too; and a CP out of coverage says so.
        Assert.True((await admin.GetOkAsync("/responder/llegamos?q=portales")).GetProperty("results")[0].GetProperty("covered").GetBoolean());
        var outside = (await admin.GetOkAsync("/responder/llegamos?q=54690")).GetProperty("results")[0];
        Assert.False(outside.GetProperty("covered").GetBoolean());
        Assert.Equal("Por ahora no llegamos al CP 54690.", outside.GetProperty("text").GetString());
        await (await admin.GetAsync("/responder/llegamos?q=a")).ReadProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Prendas_chosen_when_scheduling_are_saved_with_the_pedido_and_bring_their_linea()
    {
        await api.ScenarioAsync();
        var invitado = await api.InvitadoAsync("5530000302");
        var howFoundUs = (await invitado.GetOkAsync("/motivos?type=HowFoundUs"))[0].GetProperty("text").GetString();
        await invitado.PutOkAsync("/yo", new { name = "Pablo Prendas", email = (string?)null, otherPhone = (string?)null, howFoundUs, receivesWhatsApp = true });
        var me = await invitado.PostOkAsync("/yo/direcciones", new
        {
            label = "Casa", street = "Calz. de Tlalpan", exteriorNumber = "1300", interiorNumber = (string?)null, postalCode = "03340",
            neighborhood = "Portales", borough = "Benito Juárez", references = (string?)null, lat = Scenario.Lat, lng = Scenario.Lng, zonaId = (int?)null,
        });
        var groups = (await invitado.GetOkAsync("/precios")).GetProperty("groups").EnumerateArray().ToList();
        var tintoreria = groups.First(g => g.GetProperty("name").GetString() == "Tintorería");
        var planchado = groups.First(g => g.GetProperty("name").GetString() == "Planchado");
        var lavanderia = groups.First(g => g.GetProperty("name").GetString() == "Lavandería");
        var camisa = Item(planchado, "Camisa / blusa");
        var kilo = Item(lavanderia, "Lavandería por kilo");

        // Tintorería chosen by hand; the prendas bring Planchado and Lavandería. Without prendas aproximadas, they are
        // the 3 camisas (the kilos do not count).
        var scheduled = await invitado.PostOkAsync("/agenda/agendar", new
        {
            invitadoId = me.GetProperty("id").GetInt32(),
            addressId = me.GetProperty("addresses")[0].GetProperty("id").GetInt32(),
            turno = "CualquierHora",
            priority = false,
            lineaServicioIds = new[] { Id(tintoreria, "lineaServicioId") },
            prendas = new[] { new { precioId = Id(camisa), quantity = 3m }, new { precioId = Id(kilo), quantity = 2.5m } },
        });
        Assert.True(scheduled.GetProperty("scheduled").GetBoolean());
        var pedidoId = scheduled.GetProperty("pedidoId").GetInt32();

        var seguimiento = await invitado.GetOkAsync($"/yo/pedidos/{pedidoId}/seguimiento");
        var pedido = seguimiento.GetProperty("pedido");
        Assert.Equal(["Lavandería", "Planchado", "Tintorería"],
            pedido.GetProperty("lineasServicio").EnumerateArray().Select(l => l.GetString()).Order());
        Assert.Equal(3, pedido.GetProperty("garmentsApprox").GetInt32());
        var prendas = seguimiento.GetProperty("prendas");
        Assert.Equal(["3 × Camisa / blusa", "2.5 kg de Lavandería por kilo"],
            prendas.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("text").GetString()));
        var expected = 3 * camisa.GetProperty("amount").GetDecimal() + 2.5m * kilo.GetProperty("amount").GetDecimal();
        Assert.Equal(expected, prendas.GetProperty("estimatedTotal").GetDecimal());

        // The office sees them in the pedido's detail.
        var admin = await api.AdminAsync();
        var detail = await admin.GetOkAsync($"/pedidos/{pedidoId}");
        Assert.Equal(2, detail.GetProperty("prendas").GetProperty("items").GetArrayLength());
    }

    private static JsonElement Item(JsonElement group, string name) =>
        group.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("name").GetString() == name);

    private static int Id(JsonElement element, string property = "id") => element.GetProperty(property).GetInt32();

    private static StringContent Json(object body) =>
        new(JsonSerializer.Serialize(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)), System.Text.Encoding.UTF8, "application/json");
}
