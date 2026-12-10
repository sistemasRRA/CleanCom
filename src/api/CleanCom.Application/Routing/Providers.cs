using System.Globalization;
using CleanCom.Application.Operations;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Routing;

namespace CleanCom.Application.Routing;

/// <summary>
/// Routing:TravelTimes "LineaRecta": the straight line times Ruta.FactorDistancia, at Ruta.VelocidadPromedio. Free and
/// instant, so it is not kept; it is also what every other provider falls back to.
/// </summary>
public class StraightLineTravelTimes(ISettingService settings) : ITravelTimeProvider
{
    public string Name => RoutingOptions.StraightLine;

    public bool Cacheable => false;

    public int Band(int departureMinute) => 0;

    /// <summary>Ruta.VelocidadPromedio is already an average with traffic.</summary>
    public bool FreeFlow => false;

    public async Task<string> DescribeAsync(CancellationToken ct)
    {
        var (speed, factor) = await ValuesAsync(ct);
        return string.Format(CultureInfo.InvariantCulture, "Horas y km estimados en línea recta × {0:0.##} a {1:0.#} km/h.", factor, speed);
    }

    public async Task<IReadOnlyList<Leg?>> LegsAsync(IReadOnlyList<LegRequest> requests, CancellationToken ct)
    {
        var (speed, factor) = await ValuesAsync(ct);
        return requests.Select(r => (Leg?)RoutePlanner.StraightLine(r.From, r.To, speed, factor)).ToList();
    }

    private async Task<(double Speed, double Factor)> ValuesAsync(CancellationToken ct) =>
        ((double)await settings.GetDecimalAsync(SettingKeys.RutaAverageSpeed, ct),
         (double)await settings.GetDecimalAsync(SettingKeys.RutaDistanceFactor, ct));
}

/// <summary>
/// Routing:Optimizer "Propio": <see cref="RoutePlanner.Optimize"/>, nearest feasible next parada with the weights
/// Ruta.PesoRetraso and Ruta.PesoHolgura. It is also what every other optimizer falls back to.
/// </summary>
public class OwnRouteOptimizer : IRouteOptimizer
{
    public string Name => RoutingOptions.Own;

    public Task<IReadOnlyList<int>> OptimizeAsync(IReadOnlyList<PlanStop> stops, PlanSettings settings, TravelMatrix travel, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<int>>(RoutePlanner.Optimize(stops, settings, travel).Select(x => x.Id).ToList());
}
