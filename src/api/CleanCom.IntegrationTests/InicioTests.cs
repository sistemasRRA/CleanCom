using System.Text.Json;
using CleanCom.IntegrationTests.Infrastructure;

namespace CleanCom.IntegrationTests;

/// <summary>The office home (docs/pantallas/oficina/inicio.md): each block only for the roles that see its screen.</summary>
[Collection("api")]
public class InicioTests(ApiFactory api)
{
    [Fact]
    public async Task The_home_shows_each_block_only_to_the_roles_that_see_its_screen()
    {
        var admin = await api.AdminAsync();
        var all = await admin.GetOkAsync("/inicio");
        Assert.Equal(JsonValueKind.Object, all.GetProperty("operacion").ValueKind);
        Assert.Equal(3, all.GetProperty("cupo").GetArrayLength());
        Assert.Equal(all.GetProperty("today").GetString(), all.GetProperty("cupo")[0].GetProperty("date").GetString());
        foreach (var counter in new[] { "avisosSinAtender", "llamarHoy", "unidadesConPendientes", "pedidosEnPlanta" })
        {
            Assert.Equal(JsonValueKind.Number, all.GetProperty(counter).ValueKind);
        }

        // The same numbers as the screens they come from.
        var panel = await admin.GetOkAsync("/panel");
        Assert.Equal(panel.GetProperty("indicators").GetProperty("inPlanta").GetInt32(), all.GetProperty("pedidosEnPlanta").GetInt32());
        Assert.Equal(panel.GetProperty("fleetWithPending").GetInt32(), all.GetProperty("unidadesConPendientes").GetInt32());
        var bell = await admin.GetOkAsync("/avisos-oficina");
        Assert.Equal(bell.GetProperty("pending").GetInt32(), all.GetProperty("avisosSinAtender").GetInt32());
        // The home counts "Llamar hoy" without evaluating every invitado: it must match the CRM's list.
        var crm = await admin.GetOkAsync("/invitados/llamar-hoy?porPagina=1");
        Assert.Equal(crm.GetProperty("callTodayCount").GetInt32(), all.GetProperty("llamarHoy").GetInt32());

        // Planta: Tickets en planta and Pedidos (view) only.
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Paula Planta Inicio",
            userName = "planta.inicio",
            email = (string?)null,
            phone = "5522224444",
            role = "Planta",
            initialPassword = "Planta.Inicial2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var planta = api.WithToken(await api.SignInOfficeAsync("planta.inicio", "Planta.Inicial2026", "Planta.Inicio2026"));
        var mine = await planta.GetOkAsync("/inicio");
        foreach (var hidden in new[] { "operacion", "cupo", "llamarHoy", "unidadesConPendientes" })
        {
            Assert.Equal(JsonValueKind.Null, mine.GetProperty(hidden).ValueKind);
        }
        Assert.Equal(all.GetProperty("pedidosEnPlanta").GetInt32(), mine.GetProperty("pedidosEnPlanta").GetInt32());
        // Pedidos lets them see the notices of the invitado app, not the fallas.
        Assert.Equal(JsonValueKind.Number, mine.GetProperty("avisosSinAtender").ValueKind);
    }
}
