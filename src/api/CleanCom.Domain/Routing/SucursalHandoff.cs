using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;
using CleanCom.Domain.Pedidos;
using NetTopologySuite.Geometries;

namespace CleanCom.Domain.Routing;

/// <summary>The two handoffs of a pedido at a sucursal (docs/03-reglas-de-negocio.md#entregas-en-sucursal).</summary>
public enum HandoffKind
{
    /// <summary>The chofer leaves at a sucursal what they collected from the invitado.</summary>
    EntregaEnSucursal,
    /// <summary>The chofer takes from a sucursal what they will deliver to the invitado.</summary>
    RecibeDeSucursal,
}

/// <summary>
/// A pedido the chofer left at or took from a sucursal (the base, a bodega or a tienda), with photos of how it was
/// handed over. One per ruta del día, pedido and kind. Never deleted.
/// </summary>
public class SucursalHandoff : Entity, IActivatable
{
    public bool Active { get; set; } = true;
    public int RutaDiaId { get; set; }
    public RutaDia? RutaDia { get; set; }
    public int PedidoId { get; set; }
    public Pedido? Pedido { get; set; }
    public HandoffKind Kind { get; set; }
    public int LugarId { get; set; }
    public Lugar? Lugar { get; set; }
    /// <summary>When the chofer confirmed it on the phone (UTC); it may reach the API later (sin señal).</summary>
    public DateTimeOffset At { get; set; }
    public Point? Location { get; set; }
    /// <summary>Meters from the sucursal where it was confirmed; null when unknown.</summary>
    public int? DistanceMeters { get; set; }
    public string? Notes { get; set; }
    /// <summary>Id the app gives the action, so a resend after losing signal is not saved twice.</summary>
    public string? LocalId { get; set; }
}

/// <summary>
/// Photo of a handoff at a sucursal. It is sent before the handoff (like the photos of a visit), so it is keyed by the
/// ruta del día, the pedido and the kind. The file lives on the server's disk, never in SQL Server. Never deleted.
/// </summary>
public class SucursalHandoffPhoto : Entity, IActivatable
{
    public bool Active { get; set; } = true;
    public int RutaDiaId { get; set; }
    public int PedidoId { get; set; }
    public HandoffKind Kind { get; set; }
    public string FilePath { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long SizeBytes { get; set; }
    public DateTimeOffset TakenAt { get; set; }
    public Point? Location { get; set; }
    public string? LocalId { get; set; }
}

/// <summary>What happened to a pedido's clothes, in order, for who has them.</summary>
public enum CustodyStep
{
    /// <summary>The chofer closed the recolección: they have the clothes.</summary>
    Recolecto,
    EntregoEnSucursal,
    RecibioDeSucursal,
    /// <summary>The chofer closed the entrega: the invitado has the clothes.</summary>
    EntregoAlInvitado,
}

public record CustodyEvent(DateTimeOffset At, CustodyStep Step);

public static class HandoffRules
{
    /// <summary>
    /// Whether the chofer of the ruta has the clothes: the last thing that happened was that they collected them or
    /// took them from a sucursal. A failed entrega changes nothing: the chofer still has them and leaves them at a
    /// sucursal. Steps at the same time keep their given order.
    /// </summary>
    public static bool Carries(IEnumerable<CustodyEvent> events)
    {
        var last = events.Select((e, i) => (e, i)).OrderBy(x => x.e.At).ThenBy(x => x.i).Select(x => (CustodyStep?)x.e.Step).LastOrDefault();
        return last is CustodyStep.Recolecto or CustodyStep.RecibioDeSucursal;
    }

    /// <summary>
    /// A handoff needs the chofer to have the clothes (to leave them) or not to have them (to take them), and a photo
    /// when Sucursal.FotoObligatoria is on.
    /// </summary>
    public static void EnsureCanHandOff(HandoffKind kind, bool carries, int photos, bool photoRequired)
    {
        if (kind == HandoffKind.EntregaEnSucursal && !carries)
        {
            throw new DomainException("Este pedido no lo traes tú: no lo recolectaste ni lo recibiste de una sucursal.");
        }
        if (kind == HandoffKind.RecibeDeSucursal && carries)
        {
            throw new DomainException("Ya traes este pedido.");
        }
        if (photoRequired && photos == 0)
        {
            throw new DomainException(kind == HandoffKind.EntregaEnSucursal
                ? "Toma la foto de cómo entregas el pedido en la sucursal."
                : "Toma la foto de cómo recibes el pedido de la sucursal.");
        }
    }

    /// <summary>The chofer delivers to the invitado only a pedido they registered taking from a sucursal.</summary>
    public static void EnsureCanDeliver(int pedidoId, bool carries)
    {
        if (!carries)
        {
            throw new DomainException($"Primero registra en Sucursal que recibiste el pedido {pedidoId}; sin eso no se puede cerrar la entrega.");
        }
    }

    /// <summary>The shift closes only when what the chofer collected that day was left at a sucursal.</summary>
    public static void EnsureCanEndShift(IReadOnlyList<string> collectedNotLeft)
    {
        if (collectedNotLeft.Count > 0)
        {
            throw new DomainException($"Antes de cerrar tu turno, registra en Sucursal que dejaste lo que recolectaste: {string.Join(", ", collectedNotLeft)}.");
        }
    }

    /// <summary>"Entregó en sucursal Leones" / "Recibió de sucursal Florida", for the pedido's history.</summary>
    public static string Describe(HandoffKind kind, string lugar) =>
        kind == HandoffKind.EntregaEnSucursal ? $"Entregó en sucursal {lugar}" : $"Recibió de sucursal {lugar}";
}
