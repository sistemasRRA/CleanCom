using CleanCom.Domain.Common;
using CleanCom.Domain.Routing;

namespace CleanCom.Tests.Routing;

/// <summary>Comida del chofer (docs/03-reglas-de-negocio.md).</summary>
public class LunchRulesTests
{
    private static readonly GeoPoint Leones = new(19.3608092, -99.1968494);

    // 09:00 departure, 18:00 return, lunch 60 min from 13:00, 18 km/h, factor 1.4, 140 prendas.
    private static readonly PlanSettings Settings = new(Leones, 9 * 60, 18 * 60, 13 * 60, 60, 18, 1.4, 140, 10, 0.2);

    private static int H(int hour, int minute = 0) => hour * 60 + minute;

    private static PlanStop Stop(int id, double km) =>
        new(id, new GeoPoint(Leones.Lat + km / 111.2, Leones.Lng), 15, H(9), H(18), ParadaPlacement.Automatica, null, null, 0, false, false, 0);

    [Fact]
    public void Lunch_is_once_a_day_and_between_visits()
    {
        LunchRules.EnsureCanStart(null, visitInProgress: false);
        Assert.Contains("Ya tomaste", Assert.Throws<DomainException>(() => LunchRules.EnsureCanStart(DateTimeOffset.UtcNow, false)).Message);
        Assert.Contains("visita en curso", Assert.Throws<DomainException>(() => LunchRules.EnsureCanStart(null, true)).Message);
        Assert.Contains("No has salido", Assert.Throws<DomainException>(() => LunchRules.EnsureCanEnd(null, null)).Message);
        Assert.Contains("Ya regresaste", Assert.Throws<DomainException>(() => LunchRules.EnsureCanEnd(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)).Message);
    }

    [Fact]
    public void While_eating_the_return_is_the_start_plus_comida_minutos()
    {
        // Example of the document: left to eat at 13:10 with 60 minutes and not back yet → back at 14:10.
        Assert.Equal(new RealLunch(7, H(13, 10), H(14, 10)), LunchRules.Real(H(13, 10), null, 60, 7));
        Assert.Equal(H(13, 40), LunchRules.Real(H(13, 10), H(13, 40), 60, 7).Back);
    }

    [Fact]
    public void Back_from_lunch_the_next_paradas_are_timed_from_the_return()
    {
        // Lunch taken after parada 1, back at 15:00: parada 2 (5 km from parada 1 → 24 min) arrives 15:24.
        var stops = new[] { Stop(1, 5), Stop(2, 10) };
        var plan = RoutePlanner.Schedule(stops, Settings, new RealLunch(1, H(14), H(15)));
        Assert.True(plan.Stops[0].LunchAfter);
        Assert.Equal(H(14), plan.LunchStart);
        Assert.Equal(H(15, 24), plan.Stops[1].Arrival);
        Assert.Equal(1, plan.Stops.Count(s => s.LunchAfter));
    }

    [Fact]
    public void A_lunch_before_the_first_parada_moves_the_whole_day()
    {
        var plan = RoutePlanner.Schedule([Stop(1, 5)], Settings, new RealLunch(null, H(9), H(10)));
        Assert.Equal(H(10, 24), plan.Stops[0].Arrival);
        Assert.DoesNotContain(plan.Stops, s => s.LunchAfter);
    }

    [Fact]
    public void A_lunch_back_earlier_than_the_plan_does_not_move_paradas_back()
    {
        // Parada 1 is planned to end at 9:39; a real lunch "back" at 9:30 cannot put parada 2 before that.
        var plan = RoutePlanner.Schedule([Stop(1, 5), Stop(2, 10)], Settings, new RealLunch(1, H(9, 20), H(9, 30)));
        Assert.Equal(H(10, 3), plan.Stops[1].Arrival);
    }

    [Fact]
    public void The_end_of_lunch_is_never_before_its_start()
    {
        var start = new DateTimeOffset(2026, 12, 1, 19, 0, 0, TimeSpan.Zero);
        Assert.Equal(start, LunchRules.End(start, start.AddMinutes(-5)));
        Assert.Equal(start.AddMinutes(50), LunchRules.End(start, start.AddMinutes(50)));
    }
}
