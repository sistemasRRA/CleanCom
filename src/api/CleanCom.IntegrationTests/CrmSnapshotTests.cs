using CleanCom.Domain.Pedidos;
using CleanCom.Domain.People;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// The saved CRM status (crm_snapshots): the list reads it in SQL, and a change to the invitado's pedidos, their
/// manual status or a new day evaluates it again before reading.
/// </summary>
[Collection("api")]
public class CrmSnapshotTests(ApiFactory api)
{
    private const string Name = "Estatus guardado CRM";

    [Fact]
    public async Task The_saved_status_follows_the_pedidos_the_manual_status_and_the_day()
    {
        var admin = await api.AdminAsync();
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IBusinessClock>();
        var served = clock.Today.AddDays(-10);

        var invitado = new Invitado { Name = Name, WhatsAppPhone = "5531000101" };
        var address = new Address { Invitado = invitado, Street = "Calle de prueba 2", PostalCode = "03340" };
        var pedido = new Pedido
        {
            Invitado = invitado, Address = address, Etapa = PedidoEtapa.Entregado,
            RegisteredAt = BusinessTime.ToUtc(served, new TimeOnly(9, 0)), RecoleccionDate = served,
        };
        db.Pedidos.Add(pedido);
        await db.SaveChangesAsync();

        // First service 10 days ago: nuevo, saved for today.
        var row = await RowAsync(admin);
        Assert.Equal("Nuevo", row.GetProperty("status").GetString());
        Assert.Equal(1, row.GetProperty("serviceCount").GetInt32());
        var snapshot = await db.CrmSnapshots.AsNoTracking().SingleAsync(s => s.InvitadoId == invitado.Id);
        Assert.Equal(clock.Today, snapshot.EvaluatedOn);

        // The pedido is cancelled: without services again, as soon as it is read.
        pedido.Etapa = PedidoEtapa.Cancelado;
        await db.SaveChangesAsync();
        row = await RowAsync(admin);
        Assert.Equal("Prospecto", row.GetProperty("status").GetString());
        Assert.Equal(0, row.GetProperty("serviceCount").GetInt32());

        // The office's status wins over the saved one, in the list and in the ficha.
        await admin.PutOkAsync($"/invitados/{invitado.Id}/seguimiento",
            new { manualStatus = "Inactivo", fixedFrequencyDays = (int?)null, nextContactOn = (string?)null, doNotContact = false });
        row = await RowAsync(admin);
        Assert.Equal("Inactivo", row.GetProperty("status").GetString());
        Assert.True(row.GetProperty("statusIsManual").GetBoolean());
        var ficha = await admin.GetOkAsync($"/invitados/{invitado.Id}/ficha");
        Assert.Equal("Inactivo", ficha.GetProperty("crm").GetProperty("status").GetString());

        // Saved on another day: evaluated again before reading.
        await db.CrmSnapshots.Where(s => s.InvitadoId == invitado.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.EvaluatedOn, clock.Today.AddDays(-1)).SetProperty(x => x.EvaluatedAt, clock.UtcNow.AddDays(-1)));
        await RowAsync(admin);
        snapshot = await db.CrmSnapshots.AsNoTracking().SingleAsync(s => s.InvitadoId == invitado.Id);
        Assert.Equal(clock.Today, snapshot.EvaluatedOn);
    }

    private static async Task<System.Text.Json.JsonElement> RowAsync(HttpClient admin)
    {
        var list = await admin.GetOkAsync($"/invitados?q={Uri.EscapeDataString(Name)}");
        return Assert.Single(list.GetProperty("rows").EnumerateArray());
    }
}
