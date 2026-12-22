using CleanCom.Domain.Routing;

namespace CleanCom.Tests.Routing;

/// <summary>docs/03-reglas-de-negocio.md, Rutas y optimización, rule 5: automatic optimization and suggested order.</summary>
public class AutoOptimizeRulesTests
{
    private static readonly GeoPoint Leones = new(19.3608092, -99.1968494);
    private static readonly PlanSettings Settings = new(Leones, 9 * 60, 18 * 60, 13 * 60, 60, 18, 1.4, 140, 10, 0.2);
    private static readonly DateOnly Today = new(2026, 12, 21);
    private static readonly DateTimeOffset Morning = new(2026, 12, 21, 15, 0, 0, TimeSpan.Zero); // 9:00 in Mexico City

    private static int H(int hour, int minute = 0) => hour * 60 + minute;

    private static GeoPoint North(double km) => new(Leones.Lat + km / 111.2, Leones.Lng);

    private static PlanStop Stop(int id, double km, int windowStart = 9 * 60, int windowEnd = 18 * 60) =>
        new(id, North(km), 15, windowStart, windowEnd, ParadaPlacement.Automatica, null, null, 0, false, false, 0);

    [Fact]
    public void The_stamp_changes_when_a_parada_is_added_or_removed_but_not_by_its_order()
    {
        var stamp = AutoOptimizeRules.Stamp([3, 1, 2]);
        Assert.Equal(stamp, AutoOptimizeRules.Stamp([1, 2, 3]));
        Assert.NotEqual(stamp, AutoOptimizeRules.Stamp([1, 2, 3, 4]));
        Assert.NotEqual(stamp, AutoOptimizeRules.Stamp([1, 2]));
        Assert.Equal(32, stamp.Length);
    }

    [Fact]
    public void Before_the_shift_the_ruta_reorders_by_itself_today_and_on_later_days()
    {
        Assert.True(AutoOptimizeRules.ReordersByItself(new RutaDia { Date = Today }, Today));
        Assert.True(AutoOptimizeRules.ReordersByItself(new RutaDia { Date = Today.AddDays(3) }, Today));
        Assert.False(AutoOptimizeRules.ReordersByItself(new RutaDia { Date = Today.AddDays(-1) }, Today));
        // Once the chofer started, only Logística changes the order (a suggestion).
        var started = new RutaDia { Date = Today, ShiftStartedAt = Morning };
        Assert.False(AutoOptimizeRules.ReordersByItself(started, Today));
        Assert.True(AutoOptimizeRules.OnShift(started, Today));
        Assert.False(AutoOptimizeRules.OnShift(new RutaDia { Date = Today, ShiftStartedAt = Morning, ShiftEndedAt = Morning.AddHours(8) }, Today));
    }

    [Fact]
    public void The_daily_optimization_is_due_once_from_its_time()
    {
        var day = new RutaDia { Date = Today };
        Assert.False(AutoOptimizeRules.DailyDue(day, Today, new TimeOnly(6, 58), new TimeOnly(7, 0)));
        Assert.True(AutoOptimizeRules.DailyDue(day, Today, new TimeOnly(7, 0), new TimeOnly(7, 0)));
        // Late (the job was not running at 7:00): still due that day.
        Assert.True(AutoOptimizeRules.DailyDue(day, Today, new TimeOnly(10, 30), new TimeOnly(7, 0)));
        Assert.False(AutoOptimizeRules.DailyDue(new RutaDia { Date = Today, AutoOptimizedAt = Morning }, Today, new TimeOnly(10, 30), new TimeOnly(7, 0)));
        Assert.False(AutoOptimizeRules.DailyDue(new RutaDia { Date = Today.AddDays(1) }, Today, new TimeOnly(10, 30), new TimeOnly(7, 0)));
    }

