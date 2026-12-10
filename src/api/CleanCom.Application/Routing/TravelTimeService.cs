using CleanCom.Application.Common;
using CleanCom.Application.Operations;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CleanCom.Application.Routing;

/// <summary>
/// The travel times of the plans, from the provider of Routing:TravelTimes (docs/03-reglas-de-negocio.md, Rutas y
/// optimización). A provider that costs is asked once per pair and band: its answers are kept in travel_legs for
/// Routing:CacheDays, so opening a ruta many times asks nothing new. When the provider fails or takes longer than
/// Routing:TimeoutSeconds, the missing legs are the straight line and the plan says so: operation never stops. The
/// minutes of a provider with free streets are multiplied by Ruta.FactorTrafico.
/// </summary>
public class TravelTimeService(
    ITravelTimeProvider provider,
    ICleanComDbContext db,
    IServiceScopeFactory scopes,
    IBusinessClock clock,
    ISettingService settings,
    IOptions<RoutingOptions> options,
    ILogger<TravelTimeService> logger)
{
    /// <summary>Alert of a plan whose times could not come from the provider.</summary>
    public const string FallbackAlert = "Horarios estimados en línea recta: el motor de rutas no respondió.";

    /// <summary>Alert of a plan with trips the provider could not route.</summary>
    public const string UnroutedAlert = "Algunos traslados se estimaron en línea recta: el motor de rutas no ubicó la dirección en su mapa.";

    public string ProviderName => provider.Name;

    public Task<string> DescribeAsync(CancellationToken ct) => provider.DescribeAsync(ct);

    /// <summary>The legs of these trips, kept ones first and the rest from the provider.</summary>
    public async Task<TravelResult> MatrixAsync(IEnumerable<(GeoPoint From, GeoPoint To)> trips, int departureMinute, CancellationToken ct)
    {
        var (legs, fallback, unrouted) = await LegsAsync(trips, departureMinute, ct);
        return new TravelResult(new TravelMatrix(await WithTrafficAsync(legs, ct)), fallback, unrouted);
    }

    /// <summary>
    /// The minutes of a provider with free streets as it gives them, before Ruta.FactorTrafico (kept ones first): what
    /// the real driving is compared with to calibrate the factor. Null when the provider is not one with free streets
    /// (the straight line already carries its traffic) or failed; a trip it cannot route is left out.
    /// </summary>
    public async Task<IReadOnlyDictionary<(GeoPoint From, GeoPoint To), Leg>?> FreeFlowAsync(IEnumerable<(GeoPoint From, GeoPoint To)> trips, int departureMinute, CancellationToken ct)
    {
        if (!provider.FreeFlow)
        {
            return null;
        }
        var (legs, fallback, _) = await LegsAsync(trips, departureMinute, ct);
        return fallback ? null : legs;
    }

    private async Task<(Dictionary<(GeoPoint, GeoPoint), Leg> Legs, bool Fallback, int Unrouted)> LegsAsync(
        IEnumerable<(GeoPoint From, GeoPoint To)> trips, int departureMinute, CancellationToken ct)
    {
        var wanted = trips.Where(t => t.From != t.To).Distinct().ToList();
        var legs = new Dictionary<(GeoPoint, GeoPoint), Leg>();
        if (wanted.Count == 0)
        {
            return (legs, false, 0);
        }

        var band = provider.Band(departureMinute);
        if (provider.Cacheable)
        {
            var keys = wanted.Select(t => TravelLeg.KeyOf(t.From, t.To)).Distinct().ToList();
            var freshSince = clock.UtcNow.AddDays(-options.Value.CacheDays);
            var kept = await db.TravelLegs.AsNoTracking()
                .Where(l => l.Provider == provider.Name && l.Band == band && keys.Contains(l.PairKey) && l.CalculatedAt >= freshSince)
                .ToDictionaryAsync(l => l.PairKey, ct);
            foreach (var trip in wanted)
            {
                if (kept.TryGetValue(TravelLeg.KeyOf(trip.From, trip.To), out var row))
                {
                    legs[trip] = new Leg(row.Km, row.Minutes);
                }
            }
        }

        var missing = wanted.Where(t => !legs.ContainsKey(t)).ToList();
        var fallback = false;
        var unrouted = 0;
        if (missing.Count > 0)
        {
            var computed = await AskAsync(missing, departureMinute, ct);
            if (computed is null)
            {
                fallback = true;
            }
            else
            {
                var routed = new List<((GeoPoint, GeoPoint) Trip, Leg Leg)>();
                for (var i = 0; i < missing.Count; i++)
                {
                    if (computed[i] is { } leg)
                    {
                        legs[missing[i]] = leg;
                        routed.Add((missing[i], leg));
                    }
                    else
                    {
                        unrouted++;
                    }
                }
                if (provider.Cacheable && routed.Count > 0)
                {
                    await KeepAsync(routed, band, ct);
                }
            }
        }
        return (legs, fallback, unrouted);
    }

    /// <summary>
    /// One trip asked now, never kept (where the chofer is changes every minute): the arrival the invitado sees. Null
    /// when the provider fails or cannot route it; the caller estimates the straight line.
    /// </summary>
    public async Task<Leg?> LiveAsync(GeoPoint from, GeoPoint to, int departureMinute, CancellationToken ct)
    {
        if ((await AskAsync([(from, to)], departureMinute, ct))?[0] is not { } leg)
        {
            return null;
        }
        return provider.FreeFlow ? Slowed(leg, await TrafficFactorAsync(ct)) : leg;
    }

    private async Task<IReadOnlyDictionary<(GeoPoint, GeoPoint), Leg>> WithTrafficAsync(Dictionary<(GeoPoint, GeoPoint), Leg> legs, CancellationToken ct)
    {
        if (!provider.FreeFlow || legs.Count == 0)
        {
            return legs;
        }
        var factor = await TrafficFactorAsync(ct);
        return legs.ToDictionary(x => x.Key, x => Slowed(x.Value, factor));
    }

    private async Task<double> TrafficFactorAsync(CancellationToken ct) =>
        (double)await settings.GetDecimalAsync(SettingKeys.RutaTrafficFactor, ct);

    private static Leg Slowed(Leg leg, double factor) => leg with { Minutes = (int)Math.Ceiling(leg.Minutes * factor) };

    private async Task<IReadOnlyList<Leg?>?> AskAsync(IReadOnlyList<(GeoPoint From, GeoPoint To)> trips, int departureMinute, CancellationToken ct)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));
            var legs = await provider.LegsAsync(trips.Select(t => new LegRequest(t.From, t.To, departureMinute)).ToList(), timeout.Token);
            if (legs.Count != trips.Count)
            {
                throw new InvalidOperationException($"The provider returned {legs.Count} legs for {trips.Count} trips.");
            }
            var unrouted = legs.Count(l => l is null);
            if (unrouted > 0)
            {
                logger.LogWarning("Routing provider {Provider} could not route {Count} of {Total} trips", provider.Name, unrouted, trips.Count);
            }
            return legs;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Routing provider {Provider} failed for {Count} trips; the straight line is used", provider.Name, trips.Count);
            return null;
        }
    }

    /// <summary>
    /// Saved apart, in its own scope: the caller may have changes of its own pending (the chofer's flow) that must not be
    /// saved here. A failure only loses the cache (two requests may keep the same pair at once).
    /// </summary>
    private async Task KeepAsync(IReadOnlyList<((GeoPoint From, GeoPoint To) Trip, Leg Leg)> routed, int band, CancellationToken ct)
    {
        var byKey = routed.Select(x => (Key: TravelLeg.KeyOf(x.Trip.From, x.Trip.To), x.Leg))
            .GroupBy(x => x.Key).ToDictionary(g => g.Key, g => g.First().Leg);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var cache = scope.ServiceProvider.GetRequiredService<ICleanComDbContext>();
            var keys = byKey.Keys.ToList();
            var existing = await cache.TravelLegs
                .Where(l => l.Provider == provider.Name && l.Band == band && keys.Contains(l.PairKey))
                .ToDictionaryAsync(l => l.PairKey, ct);
            var now = clock.UtcNow;
            foreach (var (key, leg) in byKey)
            {
                if (!existing.TryGetValue(key, out var row))
                {
                    row = new TravelLeg { Provider = provider.Name, Band = band, PairKey = key };
                    cache.TravelLegs.Add(row);
                }
                row.Km = leg.Km;
                row.Minutes = leg.Minutes;
                row.CalculatedAt = now;
            }
            await cache.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Could not keep {Count} travel times of {Provider}", byKey.Count, provider.Name);
        }
    }
}
