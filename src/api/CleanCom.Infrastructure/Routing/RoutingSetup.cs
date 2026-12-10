using CleanCom.Application.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CleanCom.Infrastructure.Routing;

public static class RoutingSetup
{
    /// <summary>
    /// The routing engine chosen in the "Routing" section (docs/03-reglas-de-negocio.md, Rutas y optimización). Every
    /// provider is registered with its name; Routing:TravelTimes and Routing:Optimizer pick one. An unknown name stops
    /// the API at start, instead of failing in the middle of the day.
    /// </summary>
    public static IServiceCollection AddRouteProviders(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RoutingOptions>()
            .Bind(configuration.GetSection("Routing"))
            .Validate(o => RoutingOptions.TravelTimesProviders.Contains(o.TravelTimes),
                $"Routing:TravelTimes must be one of: {string.Join(", ", RoutingOptions.TravelTimesProviders)}.")
            .Validate(o => RoutingOptions.Optimizers.Contains(o.Optimizer),
                $"Routing:Optimizer must be one of: {string.Join(", ", RoutingOptions.Optimizers)}.")
            .Validate(o => o.CacheDays >= 1 && o.TimeoutSeconds >= 1, "Routing:CacheDays and Routing:TimeoutSeconds must be 1 or more.")
            .ValidateOnStart();

        services.AddKeyedScoped<ITravelTimeProvider, StraightLineTravelTimes>(RoutingOptions.StraightLine);
        services.AddKeyedScoped<IRouteOptimizer, OwnRouteOptimizer>(RoutingOptions.Own);

        services.AddScoped(sp => sp.GetRequiredKeyedService<ITravelTimeProvider>(sp.GetRequiredService<IOptions<RoutingOptions>>().Value.TravelTimes));
        services.AddScoped(sp => sp.GetRequiredKeyedService<IRouteOptimizer>(sp.GetRequiredService<IOptions<RoutingOptions>>().Value.Optimizer));
        services.AddScoped<TravelTimeService>();
        return services;
    }
}