    [Fact]
    public void The_chofer_is_late_after_more_than_15_minutes_on_the_next_parada()
    {
        var estimated = Morning.AddMinutes(30); // 9:30
        LateCheck[] ruta =
        [
            new(1, ParadaState.Realizada, Morning, Morning),
            new(2, ParadaState.EnCamino, estimated, null),
            new(3, ParadaState.Pendiente, estimated.AddMinutes(40), null),
        ];
        Assert.Null(AutoOptimizeRules.LateParada(ruta, estimated.AddMinutes(15), 15));
        Assert.Equal((2, 16), AutoOptimizeRules.LateParada(ruta, estimated.AddMinutes(16), 15));
        // A parada added after the start has no estimate to compare with.
        Assert.Null(AutoOptimizeRules.LateParada([new LateCheck(4, ParadaState.Pendiente, null, null)], estimated.AddHours(2), 15));
        // Already there: the next one counts.
        Assert.Null(AutoOptimizeRules.LateParada([new LateCheck(2, ParadaState.EnSitio, estimated, estimated.AddMinutes(20))], estimated.AddMinutes(30), 15));
    }

    [Fact]
    public void A_suggestion_must_change_the_order_and_save_at_least_a_minute()
    {
        Assert.False(AutoOptimizeRules.Improves([1, 2], 600, [1, 2], 500));
        Assert.False(AutoOptimizeRules.Improves([1, 2], 600, [2, 1], 599.5));
        Assert.True(AutoOptimizeRules.Improves([1, 2], 600, [2, 1], 590));
    }

    [Fact]
    public void Suggested_order_ids_round_trip_as_text()
    {
        Assert.Equal("5,3,9", AutoOptimizeRules.Join([5, 3, 9]));
        Assert.Equal([5, 3, 9], AutoOptimizeRules.Split("5,3,9"));
        Assert.Empty(AutoOptimizeRules.Split(null));
    }

    [Fact]
    public void Mid_shift_the_plan_starts_where_the_chofer_is_and_at_the_current_time()
    {
        // The chofer is at a parada 5 km north at 11:00: the next one 1 km further takes minutes, not a trip from Leones.
        var fromNow = Settings with { Start = North(5), Departure = H(11) };
        var plan = RoutePlanner.Schedule([Stop(1, 6)], fromNow);
        Assert.InRange(plan.Stops[0].Arrival, H(11, 1), H(11, 10));
        Assert.Equal(H(11), RoutePlanner.Schedule([Stop(1, 5)], fromNow).Stops[0].Arrival);
        // The return is still to the base.
        Assert.True(plan.ReturnAt > plan.Stops[0].Leave + 20);
    }

    [Fact]
    public void Mid_shift_the_optimizer_goes_first_to_what_is_near_the_chofer()
    {
        // From 8 km north: the parada at 7 km goes before the one at 1 km (near Leones), which goes on the way back.
        var fromNow = Settings with { Start = North(8), Departure = H(11) };
        var order = RoutePlanner.Optimize([Stop(1, 1), Stop(2, 7)], fromNow).Select(x => x.Id);
        Assert.Equal([2, 1], order);
        // From Leones it would be the other way.
        Assert.Equal([1, 2], RoutePlanner.Optimize([Stop(1, 1), Stop(2, 7)], Settings).Select(x => x.Id));
    }

    [Fact]
    public void The_cost_adds_the_return_and_each_minute_late_times_its_weight()
    {
        // Ruta: a parada at 10 km that closes at 9:15; it is reached at about 9:47.
        PlanStop[] ordered = [Stop(1, 10, H(9), H(9, 15))];
        var plan = RoutePlanner.Schedule(ordered, Settings);
        var late = RoutePlanner.LateMinutes(ordered, plan);
        Assert.Equal(plan.Stops[0].Arrival - H(9, 15), late);
        Assert.Equal(plan.ReturnAt + late * 10, RoutePlanner.Cost(ordered, plan, Settings));
    }
}
