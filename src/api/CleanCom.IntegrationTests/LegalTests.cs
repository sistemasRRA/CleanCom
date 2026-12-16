using System.Net;
using CleanCom.Domain.Pedidos;
using CleanCom.Infrastructure.Persistence;
using CleanCom.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.IntegrationTests;

/// <summary>
/// Documentos legales and Eliminar la cuenta (docs/03-reglas-de-negocio.md): what the stores ask for. The aviso and the
/// términos are public, the invitado accepts them (again when a change matters) and can delete their account.
/// </summary>
[Collection("api")]
public class LegalTests(ApiFactory api)
{
    [Fact]
    public async Task The_documents_are_public_and_the_invitado_accepts_them_again_only_when_a_change_matters()
    {
        var aviso = await api.Anonymous().GetOkAsync("/legal/aviso-de-privacidad");
        Assert.Equal("AvisoPrivacidad", aviso.GetProperty("type").GetString());
        Assert.StartsWith("# Aviso de privacidad", aviso.GetProperty("body").GetString());
        await api.Anonymous().GetOkAsync("/legal/terminos-y-condiciones");
        Assert.Equal(HttpStatusCode.NotFound, (await api.Anonymous().GetAsync("/legal/otro")).StatusCode);

        var invitado = await api.InvitadoAsync("5530000501");
        var pending = (await invitado.GetOkAsync("/yo/legal")).EnumerateArray().Select(d => d.GetProperty("id").GetInt32()).ToList();
        Assert.Equal(2, pending.Count);
        Assert.Equal(0, (await invitado.PostOkAsync("/yo/legal/aceptar", new { documentIds = pending })).GetArrayLength());

        // A fixed typo does not ask again; a change that matters does.
        var admin = await api.AdminAsync();
        var body = aviso.GetProperty("body").GetString()!;
        await admin.PostOkAsync("/legal", new { type = "AvisoPrivacidad", title = "Aviso de privacidad", body = body + "\n\nCorrección.", askAgain = false });
        Assert.Equal(0, (await invitado.GetOkAsync("/yo/legal")).GetArrayLength());
        var v = await admin.PostOkAsync("/legal", new { type = "AvisoPrivacidad", title = "Aviso de privacidad", body = body + "\n\nNueva finalidad.", askAgain = true });
        var again = Assert.Single((await invitado.GetOkAsync("/yo/legal")).EnumerateArray());
        Assert.Equal(v.GetProperty("id").GetInt32(), again.GetProperty("id").GetInt32());
        Assert.Equal(v.GetProperty("version").GetInt32(), (await api.Anonymous().GetOkAsync("/legal/aviso-de-privacidad")).GetProperty("version").GetInt32());

        // An old version is not accepted.
        var old = await invitado.PostJsonAsync("/yo/legal/aceptar", new { documentIds = new[] { aviso.GetProperty("id").GetInt32() } });
        await old.ReadProblemAsync(HttpStatusCode.BadRequest);
        await invitado.PostOkAsync("/yo/legal/aceptar", new { documentIds = new[] { v.GetProperty("id").GetInt32() } });
        Assert.Equal(0, (await invitado.GetOkAsync("/yo/legal")).GetArrayLength());

        // The invitado app cannot publish.
        var publish = await invitado.PostJsonAsync("/legal", new { type = "AvisoPrivacidad", title = "x", body = "x", askAgain = false });
        Assert.Equal(HttpStatusCode.Forbidden, publish.StatusCode);
    }

