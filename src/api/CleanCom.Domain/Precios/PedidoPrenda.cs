using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;
using CleanCom.Domain.Pedidos;

namespace CleanCom.Domain.Precios;

/// <summary>
/// A garment chosen from the price list when scheduling (Agendar or the invitado app): optional, an estimate of what
/// the chofer picks up. Name, unit and price are copied as they were that day, so a later change in Precios does not
/// move it. The real ticket comes from planta or the POS.
/// </summary>
public class PedidoPrenda : Entity, IActivatable
{
    public int PedidoId { get; set; }
    public Pedido? Pedido { get; set; }
    /// <summary>The price it came from; kept only as a reference.</summary>
    public int? PrecioId { get; set; }
    public int LineaServicioId { get; set; }
    public LineaServicio? LineaServicio { get; set; }
    public string Name { get; set; } = "";
    public PrecioUnit Unit { get; set; }
    /// <summary>Pieces or kilos.</summary>
    public decimal Quantity { get; set; }
    /// <summary>Price per piece or kilo when it was scheduled.</summary>
    public decimal Amount { get; set; }
    public bool Active { get; set; } = true;
}

/// <summary>
/// The prendas of a pedido (docs/03-reglas-de-negocio.md, Precios y cotización › Prendas del pedido).
/// </summary>
public static class PedidoPrendaRules
{
    /// <summary>The líneas chosen plus those of the prendas: a prenda brings its línea.</summary>
    public static IReadOnlyList<int> Lineas(IEnumerable<int>? chosen, Cotizacion? prendas) =>
        (chosen ?? []).Concat(prendas?.Lines.Select(l => l.LineaServicioId) ?? []).Distinct().ToList();

    /// <summary>The prendas aproximadas typed win; without them, the pieces of the prendas (kilos do not count).</summary>
    public static int? Garments(int? typed, Cotizacion? prendas) =>
        typed ?? (prendas is { Garments: > 0 } ? prendas.Garments : null);

    /// <summary>"2 × Camisa / blusa" or "3.5 kg de Lavandería por kilo", for the chofer.</summary>
    public static string Describe(string name, decimal quantity, PrecioUnit unit) => CotizacionRules.Describe(name, quantity, unit);
}
