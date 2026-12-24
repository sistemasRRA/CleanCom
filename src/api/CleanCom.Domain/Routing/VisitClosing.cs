using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;
using CleanCom.Domain.Pedidos;

namespace CleanCom.Domain.Routing;

/// <summary>What the chofer captures when closing a visit (all optional except where a rule says so).</summary>
/// <summary>Whether the chofer registers a payment when closing a visit.</summary>
public enum PaymentAsk
{
    /// <summary>Traslados, traspasos, insumos and recolecciones without pedido: no payment at all.</summary>
    None,
    /// <summary>
    /// It may be noted: the recolección of a pedido (cobro anticipado), the entrega of a pedido already paid in full, and
    /// the entrega of a parada fija of a client or convenio.
    /// </summary>
    Optional,
    /// <summary>The entrega of a pedido.</summary>
    Required,
}

public readonly record struct VisitCloseData(int? Garments, IReadOnlyList<CleanCom.Domain.Precios.PaymentLine> Payments, int Photos);

/// <summary>
/// Closing a visit (docs/pantallas/apps/chofer.md, Flujo del turno, step 5): recolección with prendas and photo,
/// entrega with photo, optional signature and the payment (ChargeRules), traslado to confirm, or not done with motivo and photo.
/// Visita.FotoObligatoria applies to every visit.
/// </summary>
public static class VisitClosing
{
    /// <summary>Throws when the visit cannot be closed now: already closed, or out of order.</summary>
    public static void EnsureCanClose(FlowParada target, IReadOnlyList<FlowParada> ordered, bool orderRequired)
    {
        switch (target.State)
        {
            case ParadaState.Realizada or ParadaState.NoRealizada:
                throw new DomainException("Esta visita ya se cerró.");
            case ParadaState.Pendiente:
                // Closing without "en camino" or "llegué" is allowed, with the same order rules.
                ChoferFlow.EnsureCanStart(target, ordered, orderRequired);
                return;
        }
    }

    /// <summary>Checks a visit done.</summary>
    public static void EnsureComplete(ParadaKind kind, bool hasPedido, VisitCloseData data, bool photoRequired, ParadaCategory? category = null,
        bool paidInFull = false)
    {
        if (photoRequired && data.Photos == 0)
        {
            throw new DomainException("Toma la foto de evidencia antes de cerrar la visita.");
        }
        if (kind == ParadaKind.Recoleccion && hasPedido && data.Garments is not > 0)
        {
            throw new DomainException("Escribe cuántas prendas recogiste.");
        }
        if (data.Garments is < 0 or > 500)
        {
            throw new DomainException("Las prendas deben estar entre 0 y 500.");
        }
        var ask = Payment(kind, category, hasPedido, paidInFull);
        if (ask == PaymentAsk.None && data.Payments.Count > 0)
        {
            throw new DomainException("Esta visita no lleva cobro.");
        }
        CleanCom.Domain.Precios.ChargeRules.EnsurePayments(data.Payments, ask == PaymentAsk.Required);
    }

    /// <summary>The visit delivers something (a pedido, or what a parada fija says).</summary>
    public static bool IsEntrega(ParadaKind kind) => kind is ParadaKind.Entrega or ParadaKind.RecoleccionYEntrega;

    /// <summary>
    /// The payment at closing: required at the entrega of a pedido unless it was paid in full at its recolección;
    /// optional at the recolección of a pedido (cobro anticipado) and at the entrega of a parada fija of a client or
    /// convenio; none for traspasos, insumos and every other visit.
    /// </summary>
    /// <param name="paidInFull">Nothing is left to charge after what was paid at the recolección (<see cref="CleanCom.Domain.Precios.ChargeRules.PaidInFull"/>).</param>
    public static PaymentAsk Payment(ParadaKind kind, ParadaCategory? category, bool hasPedido, bool paidInFull = false)
    {
        if (category is ParadaCategory.Traspaso or ParadaCategory.Insumos)
        {
            return PaymentAsk.None;
        }
        if (kind == ParadaKind.Recoleccion)
        {
            return hasPedido ? PaymentAsk.Optional : PaymentAsk.None;
        }
        if (!IsEntrega(kind))
        {
            return PaymentAsk.None;
        }
        return hasPedido && !paidInFull ? PaymentAsk.Required : PaymentAsk.Optional;
    }

    /// <summary>Checks a visit not done: motivo of the catalog or written, and photo when required.</summary>
    public static void EnsureNotDone(int? reasonId, string? note, int photos, bool photoRequired)
    {
        if (reasonId is null && string.IsNullOrWhiteSpace(note))
        {
            throw new DomainException("Indica el motivo por el que no se realizó la visita.");
        }
        if (photoRequired && photos == 0)
        {
            throw new DomainException("Toma la foto de evidencia (por ejemplo, de la puerta) antes de cerrar.");
        }
    }

    /// <summary>
    /// The motivos catalog for a visit not done: recolecciones have their own list; entregas, traslados, convenios and
    /// insumos share the entregas one. Salida, regreso and comida are not closed as visits (null).
    /// </summary>
    public static ReasonType? NotDoneReasonType(ParadaKind kind) => kind switch
    {
        ParadaKind.Recoleccion => ReasonType.FailedRecoleccion,
        ParadaKind.Salida or ParadaKind.Regreso or ParadaKind.Comida => null,
        _ => ReasonType.FailedEntrega,
    };

    /// <summary>The etapa a pedido reaches when its visit is done: recolección → Recolectado, entrega → Entregado.</summary>
    public static PedidoEtapa? EtapaAfter(ParadaKind kind) => kind switch
    {
        ParadaKind.Recoleccion => PedidoEtapa.Recolectado,
        ParadaKind.Entrega => PedidoEtapa.Entregado,
        _ => null,
    };
}
