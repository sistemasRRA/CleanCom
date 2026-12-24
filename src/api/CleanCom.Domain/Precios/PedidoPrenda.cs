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
    /// <summary>
    /// What the chofer checked at the recolección (<see cref="PrendaChecklist"/>): pieces counted, or for kilos the
    /// quantity scheduled when received and 0 when not. Null until the recolección is closed.
    /// </summary>
    public decimal? ReceivedQuantity { get; set; }
    public bool Active { get; set; } = true;
}

/// <summary>What the chofer says they received of one prenda of the pedido.</summary>
public readonly record struct ReceivedPrenda(int PedidoPrendaId, decimal Quantity);

/// <summary>
/// The chofer's checklist at the recolección (docs/03-reglas-de-negocio.md, Cerrar visita › Prendas recibidas): what
/// they received against what the invitado chose when scheduling. A difference stays in the pedido and goes to the
/// office bell.
/// </summary>
public static class PrendaChecklist
{
    public const decimal MaxQuantity = 500;

    /// <summary>
    /// Checks the chofer's list against the prendas of the pedido: every prenda once, pieces in whole numbers from 0
    /// to 500, and the prendas recogidas not fewer than the pieces checked. Returns the quantity of each prenda by id;
    /// empty when the pedido has no prendas.
    /// </summary>
    public static IReadOnlyDictionary<int, decimal> Check(IReadOnlyList<PedidoPrenda> prendas, IReadOnlyList<ReceivedPrenda>? received, int? garments)
    {
        if (prendas.Count == 0)
        {
            return new Dictionary<int, decimal>();
        }
        received ??= [];
        if (received.Any(r => prendas.All(p => p.Id != r.PedidoPrendaId)))
        {
            throw new DomainException("Una de las prendas no es de este pedido.");
        }
        if (received.Count != prendas.Count || received.Select(r => r.PedidoPrendaId).Distinct().Count() != prendas.Count)
        {
            throw new DomainException("Revisa las prendas que eligió el invitado: marca cuántas recibiste de cada una.");
        }
        var byId = received.ToDictionary(r => r.PedidoPrendaId, r => r.Quantity);
        foreach (var prenda in prendas)
        {
            var quantity = byId[prenda.Id];
            if (quantity < 0 || quantity > MaxQuantity)
            {
                throw new DomainException($"Lo recibido de {prenda.Name} debe estar entre 0 y {MaxQuantity:0}.");
            }
            if (prenda.Unit == PrecioUnit.Pieza && quantity != decimal.Truncate(quantity))
            {
                throw new DomainException($"Lo recibido de {prenda.Name} se cuenta en piezas completas.");
            }
        }
        var pieces = PiecesReceived(prendas, byId);
        if (garments is { } total && total < pieces)
        {
            throw new DomainException($"Las prendas recogidas ({total}) no pueden ser menos que las que marcaste en la lista ({pieces:0}).");
        }
        return byId;
    }

    /// <summary>
    /// The differences with what the invitado chose, for the pedido and the office: "Camisa / blusa: recibió 1 de 2",
    /// "Lavandería por kilo: no se recibió" and "3 prendas fuera de la lista" (prendas recogidas beyond the pieces
    /// checked; not counted when kilos were received, because their pieces are not counted one by one). Empty when it
    /// all matches.
    /// </summary>
    public static IReadOnlyList<string> Differences(IReadOnlyList<PedidoPrenda> prendas, IReadOnlyDictionary<int, decimal> received, int? garments)
    {
        if (prendas.Count == 0)
        {
            return [];
        }
        var differences = prendas
            .Select(p => LineDifference(p.Unit, p.Quantity, received[p.Id]) is { } difference ? $"{p.Name}: {difference}" : null)
            .OfType<string>().ToList();
        var kilosReceived = prendas.Any(p => p.Unit == PrecioUnit.Kg && received[p.Id] > 0);
        if (!kilosReceived && garments is { } total && total - PiecesReceived(prendas, received) is var extra and > 0)
        {
            differences.Add($"{extra:0} prenda{(extra == 1 ? "" : "s")} fuera de la lista");
        }
        return differences;
    }

    /// <summary>
    /// The difference of one prenda: pieces "recibió 1 de 2"; kilos "no se recibió" (they are not weighed at the door).
    /// Null when it matches or was not checked yet.
    /// </summary>
    public static string? LineDifference(PrecioUnit unit, decimal chosen, decimal? received) => received switch
    {
        null => null,
        0 when unit == PrecioUnit.Kg && chosen > 0 => "no se recibió",
        _ when unit == PrecioUnit.Kg => null,
        { } pieces when pieces != chosen => $"recibió {pieces:0} de {chosen:0}",
        _ => null,
    };

    /// <summary>The notice to the office (at most 500 characters).</summary>
    public static string Notice(string invitado, string rutaCode, IReadOnlyList<string> differences)
    {
        var text = $"Prendas distintas en la recolección de {invitado} (ruta {rutaCode}): {string.Join("; ", differences)}.";
        return text.Length > 500 ? text[..499] + "…" : text;
    }

    private static decimal PiecesReceived(IReadOnlyList<PedidoPrenda> prendas, IReadOnlyDictionary<int, decimal> received) =>
        prendas.Where(p => p.Unit == PrecioUnit.Pieza).Sum(p => received[p.Id]);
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
