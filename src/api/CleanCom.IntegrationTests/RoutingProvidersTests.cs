using System.Text.Json;
using CleanCom.Application.Common;
using CleanCom.Application.Routing;
using CleanCom.Application.Rutas;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CleanCom.IntegrationTests;

/// <summary>
/// docs/03-reglas-de-negocio.md, Rutas y optimización: the routing engine is replaceable. A provider that costs is asked
/// once per pair (travel_legs), and when the provider or the optimizer fail, the straight line and the own optimizer
/// take over and the ruta says so.
/// </summary>
[Collection("api")]
public class RoutingProvidersTests(ApiFactory api)
{
    private static readonly GeoPoint Leones = new(19.3608092, -99.1968494);

    // ---------------- travel times ----------------

    [Fact]
    public async Task Travel_times_of_a_paid_provider_are_kept_and_asked_once()
    {
        var provider = new FakeProvider();
        await using var scope = api.Services.CreateAsyncScope();
        var travel = Travel(scope, provider);
        var (a, b, c) = (Point(1), Point(2), Point(3));

        var first = await travel.MatrixAsync([(a, b), (b, a)], 9 * 60, CancellationToken.None);
        Assert.False(first.Fallback);
        Assert.Equal(2, provider.Asked);
        Assert.Equal(provider.LegFor(a, b).Minutes, first.Matrix.Travel(a, b, null!).Minutes);

        // Opening the ruta again asks nothing; a new pair asks only for itself.
        var again = await travel.MatrixAsync([(a, b), (b, a)], 9 * 60, CancellationToken.None);
        Assert.Equal(2, provider.Asked);
        Assert.Equal(first.Matrix.Travel(b, a, null!), again.Matrix.Travel(b, a, null!));
        await travel.MatrixAsync([(a, b), (b, c)], 9 * 60, CancellationToken.None);
        Assert.Equal(3, provider.Asked);
    }

    [Fact]
    public async Task An_old_kept_time_is_asked_again_and_updated_not_duplicated()
    {
        var provider = new FakeProvider();
        await using var scope = api.Services.CreateAsyncScope();
        var travel = Travel(scope, provider);
        var (a, b) = (Point(4), Point(5));
        await travel.MatrixAsync([(a, b)], 9 * 60, CancellationToken.None);

        var db = scope.ServiceProvider.GetRequiredService<ICleanComDbContext>();
        var key = TravelLeg.KeyOf(a, b);
        await db.TravelLegs.Where(l => l.PairKey == key).ExecuteUpdateAsync(s => s.SetProperty(l => l.CalculatedAt, DateTimeOffset.UtcNow.AddDays(-31)));
        provider.ExtraMinutes = 7;
        var result = await travel.MatrixAsync([(a, b)], 9 * 60, CancellationToken.None);

        Assert.Equal(2, provider.Asked);
        Assert.Equal(provider.LegFor(a, b).Minutes, result.Matrix.Travel(a, b, null!).Minutes);
        var rows = await db.TravelLegs.AsNoTracking().Where(l => l.PairKey == key).ToListAsync();
        Assert.Equal(provider.LegFor(a, b).Minutes, Assert.Single(rows).Minutes);
    }

    [Fact]
    public async Task A_provider_that_fails_or_does_not_answer_in_time_falls_back_to_the_straight_line()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var (a, b) = (Point(6), Point(7));

        var failing = await Travel(scope, new FakeProvider { Fails = true }).MatrixAsync([(a, b)], 9 * 60, CancellationToken.None);
        Assert.True(failing.Fallback);
        Assert.Equal(0, failing.Matrix.Count);

