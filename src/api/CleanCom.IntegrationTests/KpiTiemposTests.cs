using CleanCom.Application.Common;
using CleanCom.Application.Kpis;
using CleanCom.Application.Routing;
using CleanCom.Domain.Kpis;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;

namespace CleanCom.IntegrationTests;

/// <summary>
/// docs/03-reglas-de-negocio.md, KPIs: "Llegadas a tiempo" compares with the estimate kept when the shift started, and
/// "Factor de tráfico real" compares each trip of the chofer with the free-street minutes of the routing provider.
/// Days long ago, so no other test's week sees them.
/// </summary>
[Collection("api")]
public class KpiTiemposTests(ApiFactory api)
{
    [Fact]
    public async Task An_arrival_is_measured_against_the_estimate_kept_at_the_start_of_the_shift()
    {
        var scenario = await api.ScenarioAsync();
        var date = Today().AddDays(-60);
        // The plan of today would say something else (it leaves at the Ruta.SalidaBase): the kept 12:00 counts.
        var ids = await VisitsAsync(scenario, date, [
            (Kept: new TimeOnly(12, 0), EnCamino: new TimeOnly(11, 50), Arrived: new TimeOnly(12, 10), From: null),
            (Kept: new TimeOnly(12, 30), EnCamino: new TimeOnly(12, 20), Arrived: new TimeOnly(13, 30), From: null),
        ]);

        var rows = (await CalculatorAsync(null, KpiCatalog.LlegadasATiempo, date)).Where(r => ids.Any(id => r.Name == $"Visita {id}")).ToList();
        Assert.Equal(["Llegó 12:10, estimada 12:00", "Llegó 13:30, estimada 12:30 (fuera de tolerancia)"], rows.Select(r => r.Text).Order().ToArray());
    }

    [Fact]
    public async Task The_real_traffic_factor_is_real_driving_over_the_free_street_minutes_of_the_provider()
    {
        var scenario = await api.ScenarioAsync();
        var date = Today().AddDays(-61);
        var phone = new GeoPoint(19.40, -99.15);
        await VisitsAsync(scenario, date, [
            // From the base (no GPS at "En camino"): 30 real minutes for 10 of the provider.
            (Kept: null, EnCamino: new TimeOnly(9, 0), Arrived: new TimeOnly(9, 30), From: null),
            // From where the phone was: 20 for 10.
            (Kept: null, EnCamino: new TimeOnly(10, 0), Arrived: new TimeOnly(10, 20), From: phone),
            // "Llegué" without "En camino": no driving time, not counted.
            (Kept: null, EnCamino: new TimeOnly(11, 0), Arrived: new TimeOnly(11, 0), From: null),
        ]);
        var provider = new FreeStreets();

        var rows = await CalculatorAsync(provider, KpiCatalog.FactorTraficoReal, date);
        Assert.Equal(2, rows.Count);
        Assert.Equal(2.5m, rows.Sum(r => r.Numerator) / rows.Sum(r => r.Denominator));
        Assert.Equal("Salió 09:00: manejo real 30 min, motor 10 min (3.0×)", rows[0].Text);
        Assert.Contains(provider.Asked, t => t.From == phone);

        // The straight line already carries its traffic: nothing to compare with.
        await using (var scope = api.Services.CreateAsyncScope())
        {
            var straight = ActivatorUtilities.CreateInstance<StraightLineTravelTimes>(scope.ServiceProvider);
            Assert.Empty(await CalculatorAsync(straight, KpiCatalog.FactorTraficoReal, date));
        }
    }

    private DateOnly Today()
    {
        using var scope = api.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IBusinessClock>().Today;
    }

    /// <summary>The rows of an indicator on a day, with the configured provider or <paramref name="provider"/>.</summary>
    private async Task<List<KpiRow>> CalculatorAsync(ITravelTimeProvider? provider, string key, DateOnly date)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var calculator = provider is null
            ? scope.ServiceProvider.GetRequiredService<KpiCalculator>()
            : ActivatorUtilities.CreateInstance<KpiCalculator>(scope.ServiceProvider,
                ActivatorUtilities.CreateInstance<TravelTimeService>(scope.ServiceProvider, provider,
                    Options.Create(new RoutingOptions { TravelTimes = provider.Name, CacheDays = 30, TimeoutSeconds = 10 })));
        return [.. await calculator.RowsAsync(key, new DateRange(date, date), CancellationToken.None)];
    }

    /// <summary>Closed visits of the scenario's ruta on a day, each named "Visita {id}", spread north of Leones.</summary>
    private async Task<List<int>> VisitsAsync(Scenario scenario, DateOnly date,
        (TimeOnly? Kept, TimeOnly EnCamino, TimeOnly Arrived, GeoPoint? From)[] visits)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
        var rutaDia = await db.RutaDias.FirstOrDefaultAsync(d => d.RutaId == scenario.RutaId && d.Date == date) ?? new RutaDia { RutaId = scenario.RutaId, Date = date };
        var paradas = visits.Select((v, i) => new Parada
        {
            RutaDia = rutaDia, Kind = ParadaKind.Entrega, Position = i + 1, State = ParadaState.Realizada, Title = "Visita",
            Location = new Point(-99.1968494, 19.3608092 + 0.02 * (i + 1)) { SRID = 4326 },
            EstimatedArrival = v.Kept is { } kept ? BusinessTime.ToUtc(date, kept) : null,
            EnCaminoAt = BusinessTime.ToUtc(date, v.EnCamino),
            EnCaminoLocation = v.From is { } from ? new Point(from.Lng, from.Lat) { SRID = 4326 } : null,
            ArrivedAt = BusinessTime.ToUtc(date, v.Arrived),
            ClosedAt = BusinessTime.ToUtc(date, v.Arrived),
        }).ToList();
        db.Paradas.AddRange(paradas);
        await db.SaveChangesAsync();
        foreach (var p in paradas)
        {
            p.Title = $"Visita {p.Id}";
        }
        await db.SaveChangesAsync();
        return paradas.Select(p => p.Id).ToList();
    }

    /// <summary>A provider with free streets that answers 10 minutes for any trip and remembers what it was asked.</summary>
    private sealed class FreeStreets : ITravelTimeProvider
    {
        public List<(GeoPoint From, GeoPoint To)> Asked { get; } = [];
        public string Name => "CallesLibres";
        public bool Cacheable => false;
        public int Band(int departureMinute) => 0;
        public bool FreeFlow => true;
        public Task<string> DescribeAsync(CancellationToken ct) => Task.FromResult("Motor de prueba.");

        public Task<IReadOnlyList<Leg?>> LegsAsync(IReadOnlyList<LegRequest> requests, CancellationToken ct)
        {
            Asked.AddRange(requests.Select(r => (r.From, r.To)));
            return Task.FromResult<IReadOnlyList<Leg?>>(requests.Select(_ => (Leg?)new Leg(5, 10)).ToList());
        }
    }
}
