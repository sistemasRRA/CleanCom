using System.Text.Json;
using CleanCom.Domain.Time;
using CleanCom.IntegrationTests.Infrastructure;
using CleanCom.Jobs;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// The nightly fleet notices (docs/03-reglas-de-negocio.md, Flota): the dates of a unidad whose notice day is today go to
/// the office bell, only for the rules with the Web channel, and once a day.
/// </summary>
[Collection("api")]
public class AvisosFlotaTests(ApiFactory api)
{
    [Fact]
    public async Task The_dates_that_notify_today_go_to_the_bell_once()
    {
        var admin = await api.AdminAsync();
        var today = BusinessTime.Date(DateTimeOffset.UtcNow);
        var unidad = await admin.PostOkAsync("/unidades", new
        {
            plate = "NY9FLT1", brand = "Nissan", model = "NV200", year = 2022, garmentCapacity = (int?)null, km = 12_000,
            serviceEveryKm = (int?)null, serviceEveryMonths = (int?)null, state = "Activa", notes = (string?)null,
            // Without a verificación calendar, so the notices do not depend on today's month.
            verificationExempt = true,
        });
        var unidadId = unidad.GetProperty("card").GetProperty("id").GetInt32();
        // Seguro in 7 days and a payment in 3: notice days of their rules (30,7,0 and 15,3).
        await (await admin.PostAsync($"/unidades/{unidadId}/documentos", Document("Seguro", today.AddDays(7)))).ReadOkAsync();
        await admin.PostOkAsync($"/unidades/{unidadId}/pagos", new { concept = "Tenencia", amount = 1_500m, frequency = "Anual", nextDate = today.AddDays(3), active = true });
        // Tarjeta in 30 days is a notice day too, but its rule goes only by correo.
        await (await admin.PostAsync($"/unidades/{unidadId}/documentos", Document("TarjetaCirculacion", today.AddDays(30)))).ReadOkAsync();

        var rules = (await admin.GetOkAsync("/avisos-flota/reglas")).EnumerateArray().ToList();
        var tarjeta = rules.First(r => r.GetProperty("event").GetString() == "TarjetaCirculacion");
        await admin.PutOkAsync("/avisos-flota/reglas", new[] { Rule(tarjeta, "Correo") });
        try
        {
            await RunJobAsync();
            var notices = await NoticesAsync(admin, unidadId);
            Assert.Equal(2, notices.Count);
            Assert.All(notices, n => Assert.Equal("NY9FLT1", n.GetProperty("unidadPlate").GetString()));
            Assert.Contains(notices, n => n.GetProperty("text").GetString()!.StartsWith("Seguro vence el") && n.GetProperty("text").GetString()!.EndsWith("(en 7 días)."));
            Assert.Contains(notices, n => n.GetProperty("text").GetString()!.StartsWith("Tenencia: pago el"));

            // Again the same day (the API restarted, or "Ejecutar ahora"): nothing new.
            await RunJobAsync();
            Assert.Equal(2, (await NoticesAsync(admin, unidadId)).Count);

            // Attended by anyone, for everyone; the home stops counting it.
            var before = (await admin.GetOkAsync("/inicio")).GetProperty("avisosSinAtender").GetInt32();
            await admin.PostOkAsync($"/avisos-oficina/{notices[0].GetProperty("id").GetInt32()}/atendido");
            Assert.Equal(before - 1, (await admin.GetOkAsync("/inicio")).GetProperty("avisosSinAtender").GetInt32());
        }
        finally
        {
            await admin.PutOkAsync("/avisos-flota/reglas", new[] { Rule(tarjeta, tarjeta.GetProperty("channels").GetString()!) });
        }
    }

    [Fact]
    public async Task The_notices_of_today_go_by_email_to_the_addresses_and_roles_of_their_rules_once()
    {
        var admin = await api.AdminAsync();
        var today = BusinessTime.Date(DateTimeOffset.UtcNow);
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Lorena Logística Flota",
            userName = "logistica.flota",
            email = "logistica.flota@example.com",
            phone = (string?)null,
            role = "Logistica",
            initialPassword = "Logistica.2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var unidad = await admin.PostOkAsync("/unidades", new
        {
            plate = "NY9FLT2", brand = "Nissan", model = "NV200", year = 2022, garmentCapacity = (int?)null, km = 12_000,
            serviceEveryKm = (int?)null, serviceEveryMonths = (int?)null, state = "Activa", notes = (string?)null,
            verificationExempt = true,
        });
        var unidadId = unidad.GetProperty("card").GetProperty("id").GetInt32();
        // Seguro in 7 days notifies today (30,7,0); the tarjeta in 20 days does not (30).
        await (await admin.PostAsync($"/unidades/{unidadId}/documentos", Document("Seguro", today.AddDays(7)))).ReadOkAsync();
        await (await admin.PostAsync($"/unidades/{unidadId}/documentos", Document("TarjetaCirculacion", today.AddDays(20)))).ReadOkAsync();

        var rules = (await admin.GetOkAsync("/avisos-flota/reglas")).EnumerateArray().ToList();
        var seguro = rules.First(r => r.GetProperty("event").GetString() == "Seguro");
        // An address and a role (by its name, with accent).
        await admin.PutOkAsync("/avisos-flota/reglas", new[] { Rule(seguro, "Correo,Web", "flota.pruebas@example.com; Logística") });
        try
        {
            await RunJobAsync();
            foreach (var address in new[] { "flota.pruebas@example.com", "logistica.flota@example.com" })
            {
                var email = Assert.Single(api.Emails.To(address));
                Assert.StartsWith("Avisos de flota:", email.Subject);
                Assert.Contains("NY9FLT2 · Nissan NV200\n- Seguro vence el", email.Body);
                Assert.Contains("(en 7 días).", email.Body);
                Assert.DoesNotContain("Tarjeta de circulación", email.Body);
            }

            // Again the same day: no second email.
            await RunJobAsync();
            Assert.Single(api.Emails.To("flota.pruebas@example.com"));
            Assert.Single(api.Emails.To("logistica.flota@example.com"));
        }
        finally
        {
            await admin.PutOkAsync("/avisos-flota/reglas", new[] { Rule(seguro, seguro.GetProperty("channels").GetString()!) });
        }
    }

    private async Task RunJobAsync()
    {
        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AvisosFlotaJob>().RunAsync(CancellationToken.None);
    }

    private static async Task<List<JsonElement>> NoticesAsync(HttpClient admin, int unidadId) =>
        (await admin.GetOkAsync("/avisos-oficina")).GetProperty("avisos").EnumerateArray()
            .Where(a => a.GetProperty("kind").GetString() == "VencimientoUnidad" && a.GetProperty("unidadId").GetInt32() == unidadId)
            .ToList();

    private static object Rule(JsonElement rule, string channels, string? recipients = null) => new
    {
        @event = rule.GetProperty("event").GetString(),
        daysBefore = rule.GetProperty("daysBefore").GetString(),
        recipients = recipients ?? rule.GetProperty("recipients").GetString(),
        channels,
    };

    private static MultipartFormDataContent Document(string kind, DateOnly validUntil) => new()
    {
        { new StringContent(kind), "Kind" },
        { new StringContent(validUntil.ToString("yyyy-MM-dd")), "ValidUntil" },
    };
}
