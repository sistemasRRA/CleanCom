using CleanCom.Domain.Common;
using CleanCom.Domain.Pedidos;

namespace CleanCom.Domain.People;

/// <summary>
/// "Eliminar mi cuenta" in the invitado app (docs/03-reglas-de-negocio.md, Eliminar la cuenta). Nothing is deleted from
/// the database: the personal data is anonymized and the record goes de baja. What does not identify the person stays
/// for the fiscal records and the KPIs: pedidos, tickets, amounts, the zona, postal code and colonia of the addresses,
/// "¿cómo nos conociste?" and the campaign.
/// </summary>
public static class AccountDeletion
{
    public const string DeletedName = "Cuenta eliminada";

    /// <summary>Pedidos still being served block the deletion: the prendas have to come back first.</summary>
    public static bool BlocksDeletion(PedidoEtapa etapa) => etapa is not (PedidoEtapa.Entregado or PedidoEtapa.Cancelado);

    public static void EnsureCanDelete(int openPedidos)
    {
        if (openPedidos > 0)
        {
            throw new DomainException(openPedidos == 1
                ? "Tienes un pedido en curso. Cuando te lo entreguemos (o si lo cancelas) podrás eliminar tu cuenta."
                : $"Tienes {openPedidos} pedidos en curso. Cuando te los entreguemos (o si los cancelas) podrás eliminar tu cuenta.");
        }
    }

    /// <summary>Name, phones, email and office notes go away; the invitado is no longer contacted and goes de baja.</summary>
    public static void Anonymize(Invitado invitado, DateTimeOffset now)
    {
        invitado.Name = DeletedName;
        invitado.WhatsAppPhone = "";
        invitado.OtherPhone = null;
        invitado.Email = null;
        invitado.Notes = null;
        invitado.ReceivesWhatsApp = false;
        invitado.ReceivesPush = false;
        invitado.ReceivesPromotions = false;
        invitado.DoNotContact = true;
        invitado.NextContactOn = null;
        invitado.CallRequestedOn = null;
        invitado.Active = false;
        invitado.AccountDeletedAt = now;
    }

    /// <summary>Street, numbers, references, label and the point on the map go away; postal code, colonia, alcaldía and zona stay.</summary>
    public static void Anonymize(Address address)
    {
        address.Label = null;
        address.Street = "";
        address.ExteriorNumber = null;
        address.InteriorNumber = null;
        address.References = null;
        address.Location = null;
        address.Active = false;
    }
}
