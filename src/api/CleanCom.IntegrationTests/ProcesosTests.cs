using System.Net;
using System.Text.Json;
using CleanCom.IntegrationTests.Infrastructure;
using CleanCom.Jobs;
using Hangfire;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// Usuarios › Procesos (docs/pantallas/oficina/usuarios.md#procesos): the nightly jobs in Hangfire and its dashboard,
/// for SuperUser and Administración only. No job runs in the tests (Jobs:Run=false): they are registered by hand.
/// </summary>
[Collection("api")]
public class ProcesosTests(ApiFactory api)
{
    [Fact]
    public async Task The_office_sees_the_nightly_jobs_and_runs_one_now()
    {
        var admin = await api.AdminAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().GetAsync("/procesos")).StatusCode);

        // Not scheduled yet (the API schedules them when it starts, where jobs run): it cannot run one.
        var notScheduled = await admin.PostJsonAsync("/procesos/kpis/ejecutar");
        await notScheduled.ReadProblemAsync(HttpStatusCode.Conflict);

        await new RecurringJobsSetup(api.Services.GetRequiredService<IRecurringJobManager>())
            .StartAsync(CancellationToken.None);

        var list = (await admin.GetOkAsync("/procesos")).EnumerateArray().ToList();
        Assert.Equal(["estatus-crm", "paradas-fijas", "avisos-flota", "kpis", "revisar-turnos", "resumen-flota", "optimizar-rutas"], list.Select(p => p.GetProperty("id").GetString()));
        var kpis = list[3];
        Assert.Equal("Todos los días a las 01:00", kpis.GetProperty("schedule").GetString());
        Assert.Equal("Cada 5 minutos", list[4].GetProperty("schedule").GetString());
        Assert.Equal(JsonValueKind.Null, kpis.GetProperty("lastRun").ValueKind);
        // Next run: 1:00 Mexico City time, within a day.
        var next = kpis.GetProperty("nextRun").GetDateTimeOffset();
        Assert.InRange(next - DateTimeOffset.UtcNow, TimeSpan.Zero, TimeSpan.FromDays(1));
        Assert.Equal(new TimeOnly(1, 0), TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(next, CleanCom.Domain.Time.BusinessTime.TimeZone).DateTime));

        var run = await admin.PostJsonAsync("/procesos/kpis/ejecutar");
        Assert.Equal(HttpStatusCode.NoContent, run.StatusCode);
        kpis = (await admin.GetOkAsync("/procesos")).EnumerateArray().First(p => p.GetProperty("id").GetString() == "kpis");
        Assert.NotEqual(JsonValueKind.Null, kpis.GetProperty("lastRun").ValueKind);
        Assert.Equal("Enqueued", kpis.GetProperty("lastState").GetString());
        Assert.Equal("En espera", kpis.GetProperty("lastStateLabel").GetString());

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostJsonAsync("/procesos/otro/ejecutar")).StatusCode);
    }

    [Fact]
    public async Task Only_administrators_open_the_dashboard()
    {
        var admin = await api.AdminAsync();
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Laura Logística Procesos",
            userName = "logistica.procesos",
            email = (string?)null,
            phone = (string?)null,
            role = "Logistica",
            initialPassword = "Logistica.Inicial2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var logistica = api.WithToken(await api.SignInOfficeAsync("logistica.procesos", "Logistica.Inicial2026", "Logistica.Procesos2026"));
        Assert.Equal(HttpStatusCode.Forbidden, (await logistica.GetAsync("/procesos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await logistica.PostJsonAsync("/procesos/panel")).StatusCode);

        // Without the cookie, the dashboard does not open.
        var browser = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/hangfire")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/hangfire/acceso?ticket=inventado")).StatusCode);

        // The ticket is traded for a cookie limited to the dashboard, and the dashboard opens with it.
        var path = (await admin.PostOkAsync("/procesos/panel")).GetProperty("path").GetString()!;
        Assert.StartsWith("/hangfire/acceso?ticket=", path);
        var access = await browser.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, access.StatusCode);
        Assert.Equal("/hangfire", access.Headers.Location?.OriginalString);
        var cookie = Assert.Single(access.Headers.GetValues("Set-Cookie"));
        Assert.Contains("path=/hangfire", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);

        var dashboard = await browser.GetAsync("/hangfire");
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
        Assert.Contains("Procesos de CleanCom", await dashboard.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/hangfire/recurring")).StatusCode);

        // An administrator moved to another role loses the dashboard at once, even with their cookie still valid.
        var created = await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Adela Administración Procesos",
            userName = "admin.procesos",
            email = (string?)null,
            phone = (string?)null,
            role = "Administracion",
            initialPassword = "Admin.Inicial2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var otherAdmin = api.WithToken(await api.SignInOfficeAsync("admin.procesos", "Admin.Inicial2026", "Admin.Procesos2026"));
        var otherBrowser = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await otherBrowser.GetAsync((await otherAdmin.PostOkAsync("/procesos/panel")).GetProperty("path").GetString()!);
        Assert.Equal(HttpStatusCode.OK, (await otherBrowser.GetAsync("/hangfire")).StatusCode);

        await admin.PutOkAsync($"/usuarios/{created.GetProperty("id").GetInt32()}", new
        {
            fullName = "Adela Administración Procesos",
            email = (string?)null,
            phone = (string?)null,
            role = "Logistica",
            active = true,
            operadorId = (int?)null,
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await otherBrowser.GetAsync("/hangfire")).StatusCode);
    }
}
