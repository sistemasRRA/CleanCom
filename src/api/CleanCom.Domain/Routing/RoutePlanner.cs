namespace CleanCom.Domain.Routing;

public readonly record struct GeoPoint(double Lat, double Lng);

/// <summary>A parada as the planner sees it. Times are minutes since midnight (Mexico City).</summary>
/// <param name="Location">Null when the parada has no coordinates: its travel time counts as zero and it is flagged.</param>
/// <param name="Position">Current order (1, 2, 3…); 0 when it has none yet.</param>
/// <param name="PositionFixed">Moved by hand: optimizing keeps it in <see cref="Position"/>.</param>
/// <param name="Started">The chofer already started it: it stays at the front.</param>
public record PlanStop(
    int Id,
    GeoPoint? Location,
    int ServiceMinutes,
    int WindowStart,
    int WindowEnd,
    ParadaPlacement Placement,
    int? ViajeId,
    int? ViajeStep,
    int Position,
    bool PositionFixed,
    bool Started,
    int Garments);

/// <summary>Values of the configuration that shape the day (docs/03-reglas-de-negocio.md, Configuración).</summary>
/// <param name="Departure">Ruta.SalidaBase, minutes since midnight.</param>
/// <param name="MaxReturn">Ruta.RegresoMaximo (or the Saturday one), minutes since midnight.</param>
/// <param name="SpeedKmh">Average speed to estimate travel until Google computes it.</param>
/// <param name="DistanceFactor">Street distance over straight-line distance.</param>
/// <param name="LateWeight">Ruta.PesoRetraso: minutes of driving that each minute late at a parada is worth when optimizing.</param>
/// <param name="SlackWeight">Ruta.PesoHolgura: weight of each minute left before a parada's window closes when optimizing.</param>
/// <param name="Start">
/// Where the day starts when it is not the base: the chofer's place mid-shift, with <see cref="Departure"/> as the time
/// from then on. The ruta still returns to <see cref="Base"/>.
/// </param>
public record PlanSettings(
    GeoPoint Base,
    int Departure,
    int MaxReturn,
    int LunchFrom,
    int LunchMinutes,
    double SpeedKmh,
    double DistanceFactor,
    int Capacity,
    double LateWeight,
    double SlackWeight,
    GeoPoint? Start = null)
{
    /// <summary>Where the first trip leaves from: <see cref="Start"/>, or the base.</summary>
    public GeoPoint From => Start ?? Base;
}

/// <param name="Arrival">When the chofer starts the visit, after waiting for its window to open.</param>
/// <param name="LunchAfter">The lunch break goes right after this parada.</param>
public record PlannedStop(int Id, int Order, int Arrival, int Leave, int WaitMinutes, double KmFromPrevious, bool OutOfWindow, bool NoLocation, bool LunchAfter);

public record RoutePlan(IReadOnlyList<PlannedStop> Stops, int? LunchStart, double Km, int ReturnAt, bool Overtime, int Garments, bool OverCapacity);

/// <summary>
/// Estimated times of a ruta and the own optimizer (Routing:Optimizer "Propio"), docs/03-reglas-de-negocio.md, Rutas y
/// optimización. Leaves the base at <see cref="PlanSettings.Departure"/>, waits for each window to open, takes lunch once
/// past <see cref="PlanSettings.LunchFrom"/> and returns to the base. The travel between points comes from a
/// <see cref="TravelMatrix"/> (the routing provider); without one, or for a pair it lacks, it is the straight line.
/// </summary>
public static class RoutePlanner
{
    private const double EarthRadiusKm = 6371;

    /// <summary>Straight-line distance in km.</summary>
    public static double Km(GeoPoint a, GeoPoint b)
    {
        static double Rad(double d) => d * Math.PI / 180;
        var dLat = Rad(b.Lat - a.Lat);
        var dLng = Rad(b.Lng - a.Lng);
        var h = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(Rad(a.Lat)) * Math.Cos(Rad(b.Lat)) * Math.Pow(Math.Sin(dLng / 2), 2);
        return 2 * EarthRadiusKm * Math.Asin(Math.Sqrt(h));
    }

    /// <summary>Straight-line estimate of street km and minutes between two points; unknown points count as zero.</summary>
    public static (double Km, int Minutes) Travel(GeoPoint? from, GeoPoint? to, PlanSettings s)
    {
        if (from is not { } a || to is not { } b)
        {
            return (0, 0);
        }
        var leg = StraightLine(a, b, s.SpeedKmh, s.DistanceFactor);
        return (leg.Km, leg.Minutes);
    }

