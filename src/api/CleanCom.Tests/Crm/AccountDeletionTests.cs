using CleanCom.Domain.Common;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.People;
using NetTopologySuite.Geometries;

namespace CleanCom.Tests.Crm;

/// <summary>
/// Eliminar la cuenta (docs/03-reglas-de-negocio.md): personal data is anonymized, what does not identify the person
/// stays, and a pedido in progress blocks it.
/// </summary>
public class AccountDeletionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_invitado_loses_name_phones_email_and_notes_but_keeps_how_they_found_us()
    {
        var invitado = new Invitado
        {
            Name = "Ana López",
            WhatsAppPhone = "5512345678",
            OtherPhone = "5587654321",
            Email = "ana@correo.mx",
            Notes = "Toca el timbre dos veces",
            HowFoundUs = "Recomendación",
            Campaign = "Buen Fin",
            ReceivesPromotions = true,
        };

        AccountDeletion.Anonymize(invitado, Now);

        Assert.Equal("Cuenta eliminada", invitado.Name);
        Assert.Equal("", invitado.WhatsAppPhone);
        Assert.Null(invitado.OtherPhone);
        Assert.Null(invitado.Email);
        Assert.Null(invitado.Notes);
        Assert.False(invitado.ReceivesPromotions);
        Assert.True(invitado.DoNotContact);
        Assert.False(invitado.Active);
        Assert.Equal(Now, invitado.AccountDeletedAt);
        Assert.Equal("Recomendación", invitado.HowFoundUs);
        Assert.Equal("Buen Fin", invitado.Campaign);
    }

    [Fact]
    public void The_address_loses_street_numbers_and_map_point_but_keeps_postal_code_colonia_and_zona()
    {
        var address = new Address
        {
            Label = "Casa",
            Street = "Calz. de Tlalpan",
            ExteriorNumber = "1200",
            InteriorNumber = "4B",
            PostalCode = "03300",
            Neighborhood = "Portales",
            Borough = "Benito Juárez",
            References = "Portón negro",
            Location = new Point(-99.14, 19.37) { SRID = 4326 },
            ZonaId = 7,
        };

        AccountDeletion.Anonymize(address);

        Assert.Equal("", address.Street);
        Assert.Null(address.Label);
        Assert.Null(address.ExteriorNumber);
        Assert.Null(address.InteriorNumber);
        Assert.Null(address.References);
        Assert.Null(address.Location);
        Assert.False(address.Active);
        Assert.Equal(("03300", "Portales", "Benito Juárez", 7), (address.PostalCode, address.Neighborhood, address.Borough, address.ZonaId));
    }

    [Theory]
    [InlineData(PedidoEtapa.Agendado, true)]
    [InlineData(PedidoEtapa.EnPlanta, true)]
    [InlineData(PedidoEtapa.EnCamino, true)]
    [InlineData(PedidoEtapa.Entregado, false)]
    [InlineData(PedidoEtapa.Cancelado, false)]
    public void A_pedido_in_progress_blocks_the_deletion(PedidoEtapa etapa, bool blocks) =>
        Assert.Equal(blocks, AccountDeletion.BlocksDeletion(etapa));

    [Fact]
    public void The_message_says_how_many_pedidos_are_in_progress()
    {
        Assert.StartsWith("Tienes un pedido en curso.", Assert.Throws<DomainException>(() => AccountDeletion.EnsureCanDelete(1)).Message);
        Assert.StartsWith("Tienes 2 pedidos en curso.", Assert.Throws<DomainException>(() => AccountDeletion.EnsureCanDelete(2)).Message);
        AccountDeletion.EnsureCanDelete(0);
    }
}
