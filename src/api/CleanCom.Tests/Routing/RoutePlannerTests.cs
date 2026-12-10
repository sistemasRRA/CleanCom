using CleanCom.Domain.Routing;

namespace CleanCom.Tests.Routing;

/// <summary>docs/03-reglas-de-negocio.md, Rutas y optimización, and the acceptance criteria of docs/pantallas/oficina/rutas.md.</summary>
public class RoutePlannerTests
{
    private static readonly GeoPoint Leones = new(19.3608092, -99.1968494);

    // 09:00 departure, 18:00 return, lunch 60 min from 13:00, 18 km/h, factor 1.4, 140 prendas, weights 10 (late) and 0.2 (slack).
    private static readonly PlanSettings Settings = new(Leones, 9 * 60, 18 * 60, 13 * 60, 60, 18, 1.4, 140, 10, 0.2);

    private static int H(int hour, int minute = 0) => hour * 60 + minute;

    /// <summary>A point about <paramref name="km"/> km north of Leones in a straight line.</summary>
    private static GeoPoint North(double km) => new(Leones.Lat + km / 111.2, Leones.Lng);

    private static PlanStop Stop(int id, double km, int windowStart = 9 * 60, int windowEnd = 18 * 60,
        ParadaPlacement placement = ParadaPlacement.Automatica, int? viaje = null, int? step = null,
        int position = 0, bool fixedPosition = false, bool started = false, int garments = 0, int service = 15) =>
        new(id, North(km), service, windowStart, windowEnd, placement, viaje, step, position, fixedPosition, started, garments);

    [Fact]
    public void Times_include_travel_service_and_the_return_to_the_base()
    {
        // 5 km straight = 7 km in the street = 24 min at 18 km/h.
        var plan = RoutePlanner.Schedule([Stop(1, 5)], Settings);
        var stop = Assert.Single(plan.Stops);
        Assert.Equal(H(9, 24), stop.Arrival);
        Assert.Equal(H(9, 39), stop.Leave);
        Assert.Equal(H(10, 3), plan.ReturnAt);
        Assert.Equal(14, plan.Km, 0);
        Assert.False(plan.Overtime);
    }

    [Fact]
    public void An_afternoon_parada_waits_for_its_window()
    {
        var plan = RoutePlanner.Schedule([Stop(1, 1, H(13), H(18))], Settings);
        Assert.Equal(H(13), plan.Stops[0].Arrival);
        Assert.True(plan.Stops[0].WaitMinutes > 200);
    }

    [Fact]
    public void A_return_after_18_00_is_overtime()
    {
        // Ruta F today returns at 19:36: a parada that starts at 17:50 and takes an hour.
        var plan = RoutePlanner.Schedule([Stop(1, 2, H(17, 50), H(18), service: 60)], Settings);
        Assert.True(plan.ReturnAt > H(18));
        Assert.True(plan.Overtime);
    }

    [Fact]
    public void A_parada_after_its_window_is_flagged()
    {
        // Wildress Roma at 18:24 with a 4:00 p.m. limit.
        var plan = RoutePlanner.Schedule([Stop(1, 1, H(16, 30), H(18)), Stop(2, 1, H(9), H(16))], Settings);
        Assert.True(plan.Stops[1].OutOfWindow);
        Assert.False(plan.Stops[0].OutOfWindow);
    }

    [Fact]
    public void Lunch_goes_once_after_the_parada_that_ends_past_13_00_but_not_inside_a_viaje()
    {
        var plan = RoutePlanner.Schedule(
        [
            Stop(1, 1, H(12, 30), H(18)),
            Stop(2, 1, viaje: 9, step: 1),
            Stop(3, 1, viaje: 9, step: 2),
            Stop(4, 1),
        ], Settings);
        Assert.Null(plan.Stops.FirstOrDefault(s => s.LunchAfter && s.Id is 1 or 2));
        Assert.True(plan.Stops.Single(s => s.Id == 3).LunchAfter);
        Assert.Equal(1, plan.Stops.Count(s => s.LunchAfter));
        var after = plan.Stops.Single(s => s.Id == 4);
        Assert.True(after.Arrival >= plan.LunchStart + 60);
    }

    [Fact]
    public void Prendas_over_the_unit_capacity_are_flagged()
    {
        var plan = RoutePlanner.Schedule([Stop(1, 1, garments: 90), Stop(2, 2, garments: 60)], Settings);
        Assert.Equal(150, plan.Garments);
        Assert.True(plan.OverCapacity);
    }

    [Fact]
    public void A_viaje_of_3_pasos_stays_in_order_after_optimizing()
    {
        var stops = new[]
        {
            Stop(1, 8),
            Stop(10, 1, viaje: 5, step: 3),
            Stop(2, 2),
            Stop(11, 6, viaje: 5, step: 1),
            Stop(3, 4),
            Stop(12, 3, viaje: 5, step: 2),
        };
        var order = RoutePlanner.Optimize(stops, Settings).Select(s => s.Id).ToList();
        Assert.True(order.IndexOf(11) < order.IndexOf(12) && order.IndexOf(12) < order.IndexOf(10), string.Join(",", order));
        Assert.Equal(6, order.Count);
    }

    [Fact]
    public void A_vuelta_loaded_in_the_morning_is_delivered_in_the_afternoon_with_other_paradas_between()
    {
        // Operadora: paso 1 loads in Leones before 12:00, paso 2 delivers in the afternoon before 14:00.
        var stops = new[]
        {
            Stop(20, 0, H(9), H(12), viaje: 7, step: 1),
            Stop(21, 15, H(13), H(14), viaje: 7, step: 2),
            Stop(1, 2, H(9), H(13)),
            Stop(2, 3, H(9), H(13)),
        };
        var order = RoutePlanner.Optimize(stops, Settings).Select(s => s.Id).ToList();
        Assert.Equal(20, order[0]);
        Assert.Equal(21, order[^1]);
        var plan = RoutePlanner.Schedule(order.Select(id => stops.Single(s => s.Id == id)).ToList(), Settings);
        Assert.All(plan.Stops, s => Assert.False(s.OutOfWindow));
    }