        var slow = new FakeProvider { Delay = TimeSpan.FromSeconds(5) };
        var late = await Travel(scope, slow, timeoutSeconds: 1).MatrixAsync([(a, b)], 9 * 60, CancellationToken.None);
        Assert.True(late.Fallback);
        Assert.Null(await Travel(scope, new FakeProvider { Fails = true }).LiveAsync(a, b, 9 * 60, CancellationToken.None));
    }

    [Fact]
    public async Task The_minutes_of_a_provider_with_free_streets_are_slowed_by_the_traffic_factor()
    {
        var admin = await api.AdminAsync();
        var provider = new FakeProvider { FreeFlow = true };
        var (a, b) = (Point(8), Point(9));
        var raw = provider.LegFor(a, b).Minutes;
        await admin.PutOkAsync("/configuracion", new { key = "Ruta.FactorTrafico", value = "1.5", effectiveFrom = (DateTimeOffset?)null, note = "Prueba del factor de tráfico" });
        try
        {
            await using var scope = api.Services.CreateAsyncScope();
            var result = await Travel(scope, provider).MatrixAsync([(a, b)], 9 * 60, CancellationToken.None);
            Assert.Equal((int)Math.Ceiling(raw * 1.5), result.Matrix.Travel(a, b, null!).Minutes);

            // Kept as the provider gave it, so a new factor applies at once.
            var key = TravelLeg.KeyOf(a, b);
            var kept = await scope.ServiceProvider.GetRequiredService<ICleanComDbContext>().TravelLegs.AsNoTracking().SingleAsync(l => l.PairKey == key);
            Assert.Equal(raw, kept.Minutes);
        }
        finally
        {
            await admin.PutOkAsync("/configuracion", new { key = "Ruta.FactorTrafico", value = "1", effectiveFrom = (DateTimeOffset?)null, note = "Fin de la prueba" });
        }
    }

    [Fact]
    public async Task A_trip_the_provider_cannot_route_is_a_straight_line_and_the_ruta_says_so()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var (a, b, offMap) = (Point(10), Point(11), Point(12));
        var result = await Travel(scope, new FakeProvider { OffMap = offMap }).MatrixAsync([(a, b), (b, offMap)], 9 * 60, CancellationToken.None);
        Assert.False(result.Fallback);
        Assert.Equal(1, result.Unrouted);
        Assert.Equal(1, result.Matrix.Count);

        var (rutaId, rutaDiaId) = await RutaWithParadasAsync("RPROV3");
        try
        {
            // "Insumos norte" (Leones + 0.03 of latitude) is off the map of the provider.
            var provider = new FakeProvider { OffMap = new GeoPoint(Leones.Lat + 0.03, Leones.Lng) };
            var rutas = ActivatorUtilities.CreateInstance<RutaDiaService>(scope.ServiceProvider, Travel(scope, provider));
            var plan = await rutas.PlanAsync(rutaDiaId, CancellationToken.None);
            Assert.Contains(TravelTimeService.UnroutedAlert, plan.Alerts);
            Assert.DoesNotContain(TravelTimeService.FallbackAlert, plan.Alerts);
        }
        finally
        {
            await DeactivateAsync(rutaId);
        }
    }

    // ---------------- the ruta ----------------

    [Fact]
    public async Task The_ruta_says_when_its_times_are_in_a_straight_line_because_the_provider_failed()
    {
        var (rutaId, rutaDiaId) = await RutaWithParadasAsync("RPROV1");
        try
        {
            await using var scope = api.Services.CreateAsyncScope();
            var rutas = ActivatorUtilities.CreateInstance<RutaDiaService>(scope.ServiceProvider, Travel(scope, new FakeProvider { Fails = true }));

            var plan = await rutas.PlanAsync(rutaDiaId, CancellationToken.None);
            Assert.Contains(TravelTimeService.FallbackAlert, plan.Alerts);

            // The configured one (the straight line) does not fail.
            var normal = scope.ServiceProvider.GetRequiredService<RutaDiaService>();
            Assert.DoesNotContain(TravelTimeService.FallbackAlert, (await normal.PlanAsync(rutaDiaId, CancellationToken.None)).Alerts);
        }
        finally
        {
            await DeactivateAsync(rutaId);
        }
    }

    [Fact]
    public async Task The_order_of_another_optimizer_is_used_and_a_failing_one_gives_way_to_the_own()
    {
        var (rutaId, rutaDiaId) = await RutaWithParadasAsync("RPROV2");
        try
        {
            await OptimizersAsync(rutaDiaId);
        }
        finally
        {
            await DeactivateAsync(rutaId);
        }
    }

    private async Task OptimizersAsync(int rutaDiaId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var own = Ids(await scope.ServiceProvider.GetRequiredService<RutaDiaService>().OptimizeAsync(rutaDiaId, CancellationToken.None));

        // An engine that orders the other way round: its order stays.
        var reversed = ActivatorUtilities.CreateInstance<RutaDiaService>(scope.ServiceProvider, (IRouteOptimizer)new FakeOptimizer(ids => ids.Reverse().ToList()));
        var plan = await reversed.OptimizeAsync(rutaDiaId, CancellationToken.None);
        Assert.Equal(own.AsEnumerable().Reverse(), Ids(plan));
        Assert.DoesNotContain(RutaDiaService.OptimizerFallbackAlert, plan.Alerts);

        // One that fails, or leaves a parada out: the own order, with the alert.
        foreach (var broken in new[] { new FakeOptimizer(_ => throw new HttpRequestException("sin servicio")), new FakeOptimizer(ids => ids.Skip(1).ToList()) })
        {
            var rutas = ActivatorUtilities.CreateInstance<RutaDiaService>(scope.ServiceProvider, (IRouteOptimizer)broken);
            var fallback = await rutas.OptimizeAsync(rutaDiaId, CancellationToken.None);
            Assert.Equal(own, Ids(fallback));
            Assert.Contains(RutaDiaService.OptimizerFallbackAlert, fallback.Alerts);
        }
    }

    // ---------------- helpers ----------------

    /// <summary>A point about <paramref name="n"/> km north of Leones, moved a little on every run.</summary>
    private static GeoPoint Point(int n) => new(Leones.Lat + n / 111.2 + Random.Shared.NextDouble() / 1000, Leones.Lng + Random.Shared.NextDouble() / 1000);

    private static TravelTimeService Travel(AsyncServiceScope scope, ITravelTimeProvider provider, int timeoutSeconds = 10) =>
        ActivatorUtilities.CreateInstance<TravelTimeService>(scope.ServiceProvider, provider,
            Options.Create(new RoutingOptions { TravelTimes = provider.Name, CacheDays = 30, TimeoutSeconds = timeoutSeconds }));

    private static List<int> Ids(RutaPlanDto plan) => plan.Paradas.OrderBy(p => p.Order).Select(p => p.Id).ToList();

    /// <summary>
    /// The test rutas end inactive: other tests (KPIs) count on their ruta being the only active one. Directly in the
    /// table, since the API asks for every field of the ruta.
    /// </summary>
    private async Task DeactivateAsync(int rutaId)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICleanComDbContext>().Rutas.Where(r => r.Id == rutaId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Active, false));
    }

    /// <summary>A new ruta with three paradas de un día, spread around Leones, on a coming working day.</summary>
    private async Task<(int RutaId, int RutaDiaId)> RutaWithParadasAsync(string code)
    {
        var admin = await api.AdminAsync();
        var ruta = await admin.PostOkAsync("/rutas", new { code, name = $"Ruta {code}", color = "#3949ab", cupoParadas = (int?)null, recoleccionGoal = (int?)null, maxReturnTime = (string?)null, maxReturnTimeSaturday = (string?)null, active = true });
        var rutaId = ruta.GetProperty("id").GetInt32();
        var day = BusinessTime.Date(DateTimeOffset.UtcNow).AddDays(9);
        if (day.DayOfWeek == DayOfWeek.Sunday)
        {
            day = day.AddDays(1);
        }
        JsonElement plan = default;
        foreach (var (name, lat, lng) in new[] { ("Insumos norte", 0.03, 0.0), ("Insumos oriente", 0.0, 0.04), ("Insumos sur", -0.02, 0.01) })
        {
            plan = await admin.PostOkAsync("/paradas", new
            {
                rutaId, date = day, name, category = "Insumos", kind = "Entrega", turno = "CualquierHora", placement = "Automatica",
                carried = (string?)null, driverNotes = (string?)null,
                pasos = new[] { new { lugarId = (int?)null, address = $"{name}, CDMX", lat = Leones.Lat + lat, lng = Leones.Lng + lng, mapsLink = (string?)null, kind = (string?)null, turno = (string?)null, before = (string?)null, activity = (string?)null, notes = (string?)null } },
            });
        }
        return (rutaId, plan.GetProperty("rutaDiaId").GetInt32());
    }

    /// <summary>A provider that costs: answers 2 min per straight km plus <see cref="ExtraMinutes"/>, and counts each leg asked.</summary>
    private sealed class FakeProvider : ITravelTimeProvider
    {
        public int Asked { get; private set; }
        public int ExtraMinutes { get; set; }
        public bool Fails { get; init; }
        public TimeSpan Delay { get; init; }

        public string Name => "Prueba";
        public bool Cacheable => true;
        public int Band(int departureMinute) => departureMinute / 60;
        public bool FreeFlow { get; init; }
        /// <summary>Trips it cannot route (null), as GraphHopper with a point off its map.</summary>
        public GeoPoint? OffMap { get; init; }
        public Task<string> DescribeAsync(CancellationToken ct) => Task.FromResult("Motor de prueba.");

        public Leg LegFor(GeoPoint a, GeoPoint b)
        {
            var km = RoutePlanner.Km(a, b);
            return new Leg(km * 1.3, (int)Math.Ceiling(km * 2) + ExtraMinutes);
        }

        public async Task<IReadOnlyList<Leg?>> LegsAsync(IReadOnlyList<LegRequest> requests, CancellationToken ct)
        {
            await Task.Delay(Delay, ct);
            if (Fails)
            {
                throw new HttpRequestException("El motor de prueba no responde.");
            }
            Asked += requests.Count;
            return requests.Select(r => Near(r.From, OffMap) || Near(r.To, OffMap) ? null : (Leg?)LegFor(r.From, r.To)).ToList();
        }
    }

    private static bool Near(GeoPoint a, GeoPoint? b) => b is { } p && Math.Abs(a.Lat - p.Lat) < 1e-6 && Math.Abs(a.Lng - p.Lng) < 1e-6;

    private sealed class FakeOptimizer(Func<IReadOnlyList<int>, IReadOnlyList<int>> order) : IRouteOptimizer
    {
        public string Name => "Prueba";

        public Task<IReadOnlyList<int>> OptimizeAsync(IReadOnlyList<PlanStop> stops, PlanSettings settings, TravelMatrix travel, CancellationToken ct) =>
            Task.FromResult(order(stops.Select(s => s.Id).ToList()));
    }
}