    /// <summary>Straight line times Ruta.FactorDistancia, at Ruta.VelocidadPromedio.</summary>
    public static Leg StraightLine(GeoPoint from, GeoPoint to, double speedKmh, double distanceFactor)
    {
        var km = Km(from, to) * distanceFactor;
        return new Leg(km, (int)Math.Ceiling(km / speedKmh * 60));
    }

    /// <summary>
    /// The trips <see cref="Schedule"/> takes for the paradas in this order: from the base to each parada with
    /// coordinates, one after the other, and back to the base. A parada without coordinates is skipped (it adds none).
    /// </summary>
    public static IReadOnlyList<(GeoPoint From, GeoPoint To)> Trips(IReadOnlyList<PlanStop> ordered, PlanSettings s)
    {
        var trips = new List<(GeoPoint, GeoPoint)>();
        var here = s.From;
        foreach (var stop in ordered)
        {
            if (stop.Location is { } next)
            {
                trips.Add((here, next));
                here = next;
            }
        }
        trips.Add((here, s.Base));
        return trips;
    }

    /// <summary>Every trip between the start, the base and the paradas, both ways: what <see cref="Optimize"/> may compare.</summary>
    public static IReadOnlyList<(GeoPoint From, GeoPoint To)> AllTrips(IReadOnlyList<PlanStop> stops, PlanSettings s)
    {
        var points = stops.Where(x => x.Location is not null).Select(x => x.Location!.Value).Prepend(s.Base).Prepend(s.From).Distinct().ToList();
        return points.SelectMany(a => points.Where(b => b != a).Select(b => (a, b))).ToList();
    }

    /// <summary>Times for the paradas in the given order.</summary>
    /// <param name="realLunch">
    /// The lunch the chofer really took (LunchRules.Real): it goes where it was taken and the paradas after it are
    /// timed from the moment the chofer is back. Without it, lunch goes after the parada that ends past LunchFrom.
    /// </param>
    /// <param name="travel">Travel between points; null is the straight line.</param>
    public static RoutePlan Schedule(IReadOnlyList<PlanStop> ordered, PlanSettings s, RealLunch? realLunch = null, TravelMatrix? travel = null)
    {
        travel ??= TravelMatrix.StraightLine;
        var stops = new List<PlannedStop>(ordered.Count);
        GeoPoint? here = s.From;
        var now = s.Departure;
        double km = 0;
        int? lunch = null;
        // Taken before the first parada (or after one that is no longer in the ruta): the day goes on from the return.
        if (realLunch is not null && (realLunch.AfterParadaId is null || ordered.All(x => x.Id != realLunch.AfterParadaId)))
        {
            lunch = realLunch.Start;
            now = Math.Max(now, realLunch.Back);
        }

        for (var i = 0; i < ordered.Count; i++)
        {
            var stop = ordered[i];
            var (legKm, legMinutes) = travel.Travel(here, stop.Location, s);
            km += legKm;
            var reach = now + legMinutes;
            var arrival = Math.Max(reach, stop.WindowStart);
            var leave = arrival + stop.ServiceMinutes;
            var lunchAfter = false;
            // Lunch goes after the parada that ends past LunchFrom, never between the pasos of a viaje.
            var nextIsSameViaje = i + 1 < ordered.Count && stop.ViajeId is not null && ordered[i + 1].ViajeId == stop.ViajeId;
            if (realLunch is not null && realLunch.AfterParadaId == stop.Id)
            {
                lunch = realLunch.Start;
                lunchAfter = true;
                now = Math.Max(leave, realLunch.Back);
            }
            else if (realLunch is null && lunch is null && leave >= s.LunchFrom && !nextIsSameViaje && i + 1 < ordered.Count)
            {
                lunch = leave;
                lunchAfter = true;
                now = leave + s.LunchMinutes;
            }
            else
            {
                now = leave;
            }
            stops.Add(new PlannedStop(stop.Id, i + 1, arrival, leave, arrival - reach, Math.Round(legKm, 1),
                arrival > stop.WindowEnd, stop.Location is null, lunchAfter));
            if (stop.Location is not null)
            {
                here = stop.Location;
            }
        }

        var (backKm, backMinutes) = travel.Travel(here, s.Base, s);
        km += backKm;
        var returnAt = now + backMinutes;
        var garments = ordered.Sum(x => x.Garments);
        return new RoutePlan(stops, lunch, Math.Round(km, 1), returnAt, returnAt > s.MaxReturn, garments, garments > s.Capacity);
    }

