using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.Jobs;

public static class DependencyInjection
{
    /// <summary>The job classes Hangfire creates (each run in its own scope).</summary>
    public static IServiceCollection AddJobs(this IServiceCollection services)
    {
        services.AddScoped<CrmStatusJob>();
        services.AddScoped<ParadasFijasJob>();
        services.AddScoped<AvisosFlotaJob>();
        services.AddScoped<KpisJob>();
        services.AddScoped<ShiftChecklistJob>();
        services.AddScoped<FleetSummaryJob>();
        services.AddScoped<RutaAutoOptimizeJob>();
        return services;
    }

    /// <summary>
    /// What makes the jobs run in this process: the schedule of the nightly jobs and the sending of avisos. Hangfire's
    /// server is added by the API with its storage.
    /// </summary>
    public static IServiceCollection AddJobRunners(this IServiceCollection services)
    {
        services.AddHostedService<RecurringJobsSetup>();
        services.AddHostedService<AvisosJob>();
        return services;
    }
}
