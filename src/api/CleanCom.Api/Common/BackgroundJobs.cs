using CleanCom.Domain.Access;
using CleanCom.Infrastructure.Identity;
using CleanCom.Jobs;
using Hangfire;
using Hangfire.Dashboard;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

namespace CleanCom.Api.Common;

/// <summary>
/// Hangfire inside the API process: storage in the same SQL Server database (schema "hangfire", created and updated by
/// Hangfire itself, outside the EF Core migrations), the server that runs the nightly jobs and the dashboard at
/// <see cref="ProcesosAccess.DashboardPath"/> for SuperUser and Administración.
/// </summary>
public static class BackgroundJobs
{
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection.");
        services.AddHangfire(c => c
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(() => new SqlConnection(connectionString), new SqlServerStorageOptions
            {
                SchemaName = "hangfire",
                PrepareSchemaIfNecessary = true,
                // Long polling of the queue (Hangfire 1.8's recommendation for SQL Server).
                QueuePollInterval = TimeSpan.Zero,
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                UseRecommendedIsolationLevel = true,
                DisableGlobalLocks = true,
            }));
        services.AddJobs();
        services.AddSingleton<ProcesosAccess>();
        // The dashboard's buttons (run again, delete) post forms: Hangfire checks them with antiforgery.
        services.AddAntiforgery();

        // Jobs:Run=false: the API only reads Hangfire (the integration tests, or a second instance).
        if (configuration.GetValue("Jobs:Run", true))
        {
            // Few jobs, all at night: two workers are enough and spare the VPS.
            services.AddHangfireServer(o => o.WorkerCount = 2);
            services.AddJobRunners();
        }
        return services;
    }

    /// <summary>The dashboard and the link that opens it from the office web.</summary>
    public static void MapProcesosDashboard(this WebApplication app)
    {
        // The web cannot send its token when it opens a tab: it asks POST /procesos/panel for a one-minute ticket, this
        // address trades it for a cookie limited to the dashboard and redirects there.
        app.MapGet(ProcesosAccess.DashboardPath + "/acceso", (HttpContext http, string? ticket, ProcesosAccess access) =>
        {
            if (access.ReadTicket(ticket) is not { } userId)
            {
                return Results.Content(
                    "<p>La liga para abrir el panel de procesos ya venció. Vuelve a abrirla desde Usuarios › Procesos.</p>",
                    "text/html; charset=utf-8", statusCode: StatusCodes.Status401Unauthorized);
            }
            http.Response.Cookies.Append(ProcesosAccess.CookieName, access.Cookie(userId), new CookieOptions
            {
                HttpOnly = true,
                Secure = http.Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path = http.Request.PathBase + ProcesosAccess.DashboardPath,
                MaxAge = ProcesosAccess.CookieLifetime,
            });
            return Results.Redirect(http.Request.PathBase + ProcesosAccess.DashboardPath);
        }).AllowAnonymous().ExcludeFromDescription();

        app.MapHangfireDashboard(ProcesosAccess.DashboardPath, new DashboardOptions
        {
            DashboardTitle = "Procesos de CleanCom",
            AppPath = null,
            DisplayStorageConnectionString = false,
            // Without this Hangfire only allows local requests; ours checks the cookie and the user in the database.
            Authorization = [],
            AsyncAuthorization = [new ProcesosDashboardAuthorization()],
        })
            // The dashboard is not an endpoint with a token: its own filter decides.
            .AllowAnonymous();
    }
}

/// <summary>
/// The ticket and cookie of the dashboard. Both carry only the user id, protected (signed and encrypted) and with an
/// expiry; the user is checked in the database on every dashboard request, so a user deactivated or moved to another
/// role loses it at once.
/// </summary>
public sealed class ProcesosAccess(IDataProtectionProvider protection)
{
    public const string DashboardPath = "/hangfire";
    public const string CookieName = "cleancom.procesos";
    public static readonly TimeSpan TicketLifetime = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan CookieLifetime = TimeSpan.FromMinutes(30);

    private readonly ITimeLimitedDataProtector tickets = protection.CreateProtector("CleanCom.Procesos.Ticket").ToTimeLimitedDataProtector();
    private readonly ITimeLimitedDataProtector cookies = protection.CreateProtector("CleanCom.Procesos.Cookie").ToTimeLimitedDataProtector();

    public string Ticket(int userId) => tickets.Protect(userId.ToString(), TicketLifetime);

    public string Cookie(int userId) => cookies.Protect(userId.ToString(), CookieLifetime);

    public int? ReadTicket(string? value) => Read(tickets, value);

    public int? ReadCookie(string? value) => Read(cookies, value);

    private static int? Read(ITimeLimitedDataProtector protector, string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        try
        {
            return int.TryParse(protector.Unprotect(value), out var id) ? id : null;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            // Expired, altered or from keys no longer there.
            return null;
        }
    }

    /// <summary>Active, the initial password changed and SuperUser or Administración (the same as Policies.Administrators).</summary>
    public static async Task<bool> IsAdministratorAsync(UserManager<User> users, int userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.Active || user.MustChangePassword) return false;
        var roles = await users.GetRolesAsync(user);
        return roles.Contains(Roles.SuperUser) || roles.Contains(Roles.Administracion);
    }
}

public sealed class ProcesosDashboardAuthorization : IDashboardAsyncAuthorizationFilter
{
    public async Task<bool> AuthorizeAsync(DashboardContext context)
    {
        var http = context.GetHttpContext();
        var access = http.RequestServices.GetRequiredService<ProcesosAccess>();
        return access.ReadCookie(http.Request.Cookies[ProcesosAccess.CookieName]) is { } userId
            && await ProcesosAccess.IsAdministratorAsync(http.RequestServices.GetRequiredService<UserManager<User>>(), userId);
    }
}
