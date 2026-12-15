using CleanCom.Domain.Precios;
using CleanCom.Domain.Promociones;

namespace CleanCom.Application.Precios;

public record PrecioDto(int Id, string Name, decimal Amount, PrecioUnit Unit);

/// <summary>A group of the price list: a línea de servicio with its icon and its garments in order.</summary>
public record PrecioGroupDto(int LineaServicioId, string Name, string? Icon, IReadOnlyList<PrecioDto> Items);

/// <summary>A promotion of Promociones offered as a button in the quote.</summary>
/// <param name="Label">"20%" or "$50", and the línea and minimum when it has them.</param>
public record CotizacionPromocionDto(int Id, string Name, string Label, DiscountType Type, decimal Value, int? LineaServicioId, decimal? MinimumAmount);

/// <summary>Answer of <c>GET /precios</c>: the price list, the note of each quote and the promotions for the quote.</summary>
/// <param name="Promociones">Empty for the invitado app.</param>
/// <param name="ListName">Name of the original list that "Regresar a la lista original" restores.</param>
public record PreciosDto(IReadOnlyList<PrecioGroupDto> Groups, string Note, IReadOnlyList<CotizacionPromocionDto> Promociones, string ListName);

/// <param name="Id">Null for a new garment.</param>
public record SavePrecioRequest(int? Id, string Name, decimal Amount, PrecioUnit Unit);

/// <param name="LineaServicioId">Null for a new group (a new línea de servicio).</param>
public record SavePrecioGroupRequest(int? LineaServicioId, string Name, string? Icon, IReadOnlyList<SavePrecioRequest> Items);

/// <summary>
/// The whole list as Precios shows it: groups and garments in this order. A garment or group left out is given de baja
/// (a group is a línea de servicio, so it leaves Agendar too).
/// </summary>
public record SavePreciosRequest(IReadOnlyList<SavePrecioGroupRequest> Groups, string? Note);

/// <param name="Quantity">Pieces, or kilos for a price per kilo.</param>
public record CotizarItemRequest(int PrecioId, decimal Quantity);

/// <summary>A quote: garments and, from the office only, a promotion or a discount by hand (percentage or pesos).</summary>
public record CotizarRequest(IReadOnlyList<CotizarItemRequest> Items, int? PromocionId = null, decimal? DiscountPercent = null, decimal? DiscountAmount = null);

public record CotizacionLineDto(int PrecioId, string Name, int LineaServicioId, string LineaName, decimal Quantity, PrecioUnit Unit, decimal Amount, decimal Total);

/// <param name="Garments">Pieces quoted, for the prendas aproximadas when scheduling.</param>
/// <param name="LineaServicioIds">Líneas of the quote, to mark them when scheduling.</param>
/// <param name="Text">The quote as it is pasted in WhatsApp, with the note of Precios.</param>
public record CotizacionDto(
    IReadOnlyList<CotizacionLineDto> Lines,
    decimal Subtotal,
    decimal Discount,
    string? DiscountLabel,
    string? DiscountNotApplied,
    decimal Total,
    int Garments,
    IReadOnlyList<int> LineaServicioIds,
    string Text);
