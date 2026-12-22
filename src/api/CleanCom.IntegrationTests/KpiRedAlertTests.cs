using CleanCom.Domain.Kpis;
using CleanCom.Domain.Time;
using CleanCom.IntegrationTests.Infrastructure;
using CleanCom.Jobs;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// "Alerta al responsable cuando su indicador cae en rojo" (docs/03-reglas-de-negocio.md, KPIs, Alerta en rojo): when a
/// week closes, the nightly job emails the responsable the indicators that closed in rojo, once.
/// </summary>
[Collection("api")]
public class KpiRedAlertTests(ApiFactory api)
{
    /// <summary>The red KPI emails sent to that address (the new user also gets their credentials).</summary>
    private IReadOnlyList<CleanCom.Application.Common.EmailMessage> KpiEmails(string address) =>
        api.Emails.To(address).Where(e => e.Subject != "Tu usuario de CleanCom").ToList();

    [Fact]
    public async Task A_week_that_closes_in_red_emails_its_responsable_once_with_the_company_and_ruta_goals()
    {
        var scenario = await api.ScenarioAsync();
        var admin = await api.AdminAsync();
        const string address = "kpi.rojo@example.com";
        var user = await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Gina Gerencia Rojo",
            userName = "kpi.rojo",
            email = address,
            phone = (string?)null,
            role = "Gerencia",
            initialPassword = "Gerencia.2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var userId = user.GetProperty("id").GetInt32();

        // Clientes atendidos (no other test uses it): a verde no week reaches, for the company and for the ruta.
        foreach (var rutaId in new int?[] { null, scenario.RutaId })
        {
            await admin.PutOkAsync($"/metas/{KpiCatalog.ClientesAtendidos}", new
            {
                period = "Semana", responsableUserId = userId, red = (decimal?)null, green = 100_000, superGreen = (decimal?)null,
                validFrom = (DateOnly?)null, rutaId,
            });
        }

        // While the week is open nothing goes.
        await RunAsync();
        Assert.Empty(KpiEmails(address));

        // The night after this week closes (next Monday, 1:00).
        var today = BusinessTime.Date(DateTimeOffset.UtcNow);
        var nextMonday = today.AddDays(7 - ((int)today.DayOfWeek + 6) % 7);
        api.Clock.MoveTo(nextMonday, new TimeOnly(1, 0));
        try
        {
            await RunAsync();
            var email = Assert.Single(KpiEmails(address));
            Assert.Contains("en rojo (Semana del", email.Subject);
            Assert.StartsWith("Hola Gina:", email.Body);
            Assert.Contains("- Clientes atendidos (empresa):", email.Body);
            Assert.Contains("- Clientes atendidos (Ruta ", email.Body);
            Assert.Contains("meta verde 100,000.", email.Body);

            // Again (Ejecutar ahora, or the retry): no second email.
            await RunAsync();
            Assert.Single(KpiEmails(address));
        }
        finally
        {
            api.Clock.Reset();
        }
    }

    private async Task RunAsync()
    {
        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<KpisJob>().RunAsync(CancellationToken.None);
    }
}
