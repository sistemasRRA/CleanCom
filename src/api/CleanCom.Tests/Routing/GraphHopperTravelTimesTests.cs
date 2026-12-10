using System.Net;
using System.Text;
using CleanCom.Application.Routing;
using CleanCom.Domain.Routing;
using CleanCom.Infrastructure.Routing;
using Microsoft.Extensions.Options;

namespace CleanCom.Tests.Routing;

/// <summary>
/// The GraphHopper provider against the answers of its GET /route (docs/03-reglas-de-negocio.md, Rutas y optimización).
/// The server itself is installed with deploy/graphhopper.
/// </summary>
public class GraphHopperTravelTimesTests
{
    private static readonly GeoPoint Leones = new(19.3608092, -99.1968494);
    private static readonly GeoPoint Roma = new(19.4194, -99.1617);

    private static (GraphHopperTravelTimes Provider, FakeServer Server) Create(Func<HttpRequestMessage, HttpResponseMessage> answer)
    {
        var server = new FakeServer(answer);
        var http = new HttpClient(server) { BaseAddress = new Uri("http://localhost:8989/") };
        return (new GraphHopperTravelTimes(http, Options.Create(new RoutingOptions())), server);
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task A_route_gives_its_street_km_and_minutes()
    {
        // 8,450 m in 1,234,000 ms (20.6 min) → 8.45 km, 21 min.
        var (provider, server) = Create(_ => Json(HttpStatusCode.OK, """{"paths":[{"distance":8450.0,"time":1234000}]}"""));

        var legs = await provider.LegsAsync([new LegRequest(Leones, Roma, 9 * 60)], CancellationToken.None);

        var leg = Assert.Single(legs)!.Value;
        Assert.Equal(8.45, leg.Km, 3);
        Assert.Equal(21, leg.Minutes);
        var url = Assert.Single(server.Urls);
        Assert.Contains("point=19.3608092,-99.1968494&point=19.4194,-99.1617", url, StringComparison.Ordinal);
        Assert.Contains("profile=car", url, StringComparison.Ordinal);
        Assert.Contains("calc_points=false", url, StringComparison.Ordinal);
        Assert.True(provider.FreeFlow);
        Assert.True(provider.Cacheable);
    }

    [Fact]
    public async Task A_point_off_the_map_is_one_trip_in_a_straight_line_not_the_whole_ruta()
    {
        var (provider, _) = Create(r => r.RequestUri!.Query.Contains("19.4194", StringComparison.Ordinal)
            ? Json(HttpStatusCode.BadRequest, """{"message":"Cannot find point 1: 19.4194,-99.1617","hints":[]}""")
            : Json(HttpStatusCode.OK, """{"paths":[{"distance":1000.0,"time":120000}]}"""));

        var legs = await provider.LegsAsync([new LegRequest(Leones, Roma, 540), new LegRequest(Leones, new GeoPoint(19.37, -99.19), 540)], CancellationToken.None);

        Assert.Null(legs[0]);
        Assert.Equal(2, legs[1]!.Value.Minutes);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, """{"message":"The requested profile 'auto' does not exist"}""")]
    [InlineData(HttpStatusCode.InternalServerError, """{"message":"boom"}""")]
    public async Task A_wrong_profile_or_a_server_error_fails_the_whole_request(HttpStatusCode status, string body)
    {
        var (provider, _) = Create(_ => Json(status, body));
        await Assert.ThrowsAsync<HttpRequestException>(() => provider.LegsAsync([new LegRequest(Leones, Roma, 540)], CancellationToken.None));
    }

    private sealed class FakeServer(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<string> Urls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            lock (Urls)
            {
                Urls.Add(request.RequestUri!.ToString());
            }
            return Task.FromResult(answer(request));
        }
    }
}
