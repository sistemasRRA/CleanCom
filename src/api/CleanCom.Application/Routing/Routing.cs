using CleanCom.Domain.Routing;

namespace CleanCom.Application.Routing;

/// <summary>
/// Which routing engine the API uses (section "Routing" of appsettings or Routing__* variables). Changing it needs no
/// code: set the names, the engine's URL or key, and restart. docs/03-reglas-de-negocio.md, Rutas y optimización.
/// </summary>
public class RoutingOptions
{
    public const string StraightLine = "LineaRecta";
    public const string GraphHopperProvider = "GraphHopper";
    public const string Own = "Propio";

    /// <summary>Values of <see cref="TravelTimes"/> with a provider registered (stage 3 adds Google).</summary>
    public static readonly string[] TravelTimesProviders = [StraightLine, GraphHopperProvider];

    /// <summary>Values of <see cref="Optimizer"/> with an optimizer registered (VROOM or Google later).</summary>
    public static readonly string[] Optimizers = [Own];

    /// <summary>Who answers "how long from A to B".</summary>
    public string TravelTimes { get; set; } = StraightLine;

    /// <summary>Who answers "in which order" when the office presses Optimizar.</summary>
    public string Optimizer { get; set; } = Own;

    /// <summary>Days a kept travel time is used before asking the provider again.</summary>
    public int CacheDays { get; set; } = 30;

    /// <summary>Seconds to wait for the provider before falling back to the straight line and the own optimizer.</summary>
    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>The GraphHopper server (deploy/graphhopper), used when <see cref="TravelTimes"/> is "GraphHopper".</summary>
    public GraphHopperOptions GraphHopper { get; set; } = new();
}

/// <summary>Section Routing:GraphHopper.</summary>
public class GraphHopperOptions
{
    public string Url { get; set; } = "http://localhost:8989/";

    /// <summary>Profile of deploy/graphhopper/config.yml.</summary>
    public string Profile { get; set; } = "car";

    /// <summary>Routes asked at the same time (the open-source server has no matrix: one request per trip).</summary>
    public int Parallelism { get; set; } = 8;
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

    /// <summary>
    /// True when its minutes are with free streets (GraphHopper): they are multiplied by Ruta.FactorTrafico when used.
    /// The kept answers stay as the provider gave them, so a new factor applies at once.
    /// </summary>
    bool FreeFlow { get; }

    /// <summary>What the Rutas screen says about the estimated times, in Spanish.</summary>
    Task<string> DescribeAsync(CancellationToken ct);

    /// <summary>
    /// One leg per request, in the same order; null when the provider cannot route that trip (a point off its map): that
    /// trip is estimated in a straight line. A provider that does not answer at all throws.
    /// </summary>
    Task<IReadOnlyList<Leg?>> LegsAsync(IReadOnlyList<LegRequest> requests, CancellationToken ct);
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
/// <param name="Unrouted">Trips the provider could not route (a point off its map), estimated in a straight line.</param>
public record TravelResult(TravelMatrix Matrix, bool Fallback, int Unrouted = 0);
