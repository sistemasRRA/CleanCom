using CleanCom.Application.Routing;
using CleanCom.Infrastructure.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CleanCom.Tests.Routing;

/// <summary>docs/03-reglas-de-negocio.md, Rutas y optimización: the routing engine is chosen by configuration.</summary>
public class RoutingSetupTests
{
    private static RoutingOptions Options(params (string Key, string Value)[] values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(v => $"Routing:{v.Key}", v => (string?)v.Value))
            .Build();
        var services = new ServiceCollection().AddRouteProviders(configuration).BuildServiceProvider();
        return services.GetRequiredService<IOptions<RoutingOptions>>().Value;
    }

    [Fact]
    public void Without_configuration_it_is_the_straight_line_and_the_own_optimizer()
    {
        var options = Options();
        Assert.Equal(RoutingOptions.StraightLine, options.TravelTimes);
        Assert.Equal(RoutingOptions.Own, options.Optimizer);
    }

    [Fact]
    public void GraphHopper_is_chosen_with_its_server()
    {
        var options = Options(("TravelTimes", "GraphHopper"));
        Assert.Equal(RoutingOptions.GraphHopperProvider, options.TravelTimes);
        Assert.Equal("http://localhost:8989/", options.GraphHopper.Url);
        Assert.Throws<OptionsValidationException>(() => Options(("TravelTimes", "GraphHopper"), ("GraphHopper:Url", "localhost")));
    }

    [Theory]
    [InlineData("TravelTimes", "Waze")]
    [InlineData("Optimizer", "Google")]
    [InlineData("CacheDays", "0")]
    public void An_unknown_engine_stops_the_api(string key, string value)
    {
        var error = Assert.Throws<OptionsValidationException>(() => Options((key, value)));
        Assert.Contains("Routing:", error.Message);
    }
}
