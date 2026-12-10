using CleanCom.Domain.Common;

namespace CleanCom.Domain.Routing;

/// <summary>Street km and minutes from one point to another.</summary>
public readonly record struct Leg(double Km, int Minutes);

/// <summary>
/// The travel between points that the routing provider gave (docs/03-reglas-de-negocio.md, Rutas y optimización).
/// A pair it does not have is estimated in a straight line (<see cref="RoutePlanner.Travel(GeoPoint?, GeoPoint?, PlanSettings)"/>),
/// so <see cref="StraightLine"/>, the empty matrix, is the straight line for every pair.
/// </summary>
public sealed class TravelMatrix(IReadOnlyDictionary<(GeoPoint From, GeoPoint To), Leg> legs)
{
    public static TravelMatrix StraightLine { get; } = new(new Dictionary<(GeoPoint, GeoPoint), Leg>());

    /// <summary>Pairs given by the provider.</summary>
    public int Count => legs.Count;

    public (double Km, int Minutes) Travel(GeoPoint? from, GeoPoint? to, PlanSettings s) =>
        from is { } a && to is { } b && legs.TryGetValue((a, b), out var leg)
            ? (leg.Km, leg.Minutes)
            : RoutePlanner.Travel(from, to, s);
}

/// <summary>
/// A travel time given by the routing provider, kept so the same pair is not asked twice (each ask may cost). Rows are
/// updated when they get old, never removed. <see cref="Band"/> is the provider's time band (0 when it has no traffic).
/// </summary>
public class TravelLeg : Entity
{
    /// <summary>Routing:TravelTimes that computed it (LineaRecta, Osrm, Google…).</summary>
    public string Provider { get; set; } = "";
    public int Band { get; set; }
    /// <summary>Origin and destination, see <see cref="KeyOf"/>.</summary>
    public string PairKey { get; set; } = "";
    public double Km { get; set; }
    public int Minutes { get; set; }
    public DateTimeOffset CalculatedAt { get; set; }

    /// <summary>"lat,lng&gt;lat,lng" with 6 decimals (about 10 cm).</summary>
    public static string KeyOf(GeoPoint from, GeoPoint to) =>
        FormattableString.Invariant($"{from.Lat:F6},{from.Lng:F6}>{to.Lat:F6},{to.Lng:F6}");
}
