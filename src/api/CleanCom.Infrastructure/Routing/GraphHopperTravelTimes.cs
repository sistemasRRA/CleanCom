using System.Globalization;
using System.Net;
using System.Text.Json;
using CleanCom.Application.Routing;
using CleanCom.Domain.Routing;
using Microsoft.Extensions.Options;

namespace CleanCom.Infrastructure.Routing;

/// <summary>
/// Routing:TravelTimes "GraphHopper": street km and minutes from the GraphHopper server installed next to the API
/// (deploy/graphhopper), with the OpenStreetMap map of Mexico and turn penalties. Free streets (no traffic): the
/// minutes are multiplied by Ruta.FactorTrafico. The open-source server has no matrix, so each trip is one GET /route,
/// <see cref="GraphHopperOptions.Parallelism"/> at a time; the answers are kept in travel_legs.
/// </summary>
public sealed class GraphHopperTravelTimes(HttpClient http, IOptions<RoutingOptions> options) : ITravelTimeProvider
{
    public string Name => RoutingOptions.GraphHopperProvider;

    public bool Cacheable => true;

    public int Band(int departureMinute) => 0;

    public bool FreeFlow => true;

    public Task<string> DescribeAsync(CancellationToken ct) =>
        Task.FromResult("Horas y km por calle (mapa de OpenStreetMap con GraphHopper), ajustados por el factor de tráfico de Operación.");

    public async Task<IReadOnlyList<Leg?>> LegsAsync(IReadOnlyList<LegRequest> requests, CancellationToken ct)
    {
        var settings = options.Value.GraphHopper;
        var legs = new Leg?[requests.Count];
        await Parallel.ForEachAsync(Enumerable.Range(0, requests.Count),
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, settings.Parallelism), CancellationToken = ct },
            async (i, token) => legs[i] = await RouteAsync(requests[i], settings.Profile, token));
        return legs;
    }

    /// <summary>Messages of a trip GraphHopper cannot route: a point off its map, or no road between the two.</summary>
    private static readonly string[] Unroutable = ["Cannot find point", "Connection between locations not found"];

    /// <summary>
    /// One trip. A 400 that says it cannot be routed gives null: that trip goes in a straight line. Anything else (the
    /// server down, a 500, a wrong profile) throws and the whole plan falls back, with its alert.
    /// </summary>
    private async Task<Leg?> RouteAsync(LegRequest r, string profile, CancellationToken ct)
    {
        var url = string.Create(CultureInfo.InvariantCulture,
            $"route?point={r.From.Lat},{r.From.Lng}&point={r.To.Lat},{r.To.Lng}&profile={Uri.EscapeDataString(profile)}&instructions=false&calc_points=false");
        using var response = await http.GetAsync(url, ct);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            if (Unroutable.Any(m => body.Contains(m, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }
            throw new HttpRequestException($"GraphHopper answered 400: {body}");
        }
        response.EnsureSuccessStatusCode();
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var path = json.RootElement.GetProperty("paths")[0];
        var meters = path.GetProperty("distance").GetDouble();
        var milliseconds = path.GetProperty("time").GetDouble();
        return new Leg(meters / 1000, (int)Math.Ceiling(milliseconds / 60_000));
    }
}
