using CleanCom.Domain.Precios;

namespace CleanCom.Application.Precios;

/// <summary>A prenda of the pedido as it was scheduled (price of that day).</summary>
/// <param name="Text">"2 × Camisa / blusa" or "3.5 kg de Lavandería por kilo".</param>
/// <param name="Received">What the chofer checked at the recolección; null until then.</param>
/// <param name="Difference">"recibió 1 de 2" or "no se recibió" when the chofer's check differs; null otherwise.</param>
public record PedidoPrendaDto(string Name, string LineaName, decimal Quantity, PrecioUnit Unit, decimal Amount, decimal Total, string Text,
    int Id = 0, decimal? Received = null, string? Difference = null);

/// <summary>The prendas chosen when scheduling and what they add up to: an estimate, the real ticket comes from planta.</summary>
/// <param name="ChargeTotal">
/// What the chofer charges at the entrega: the prendas received at the recolección (or chosen while it is open) at
/// the price of the day it was scheduled (ChargeRules).
/// </param>
public record PedidoPrendasDto(IReadOnlyList<PedidoPrendaDto> Items, decimal EstimatedTotal, decimal ChargeTotal);
