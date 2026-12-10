using CleanCom.Domain.Routing;

namespace CleanCom.Application.Routing;

/// <summary>
/// Which routing engine the API uses (section "Routing" of appsettings or Routing__* variables). Changing it needs no
/// code: set the names, the engine's URL or key, and restart. docs/03-reglas-de-negocio.md, Rutas y optimización.
/// </summary>
public class RoutingOptions
{
    public const string StraightLine = "LineaRecta";
    public const string Own = "Propio";

    /// <summary>Values of <see cref="TravelTimes"/> with a provider registered (stage 2 adds Osrm, stage 3 Google).</summary>
    public static readonly string[] TravelTimesProviders = [StraightLine];

    /// <summary>Values of <see cref="Optimizer"/> with an optimizer registered (stage 2 adds Vroom, stage 3 Google).</summary>
    public static readonly string[] Optimizers = [Own];

    /// <summary>Who answers "how long from A to B".</summary>
    public string TravelTimes { get; set; } = StraightLine;

    /// <summary>Who answers "in which order" when the office presses Optimizar.</summary>
    public string Optimizer { get; set; } = Own;

    /// <summary>Days a kept travel time is used before asking the provider again.</summary>
    public int CacheDays { get; set; } = 30;

    /// <summary>Seconds to wait for the provider before falling back to the straight line and the own optimizer.</summary>
    public int TimeoutSeconds { get; set; } = 10;
}

/// <param name="DepartureMinute">Minutes since midnight (Mexico City) when the trip starts, for providers with traffic.</param>
public record LegRequest(GeoPoint From, GeoPoint To, int DepartureMinute);

/// <summary>
/// "How long from A to B": the straight line today, OSRM or Google Routes later. Registered as a keyed service with its
/// <see cref="Name"/>, the value of Routing:TravelTimes.
/// </summary>
public interface ITravelTimeProvider
{
    string Name { get; }

    /// <summary>
    /// True when asking costs (money or time): its answers are kept in travel_legs and asked once per
    /// <see cref="RoutingOptions.CacheDays"/>. The straight line is computed every time.
    /// </summary>
    bool Cacheable { get; }

    /// <summary>The time band of a departure, for the kept answers (0 when the provider has no traffic).</summary>
    int Band(int departureMinute);

    /// <summary>What the Rutas screen says about the estimated times, in Spanish.</summary>
    Task<string> DescribeAsync(CancellationToken ct);

    /// <summary>One leg per request, in the same order.</summary>
    Task<IReadOnlyList<Leg>> LegsAsync(IReadOnlyList<LegRequest> requests, CancellationToken ct);
}

/// <summary>
/// "In which order": the own optimizer today, VROOM or Google Route Optimization later. Registered as a keyed service
/// with its <see cref="Name"/>, the value of Routing:Optimizer. It returns every parada id once; it must keep the
/// started paradas first, the pinned ones in their position, Primera and Última, and the pasos of a viaje in order.
/// </summary>
public interface IRouteOptimizer
{
    string Name { get; }

    Task<IReadOnlyList<int>> OptimizeAsync(IReadOnlyList<PlanStop> stops, PlanSettings settings, TravelMatrix travel, CancellationToken ct);
}

/// <param name="Fallback">The provider failed or did not answer in time: the missing legs are the straight line.</param>
public record TravelResult(TravelMatrix Matrix, bool Fallback);
