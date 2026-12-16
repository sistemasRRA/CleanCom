using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;

namespace CleanCom.Domain.Precios;

/// <summary>How a price is charged: per piece or per kilo.</summary>
public enum PrecioUnit
{
    Pieza,
    Kg,
}

/// <summary>
/// A garment or service of the price list with its price (docs/03-reglas-de-negocio.md, Precios y cotización). It
/// belongs to a línea de servicio, which is its group in the list. A removed one is a baja lógica.
/// </summary>
public class Precio : Entity, IActivatable
{
    public int LineaServicioId { get; set; }
    public LineaServicio? LineaServicio { get; set; }
    /// <summary>"Camisa / blusa", "Lavandería por kilo".</summary>
    public string Name { get; set; } = "";
    /// <summary>Pesos per piece or per kilo.</summary>
    public decimal Amount { get; set; }
    public PrecioUnit Unit { get; set; }
    /// <summary>Place inside its group (lower first).</summary>
    public int SortOrder { get; set; }
    public bool Active { get; set; } = true;
}
