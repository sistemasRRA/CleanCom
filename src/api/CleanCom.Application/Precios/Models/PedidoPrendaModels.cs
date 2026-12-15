using CleanCom.Domain.Precios;

namespace CleanCom.Application.Precios;

/// <summary>A prenda of the pedido as it was scheduled (price of that day).</summary>
/// <param name="Text">"2 × Camisa / blusa" or "3.5 kg de Lavandería por kilo".</param>
public record PedidoPrendaDto(string Name, string LineaName, decimal Quantity, PrecioUnit Unit, decimal Amount, decimal Total, string Text);

/// <summary>The prendas chosen when scheduling and what they add up to: an estimate, the real ticket comes from planta.</summary>
public record PedidoPrendasDto(IReadOnlyList<PedidoPrendaDto> Items, decimal EstimatedTotal);
