using System.Net;
using CleanCom.IntegrationTests.Infrastructure;

namespace CleanCom.IntegrationTests;

/// <summary>Catalogs of Operación: nothing is deleted, "eliminar" is a logical deactivation (CLAUDE.md).</summary>
[Collection("api")]
public class CatalogTests(ApiFactory api)
{
    [Fact]
    public async Task Deleting_a_lugar_deactivates_it_and_keeps_it_in_the_database()
    {
        var admin = await api.AdminAsync();
        var lugar = await admin.PostOkAsync("/lugares", new { name = "Bodega de pruebas", type = "Bodega", address = "Calz. de Tlalpan 1200", lat = 19.37, lng = -99.17, openingHours = (string?)null, active = true });
        var id = lugar.GetProperty("id").GetInt32();

        var deleted = await admin.DeleteAsync($"/lugares/{id}");
        var active = await admin.GetOkAsync("/lugares");
        var all = await admin.GetOkAsync("/lugares?includeInactive=true");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.DoesNotContain(active.EnumerateArray(), l => l.GetProperty("id").GetInt32() == id);
        var kept = Assert.Single(all.EnumerateArray(), l => l.GetProperty("id").GetInt32() == id);
        Assert.False(kept.GetProperty("active").GetBoolean());
    }

    [Fact]
    public async Task The_base_is_the_lugar_of_type_Base_and_there_is_always_exactly_one()
    {
        var admin = await api.AdminAsync();
        var leones = Assert.Single((await admin.GetOkAsync("/lugares")).EnumerateArray(), l => l.GetProperty("type").GetString() == "Base");
        var id = leones.GetProperty("id").GetInt32();
        object Leones(string type, bool active, double? lat) => new
        {
            name = leones.GetProperty("name").GetString(),
            type,
            address = leones.GetProperty("address").GetString(),
            lat,
            lng = lat is null ? (double?)null : leones.GetProperty("lng").GetDouble(),
            openingHours = (string?)null,
            active,
        };

        var second = await admin.PostJsonAsync("/lugares", new { name = "Otra base", type = "Base", address = "Calz. de Tlalpan 1200", lat = 19.37, lng = -99.17, openingHours = (string?)null, active = true });
        var deactivated = await admin.DeleteAsync($"/lugares/{id}");
        var turnedIntoTienda = await admin.PutJsonAsync($"/lugares/{id}", Leones("Tienda", true, leones.GetProperty("lat").GetDouble()));
        var withoutCoordinates = await admin.PutJsonAsync($"/lugares/{id}", Leones("Base", true, null));
        var settings = await admin.GetOkAsync("/configuracion");
        var oldSetting = await admin.PutJsonAsync("/configuracion", new { key = "Base.Ubicacion", value = "19.4,-99.1", effectiveFrom = (DateTimeOffset?)null, note = (string?)null });

        Assert.StartsWith("Ya hay una base activa:", (await second.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Contains("es la base", (await deactivated.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Contains("es la base", (await turnedIntoTienda.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, withoutCoordinates.StatusCode);
        Assert.DoesNotContain(settings.EnumerateArray(), s => s.GetProperty("key").GetString()!.StartsWith("Base.", StringComparison.Ordinal));
        Assert.Equal(HttpStatusCode.BadRequest, oldSetting.StatusCode);
        var still = Assert.Single((await admin.GetOkAsync("/lugares")).EnumerateArray(), l => l.GetProperty("type").GetString() == "Base");
        Assert.Equal(id, still.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task A_repeated_ruta_code_is_rejected_in_Spanish()
    {
        var admin = await api.AdminAsync();
        await api.ScenarioAsync();

        var response = await admin.PostJsonAsync("/rutas", new { code = "T", name = "Otra", color = "#000000", active = true });

        var problem = await response.ReadProblemAsync(HttpStatusCode.Conflict);
        Assert.Contains("T", problem.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }
}