    /// <summary>
    /// An order of its own: started paradas first, then the ones pinned first, the rest by nearest feasible next
    /// stop (favoring windows that close sooner), and the ones pinned last. The pasos of a viaje keep their order:
    /// a paso can go only after the previous one. A parada moved by hand keeps its position.
    /// </summary>
    /// <param name="travel">Travel between points; null is the straight line.</param>
    public static IReadOnlyList<PlanStop> Optimize(IReadOnlyList<PlanStop> stops, PlanSettings s, TravelMatrix? travel = null)
    {
        travel ??= TravelMatrix.StraightLine;
        var started = stops.Where(x => x.Started).OrderBy(x => x.Position).ToList();
        var pinned = stops.Where(x => !x.Started && x.PositionFixed && x.Position > 0).OrderBy(x => x.Position).ToList();
        var rest = stops.Except(started).Except(pinned).ToList();

        var order = new List<PlanStop>(started);
        GeoPoint? here = s.From;
        var now = s.Departure;
        foreach (var placement in new[] { ParadaPlacement.Primera, ParadaPlacement.Automatica, ParadaPlacement.Ultima })
        {
            var pending = rest.Where(x => x.Placement == placement).ToList();
            while (pending.Count > 0)
            {
                // A paso is ready once the earlier pasos of its viaje are no longer pending in this group.
                var ready = pending.Where(x => x.ViajeId is not { } v
                    || !pending.Any(o => o.ViajeId == v && o.ViajeStep < x.ViajeStep)).ToList();
                if (ready.Count == 0)
                {
                    ready = pending;
                }
                var best = ready.MinBy(x => Score(x, here, now, s, travel))!;
                pending.Remove(best);
                order.Add(best);
                (here, now) = After(best, here, now, s, travel);
            }
        }

        // Paradas moved by hand go back to their position.
        foreach (var stop in pinned)
        {
            order.Insert(Math.Clamp(stop.Position - 1, 0, order.Count), stop);
        }
        return ProvisionalOrder.KeepViajeOrder(order, x => x.ViajeId, x => x.ViajeStep);
    }

    /// <summary>
    /// Cost of going to <paramref name="stop"/> next (the lowest goes): minutes until the visit can start (travel and
    /// waiting for the window), plus each minute late times <see cref="PlanSettings.LateWeight"/>, plus each minute left
    /// before the window closes times <see cref="PlanSettings.SlackWeight"/> (so the one that closes sooner goes first).
    /// </summary>
    private static double Score(PlanStop stop, GeoPoint? here, int now, PlanSettings s, TravelMatrix travel)
    {
        var (_, minutes) = travel.Travel(here, stop.Location, s);
        var reach = now + minutes;
        var arrival = Math.Max(reach, stop.WindowStart);
        var late = Math.Max(0, arrival - stop.WindowEnd);
        var slack = Math.Max(0, stop.WindowEnd - arrival);
        return (arrival - now) + late * s.LateWeight + slack * s.SlackWeight;
    }

    private static (GeoPoint? Here, int Now) After(PlanStop stop, GeoPoint? here, int now, PlanSettings s, TravelMatrix travel)
    {
        var (_, minutes) = travel.Travel(here, stop.Location, s);
        now = Math.Max(now + minutes, stop.WindowStart) + stop.ServiceMinutes;
        return (stop.Location ?? here, now);
    }

    /// <summary>
    /// What an order costs, to compare two orders of the same paradas (the lower is better): the return to the base plus
    /// each minute late at a parada times <see cref="PlanSettings.LateWeight"/>, the weight the optimizer uses.
    /// </summary>
    /// <param name="plan">The <see cref="Schedule"/> of <paramref name="ordered"/>.</param>
    public static double Cost(IReadOnlyList<PlanStop> ordered, RoutePlan plan, PlanSettings s) =>
        plan.ReturnAt + LateMinutes(ordered, plan) * s.LateWeight;

    /// <summary>Minutes past the end of their window, added over the paradas.</summary>
    public static int LateMinutes(IReadOnlyList<PlanStop> ordered, RoutePlan plan) =>
        ordered.Zip(plan.Stops, (stop, planned) => Math.Max(0, planned.Arrival - stop.WindowEnd)).Sum();
}