    [Fact]
    public void A_pinned_parada_keeps_its_position_when_optimizing()
    {
        var stops = new[]
        {
            Stop(1, 1, position: 4),
            Stop(2, 9, position: 1, fixedPosition: true),
            Stop(3, 2, position: 2),
            Stop(4, 3, position: 3),
        };
        var order = RoutePlanner.Optimize(stops, Settings).Select(s => s.Id).ToList();
        Assert.Equal(2, order[0]);
        // The rest by distance: nearest first.
        Assert.Equal([1, 3, 4], order.Skip(1));
    }

    [Fact]
    public void Optimizing_visits_the_nearest_first_and_respects_first_last_and_started()
    {
        var stops = new[]
        {
            Stop(1, 6),
            Stop(2, 1),
            Stop(3, 3),
            Stop(4, 10, placement: ParadaPlacement.Primera),
            Stop(5, 0.5, placement: ParadaPlacement.Ultima),
            Stop(6, 12, position: 1, started: true),
        };
        var order = RoutePlanner.Optimize(stops, Settings).Select(s => s.Id).ToList();
        Assert.Equal([6, 4, 1, 3, 2, 5], order);
    }

    [Fact]
    public void Morning_windows_go_before_any_time_paradas_that_are_not_much_closer()
    {
        var stops = new[] { Stop(1, 2), Stop(2, 3, H(9), H(13)) };
        var order = RoutePlanner.Optimize(stops, Settings).Select(s => s.Id).ToList();
        Assert.Equal([2, 1], order);
    }

    [Fact]
    public void Times_come_from_the_travel_matrix_and_a_missing_pair_is_the_straight_line()
    {
        var stop = Stop(1, 5);
        // The provider says 40 min and 12 km from the base; the way back is not in the matrix (straight line: 24 min).
        var matrix = new TravelMatrix(new Dictionary<(GeoPoint, GeoPoint), Leg> { [(Leones, stop.Location!.Value)] = new(12, 40) });
        var plan = RoutePlanner.Schedule([stop], Settings, travel: matrix);
        Assert.Equal(H(9, 40), plan.Stops[0].Arrival);
        Assert.Equal(12, plan.Stops[0].KmFromPrevious);
        Assert.Equal(H(9, 55) + 24, plan.ReturnAt);
    }

    [Fact]
    public void Optimizing_follows_the_travel_matrix()
    {
        // In a straight line 1 is nearer, but by street (the matrix) 2 is: 2 goes first.
        var near = Stop(1, 1);
        var far = Stop(2, 3);
        var matrix = new TravelMatrix(new Dictionary<(GeoPoint, GeoPoint), Leg>
        {
            [(Leones, near.Location!.Value)] = new(9, 35),
            [(Leones, far.Location!.Value)] = new(4, 10),
        });
        Assert.Equal([1, 2], RoutePlanner.Optimize([near, far], Settings).Select(s => s.Id));
        Assert.Equal([2, 1], RoutePlanner.Optimize([near, far], Settings, matrix).Select(s => s.Id));
    }

    [Fact]
    public void The_trips_of_a_plan_skip_paradas_without_coordinates_and_end_at_the_base()
    {
        var a = Stop(1, 2);
        var none = Stop(2, 0) with { Location = null };
        var b = Stop(3, 4);
        var trips = RoutePlanner.Trips([a, none, b], Settings);
        Assert.Equal([(Leones, a.Location!.Value), (a.Location!.Value, b.Location!.Value), (b.Location!.Value, Leones)], trips);
        // Optimizar may compare every pair of the base and the two points, both ways.
        Assert.Equal(6, RoutePlanner.AllTrips([a, none, b], Settings).Count);
    }

    [Theory]
    // Ruta.PesoHolgura 0.2: the morning parada at 6 km goes before the any time one at 2 km (its window closes sooner).
    [InlineData(0.2, new[] { 2, 1 })]
    // 0: only travel and waiting count, so the nearest goes first.
    [InlineData(0.0, new[] { 1, 2 })]
    public void The_slack_weight_comes_from_the_settings(double slackWeight, int[] expected)
    {
        var stops = new[] { Stop(1, 2), Stop(2, 6, H(9), H(13)) };
        var order = RoutePlanner.Optimize(stops, Settings with { SlackWeight = slackWeight }).Select(s => s.Id).ToList();
        Assert.Equal(expected, order);
    }

    [Theory]
    // At 9:00, the any time parada is 3 km away (14 min) and the other, 1.5 km away (7 min), closes at 9:05 (2 min late).
    // Ruta.PesoRetraso 10: being late costs 20, more than the 7 minutes saved, so the any time one goes first.
    [InlineData(10, new[] { 1, 2 })]
    // 1: being late costs only 2, so the nearer one goes first even if late.
    [InlineData(1, new[] { 2, 1 })]
    public void The_late_weight_comes_from_the_settings(double lateWeight, int[] expected)
    {
        var stops = new[] { Stop(1, 3), Stop(2, 1.5, H(8), H(9, 5)) };
        var order = RoutePlanner.Optimize(stops, Settings with { LateWeight = lateWeight, SlackWeight = 0 }).Select(s => s.Id).ToList();
        Assert.Equal(expected, order);
    }
}
