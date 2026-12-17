using System.Text;
using CleanCom.Application.Access;
using CleanCom.Application.Agenda;
using CleanCom.Application.Common;
using CleanCom.Application.Geography;
using CleanCom.Domain.Access;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Identity;
using CleanCom.Infrastructure.Persistence;
using CleanCom.Infrastructure.Routing;
using CleanCom.Infrastructure.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace CleanCom.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Missing ConnectionStrings:DefaultConnection. Set it with dotnet user-secrets or the ConnectionStrings__DefaultConnection variable.");
        }

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IBusinessClock, BusinessClock>();

        services.AddScoped<AuditInterceptor>();
        services.AddScoped<ChangeLogInterceptor>();
        services.AddScoped<RutaChangeInterceptor>();
        services.AddDbContext<CleanComDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql => sql
                .UseNetTopologySuite()
                // Migrations live in database/migrations (CleanCom.Migrations project).
                .MigrationsAssembly("CleanCom.Migrations")
                .MigrationsHistoryTable("__ef_migrations_history"))
            .AddInterceptors(sp.GetRequiredService<AuditInterceptor>(), sp.GetRequiredService<ChangeLogInterceptor>(), sp.GetRequiredService<RutaChangeInterceptor>()));
        services.AddScoped<ICleanComDbContext>(sp => sp.GetRequiredService<CleanComDbContext>());
        services.AddScoped<IAgendaLock, AgendaLock>();
        services.AddScoped<IBulkInserter, BulkInserter>();
        services.AddSingleton<IFileStore, Files.LocalFileStore>();

        // Map of the address form: OpenStreetMap's Nominatim until the Google Cloud keys exist.
        services.AddMemoryCache();
        services.AddHttpClient<IGeocoder, Geography.NominatimGeocoder>(http =>
        {
            http.BaseAddress = new Uri(configuration["Geocoding:Nominatim:Url"] ?? "https://nominatim.openstreetmap.org/");
            // Nominatim asks for a User-Agent that identifies the application (with a contact in production).
            http.DefaultRequestHeaders.UserAgent.ParseAdd(configuration["Geocoding:UserAgent"] ?? "CleanCom/1.0");
            http.Timeout = TimeSpan.FromSeconds(10);
        });

        // Routing engine of the rutas (straight line and own optimizer today; OSRM/VROOM or Google by configuration).
        services.AddRouteProviders(configuration);

        services.AddIdentityCore<User>(o =>
            {
                // Docs: passwords need at least 8 characters, nothing else.
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequiredUniqueChars = 1;
                o.User.RequireUniqueEmail = false;
                o.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789._@-";
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<Role>()
            .AddEntityFrameworkStores<CleanComDbContext>()
            .AddErrorDescriber<SpanishIdentityErrorDescriber>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection("Jwt"))
            .Validate(o => Encoding.UTF8.GetByteCount(o.Key) >= 32, "Jwt:Key needs at least 32 characters. Set it with dotnet user-secrets or the Jwt__Key variable.")
            .ValidateOnStart();

        services.AddScoped<TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.Configure<WebOptions>(configuration.GetSection("Web"));
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IRecipientDirectory, RecipientDirectory>();
        services.AddSingleton<IOfficeWeb, OfficeWeb>();
        // The sign-in code: by SMS (Twilio) once Sms:Twilio is configured, until WhatsApp (Meta) is connected. In
        // development (AccessCodes:LogToConsole) it is also written to the log, and a failed SMS does not stop the sign-in.
        var twilio = configuration.GetSection("Sms:Twilio");
        services.Configure<Messaging.TwilioOptions>(twilio);
        var smsConfigured = twilio.Get<Messaging.TwilioOptions>()?.Configured == true;
        var logCodes = configuration.GetValue<bool>("AccessCodes:LogToConsole");
        if (smsConfigured)
        {
            services.AddHttpClient<Messaging.TwilioSmsSender>(http => http.Timeout = TimeSpan.FromSeconds(15));
        }
        if (smsConfigured && logCodes)
        {
            services.AddSingleton<Messaging.LoggingAccessCodeSender>();
            services.AddTransient<IAccessCodeSender, Messaging.DevelopmentSmsSender>();
        }
        else if (smsConfigured)
        {
            services.AddTransient<IAccessCodeSender>(sp => sp.GetRequiredService<Messaging.TwilioSmsSender>());
        }
        else if (logCodes)
        {
            services.AddSingleton<IAccessCodeSender, Messaging.LoggingAccessCodeSender>();
        }
        else
        {
            services.AddSingleton<IAccessCodeSender, Messaging.UnavailableAccessCodeSender>();
        }
        // Email: SMTP once the mail server is configured (Email:Smtp:Host and From); until then only logged.
        var smtp = configuration.GetSection("Email:Smtp");
        services.Configure<Messaging.SmtpOptions>(smtp);
        if (!string.IsNullOrWhiteSpace(smtp["Host"]) && !string.IsNullOrWhiteSpace(smtp["From"]))
        {
            services.AddSingleton<IEmailSender, Messaging.SmtpEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, Messaging.TestEmailSender>();
        }
        // Avisos (docs/04-integraciones.md): WhatsApp stays in test mode until Meta exists; push goes through Expo once
        // Push:Expo:Enabled is on (the app's EAS project holds the Firebase and Apple keys), else it is only recorded.
        services.AddSingleton<CleanCom.Application.Avisos.IAvisoSender, Messaging.TestWhatsAppSender>();
        var expoPush = configuration.GetSection("Push:Expo");
        services.Configure<Messaging.ExpoPushOptions>(expoPush);
        if (expoPush.GetValue<bool>("Enabled"))
        {
            services.AddHttpClient<Messaging.ExpoPushSender>(http => http.Timeout = TimeSpan.FromSeconds(15));
            services.AddTransient<CleanCom.Application.Avisos.IAvisoSender>(sp => sp.GetRequiredService<Messaging.ExpoPushSender>());
        }
        else
        {
            services.AddSingleton<CleanCom.Application.Avisos.IAvisoSender, Messaging.TestPushSender>();
        }
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IInvitadoAccounts, InvitadoAccounts>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddSingleton<IPermissionStore, PermissionStore>();
        return services;
    }

    /// <summary>
    /// Initial options of editable catalogs that start with content: "Cómo nos conoció", the avisos templates and the
    /// promotions of the demo (sellos and cuponera). Inserted only when the catalog has no row of that type (active or not), so the office's
    /// edits are never undone. Not done with HasData because Reasons already has rows captured by hand and fixed ids
    /// would clash with them.
    /// </summary>
    public static async Task SeedCatalogsAsync(this IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");
        if (!await db.Reasons.AnyAsync(r => r.Type == Domain.Catalogs.ReasonType.HowFoundUs))
        {
            db.Reasons.AddRange(Domain.Catalogs.Reason.HowFoundUsDefaults.Select(text =>
                new Domain.Catalogs.Reason { Type = Domain.Catalogs.ReasonType.HowFoundUs, Text = text, IsDigital = text == Domain.Catalogs.Reason.DigitalDefault }));
            await db.SaveChangesAsync();
            log.LogInformation("Catalog \"Cómo nos conoció\" created with {Count} options", Domain.Catalogs.Reason.HowFoundUsDefaults.Length);
        }
        // Catalogs created before the marketing digital mark: the default option gets it once, while the office has
        // never edited it (an edit stamps modified_at, so unmarking it later is respected).
        var digitalDefault = await db.Reasons.FirstOrDefaultAsync(r => r.Type == Domain.Catalogs.ReasonType.HowFoundUs
            && r.Text == Domain.Catalogs.Reason.DigitalDefault && !r.IsDigital && r.ModifiedAt == null);
        if (digitalDefault is not null && !await db.Reasons.AnyAsync(r => r.Type == Domain.Catalogs.ReasonType.HowFoundUs && r.IsDigital))
        {
            digitalDefault.IsDigital = true;
            await db.SaveChangesAsync();
            // Saving stamps modified_at; clear it so this stays the seed's doing, not an office edit.
            await db.Reasons.Where(r => r.Id == digitalDefault.Id).ExecuteUpdateAsync(s => s.SetProperty(r => r.ModifiedAt, (DateTimeOffset?)null));
            log.LogInformation("\"Cómo nos conoció\": {Text} marked as marketing digital", digitalDefault.Text);
        }

        // Avisos: one template per event, created when its event has none (new events get theirs on the next start).
        var withTemplate = await db.Plantillas.Select(p => p.Evento).ToListAsync();
        var missing = Domain.Avisos.AvisoRules.Defaults().Where(p => !withTemplate.Contains(p.Evento)).ToList();
        if (missing.Count > 0)
        {
            db.Plantillas.AddRange(missing);
            await db.SaveChangesAsync();
            log.LogInformation("Avisos: {Count} templates created", missing.Count);
        }
        // En camino tells the chofer and the plate: a template the office never edited moves to the new texts.
        var templates = Domain.Avisos.AvisoRules.Defaults().ToDictionary(p => p.Evento);
        var enCamino = Domain.Avisos.AvisoRules.PreviousDefaults.Keys.ToArray();
        var outdated = (await db.Plantillas.Where(p => enCamino.Contains(p.Evento)).ToListAsync())
            .Where(p => Domain.Avisos.AvisoRules.PreviousDefaults[p.Evento] == (p.WhatsAppText, p.PushTitle, p.PushText))
            .ToList();
        foreach (var plantilla in outdated)
        {
            var current = templates[plantilla.Evento];
            plantilla.WhatsAppText = current.WhatsAppText;
            plantilla.PushTitle = current.PushTitle;
            plantilla.PushText = current.PushText;
        }
        if (outdated.Count > 0)
        {
            await db.SaveChangesAsync();
            log.LogInformation("Avisos: {Count} en camino templates now tell the chofer and the plate", outdated.Count);
        }

        // Promotions of the demo, per program, only while that program has none (active or not).
        foreach (var (programa, defaults) in new[]
                 {
                     (Domain.Promociones.PromocionPrograma.Sellos, Domain.Promociones.PromocionDefaults.Sellos()),
                     (Domain.Promociones.PromocionPrograma.Cuponera, Domain.Promociones.PromocionDefaults.Cuponera()),
                 })
        {
            if (await db.Promociones.AnyAsync(p => p.Programa == programa))
            {
                continue;
            }
            db.Promociones.AddRange(defaults);
            await db.SaveChangesAsync();
            log.LogInformation("Promotions {Programa} created with {Count} rows", programa, defaults.Count);
        }
        // The original price list, the first time (no price at all, active or not). It renames Planchaduría and Calzado.
        if (!await db.Precios.AnyAsync())
        {
            await Application.Precios.PrecioService.LoadDefaultsAsync(db, CancellationToken.None);
            log.LogInformation("Price list created: {List}", Domain.Precios.PrecioDefaults.ListName);
        }
        // The drafts of the aviso de privacidad and the términos y condiciones, while a type has no version.
        if (await Application.Legal.LegalService.LoadDefaultsAsync(db, CancellationToken.None) is > 0 and var drafts)
        {
            log.LogInformation("Legal documents: {Count} drafts published", drafts);
        }
        // Screens added after the first seed: their initial permissions, while no role has any permission for them.
        foreach (var screen in Domain.Access.Screens.AddedLater)
        {
            if (await db.RolePermissions.AnyAsync(p => p.Screen == screen))
            {
                continue;
            }
            var grants = Domain.Access.Permissions.Later.Where(g => g.Screen == screen).ToList();
            db.RolePermissions.AddRange(grants.Select(g => new Domain.Access.RolePermission { RoleId = g.RoleId, Screen = g.Screen, Level = g.Level }));
            await db.SaveChangesAsync();
            log.LogInformation("Initial permissions of {Screen} given to {Count} roles", screen, grants.Count);
        }
    }

    /// <summary>
    /// Creates the first SuperUser user when there is none and Seed:Admin:UserName and
    /// Seed:Admin:Password are configured. The password must be changed on first sign-in.
    /// </summary>
    public static async Task SeedAdministratorAsync(this IServiceProvider provider, IConfiguration configuration)
    {
        var section = configuration.GetSection("Seed:Admin");
        var userName = section["UserName"];
        var password = section["Password"];
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        using var scope = provider.CreateScope();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");
        try
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            if ((await users.GetUsersInRoleAsync(Roles.SuperUser)).Count > 0)
            {
                return;
            }

            // Databases created before SuperUser existed: the seeded user becomes SuperUser so
            // someone can still open Roles y permisos.
            var existing = await users.FindByNameAsync(userName);
            if (existing is not null)
            {
                var current = await users.GetRolesAsync(existing);
                IdentityErrors.ThrowIfFailed(await users.RemoveFromRolesAsync(existing, current));
                IdentityErrors.ThrowIfFailed(await users.AddToRoleAsync(existing, Roles.SuperUser));
                log.LogInformation("User {UserName} moved to SuperUser", userName);
                return;
            }

            var user = new User
            {
                UserName = userName,
                FullName = section["FullName"] ?? "Administración",
                MustChangePassword = true,
                CreatedAt = scope.ServiceProvider.GetRequiredService<IBusinessClock>().UtcNow,
            };
            IdentityErrors.ThrowIfFailed(await users.CreateAsync(user, password));
            IdentityErrors.ThrowIfFailed(await users.AddToRoleAsync(user, Roles.SuperUser));
            log.LogInformation("Created SuperUser user {UserName}", userName);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Could not create the initial SuperUser user. Have the migrations been applied?");
        }
    }
}