    [Fact]
    public async Task Deleting_the_account_anonymizes_the_personal_data_and_keeps_the_pedidos()
    {
        const string phone = "5530000502";
        await api.ScenarioAsync();
        var invitado = await api.InvitadoAsync(phone);
        var howFoundUs = (await invitado.GetOkAsync("/motivos?type=HowFoundUs"))[0].GetProperty("text").GetString();
        await invitado.PutOkAsync("/yo", new { name = "Diana Borrar", email = "diana@correo.mx", otherPhone = "5587650502", howFoundUs, receivesWhatsApp = true });
        var me = await invitado.PostOkAsync("/yo/direcciones", new
        {
            label = "Casa", street = "Calle Privada", exteriorNumber = "502", interiorNumber = "3", postalCode = "03340",
            neighborhood = "Portales", borough = "Benito Juárez", references = "Portón azul", lat = Scenario.Lat, lng = Scenario.Lng, zonaId = (int?)null,
        });
        var invitadoId = me.GetProperty("id").GetInt32();
        var lineaId = (await invitado.GetOkAsync("/precios")).GetProperty("groups")[0].GetProperty("lineaServicioId").GetInt32();
        var scheduled = await invitado.PostOkAsync("/agenda/agendar", new
        {
            invitadoId,
            addressId = me.GetProperty("addresses")[0].GetProperty("id").GetInt32(),
            turno = "CualquierHora",
            priority = false,
            lineaServicioIds = new[] { lineaId },
            driverNotes = "Preguntar por Diana en el 3",
        });
        var pedidoId = scheduled.GetProperty("pedidoId").GetInt32();

        // A pedido in progress blocks it.
        var blocked = await invitado.PostJsonAsync("/yo/eliminar-cuenta");
        Assert.Contains("pedido en curso", (await blocked.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
            var pedido = await db.Pedidos.SingleAsync(p => p.Id == pedidoId);
            pedido.Etapa = PedidoEtapa.Entregado;
            await db.SaveChangesAsync();
        }

        var deleted = await invitado.PostJsonAsync("/yo/eliminar-cuenta");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CleanComDbContext>();
            var row = await db.Invitados.AsNoTracking().Include(i => i.Addresses).SingleAsync(i => i.Id == invitadoId);
            Assert.Equal("Cuenta eliminada", row.Name);
            Assert.Equal(("", null, null, false), (row.WhatsAppPhone.Trim(), row.OtherPhone, row.Email, row.Active));
            Assert.NotNull(row.AccountDeletedAt);
            Assert.Equal(howFoundUs, row.HowFoundUs);
            var address = Assert.Single(row.Addresses);
            Assert.Equal(("", null, null, "03340", "Portales"), (address.Street, address.References, address.Location, address.PostalCode, address.Neighborhood));

            // The pedido stays, without the notes.
            var pedido = await db.Pedidos.AsNoTracking().SingleAsync(p => p.Id == pedidoId);
            Assert.True(pedido.Active);
            Assert.Null(pedido.DriverNotes);

            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == row.UserId);
            Assert.False(user.Active);
            Assert.Null(user.PhoneNumber);
            Assert.StartsWith("eliminado", user.UserName);

            // Nothing in the bitácora still says who it was.
            var logs = await db.ChangeLogs.AsNoTracking()
                .Where(l => (l.EntityType == "Invitado" && l.EntityId == invitadoId) || (l.OwnerType == "Invitado" && l.OwnerId == invitadoId)
                    || (l.EntityType == "User" && l.EntityId == row.UserId) || (l.EntityType == "Pedido" && l.EntityId == pedidoId))
                .Select(l => l.Changes).ToListAsync();
            Assert.NotEmpty(logs);
            Assert.All(logs, changes =>
            {
                Assert.DoesNotContain("Diana", changes);
                Assert.DoesNotContain(phone, changes);
                Assert.DoesNotContain("Calle Privada", changes);
            });
        }

        // The session ends, and the phone signs up again as someone new.
        var me2 = await invitado.GetAsync("/yo");
        Assert.NotEqual(HttpStatusCode.OK, me2.StatusCode);
        api.Clock.Advance(TimeSpan.FromMinutes(2));
        try
        {
            var client = api.Anonymous();
            client.DefaultRequestHeaders.Add(ApiFactory.ClientIpHeader, "10.50.2.2");
            await client.PostOkAsync("/auth/codigo", new { phone });
            var again = await client.PostOkAsync("/auth/verificar", new { phone, code = api.AccessCodes.CodeFor(phone) });
            Assert.True(again.GetProperty("newInvitado").GetBoolean());
        }
        finally
        {
            api.Clock.Reset();
        }
    }
}
