using System.Globalization;
using System.Text;
using CleanCom.Domain.Common;
using CleanCom.Domain.Promociones;

namespace CleanCom.Domain.Precios;

/// <summary>A garment of the quote: its price from the list and how many (pieces or kilos).</summary>
public record CotizacionItem(int PrecioId, string Name, int LineaServicioId, decimal Amount, PrecioUnit Unit, decimal Quantity);

/// <summary>A promotion of Promociones offered as a button in the quote: only percentage or amount.</summary>
/// <param name="LineaServicioId">The discount applies only to this línea; null = the whole quote.</param>
public record CotizacionPromocion(int Id, string Name, DiscountType Type, decimal Value, int? LineaServicioId, string? LineaName, decimal? MinimumAmount);

/// <summary>A discount written by hand: a percentage or an amount in pesos.</summary>
public record CotizacionManualDiscount(decimal? Percent, decimal? Amount);

public record CotizacionLine(int PrecioId, string Name, int LineaServicioId, decimal Quantity, PrecioUnit Unit, decimal Amount, decimal Total);

/// <param name="Discount">0 when there is none or it does not apply.</param>
/// <param name="DiscountLabel">"Cuponera 20%" or "Descuento 10%"; null without discount.</param>
/// <param name="DiscountNotApplied">Why the chosen promotion does not apply, in Spanish.</param>
/// <param name="Garments">Pieces quoted (kilos do not count), for the prendas aproximadas when scheduling.</param>
public record Cotizacion(
    IReadOnlyList<CotizacionLine> Lines,
    decimal Subtotal,
    decimal Discount,
    string? DiscountLabel,
    string? DiscountNotApplied,
    decimal Total,
    int Garments);

/// <summary>
/// The quote of Responder rápido and the invitado app (docs/03-reglas-de-negocio.md, Precios y cotización): each
/// garment by its price, a promotion or a discount by hand, and the text to paste in WhatsApp.
/// </summary>
public static class CotizacionRules
{
    private static readonly CultureInfo Spanish = new("es-MX");

    /// <summary>Promotions that can be a button in the quote: a percentage or an amount off.</summary>
    public static bool IsQuotable(DiscountType type) => type is DiscountType.Porcentaje or DiscountType.Monto;

    public static Cotizacion Calculate(IReadOnlyList<CotizacionItem> items, CotizacionPromocion? promocion, CotizacionManualDiscount? manual)
    {
        if (items.Count == 0)
        {
            throw new DomainException("Agrega al menos una prenda a la cotización.");
        }
        if (promocion is not null && manual is not null)
        {
            throw new DomainException("Elige una promoción o escribe un descuento, no los dos.");
        }

        var lines = items.Select(Line).ToList();
        var subtotal = lines.Sum(l => l.Total);
        decimal discount = 0;
        string? label = null, notApplied = null;

        if (promocion is not null)
        {
            if (!IsQuotable(promocion.Type))
            {
                throw new DomainException($"La promoción {promocion.Name} no es un descuento en porcentaje o en pesos.");
            }
            var applies = promocion.LineaServicioId is { } lineaId ? lines.Where(l => l.LineaServicioId == lineaId).Sum(l => l.Total) : subtotal;
            if (applies == 0)
            {
                notApplied = $"{promocion.Name} es para {promocion.LineaName ?? "otra línea"} y la cotización no la incluye.";
            }
            else if (promocion.MinimumAmount is { } minimum && subtotal < minimum)
            {
                notApplied = $"{promocion.Name} aplica desde {Money(minimum)}; la cotización suma {Money(subtotal)}.";
            }
            else
            {
                discount = promocion.Type == DiscountType.Porcentaje ? Round(applies * promocion.Value / 100) : Math.Min(promocion.Value, applies);
                label = $"{promocion.Name} ({(promocion.Type == DiscountType.Porcentaje ? $"{promocion.Value:0.##}%" : Money(promocion.Value))})";
            }
        }
        else if (manual is not null)
        {
            if ((manual.Percent is not null) == (manual.Amount is not null))
            {
                throw new DomainException("Escribe el descuento en porcentaje o en pesos.");
            }
            if (manual.Percent is { } p)
            {
                if (p <= 0 || p > 100)
                {
                    throw new DomainException("El descuento debe ser de más de 0% y hasta 100%.");
                }
                discount = Round(subtotal * p / 100);
                label = $"Descuento {p:0.##}%";
            }
            else
            {
                var amount = manual.Amount!.Value;
                if (amount <= 0)
                {
                    throw new DomainException("El descuento debe ser mayor a $0.");
                }
                discount = Math.Min(amount, subtotal);
                label = $"Descuento {Money(amount)}";
            }
        }

        var garments = (int)lines.Where(l => l.Unit == PrecioUnit.Pieza).Sum(l => l.Quantity);
        return new Cotizacion(lines, subtotal, discount, label, notApplied, subtotal - discount, garments);
    }

    /// <summary>
    /// The quote as it is pasted in WhatsApp, with the note of Precios at the end. Example:
    /// "2 × Camisa / blusa: $178", "3 kg de Lavandería por kilo: $207", "Total: $385".
    /// </summary>
    public static string Text(Cotizacion cotizacion, string? note)
    {
        var text = new StringBuilder("*Cotización CleanCom*\n");
        foreach (var line in cotizacion.Lines)
        {
            text.Append($"{Describe(line.Name, line.Quantity, line.Unit)}: {Money(line.Total)}\n");
        }
        if (cotizacion.Discount > 0)
        {
            text.Append($"Subtotal: {Money(cotizacion.Subtotal)}\n");
            text.Append($"{cotizacion.DiscountLabel}: -{Money(cotizacion.Discount)}\n");
        }
        text.Append($"*Total: {Money(cotizacion.Total)}*");
        if (!string.IsNullOrWhiteSpace(note))
        {
            text.Append("\n\n").Append(note.Trim());
        }
        return text.ToString();
    }

    /// <summary>"2 × Camisa / blusa" or "3.5 kg de Lavandería por kilo".</summary>
    public static string Describe(string name, decimal quantity, PrecioUnit unit) =>
        unit == PrecioUnit.Kg ? $"{Quantity(quantity)} kg de {name}" : $"{Quantity(quantity)} × {name}";

    /// <summary>"$1,199" or "$1,199.50".</summary>
    public static string Money(decimal amount) =>
        "$" + amount.ToString(amount == Math.Truncate(amount) ? "N0" : "N2", Spanish);

    private static CotizacionLine Line(CotizacionItem item)
    {
        if (item.Quantity <= 0)
        {
            throw new DomainException($"La cantidad de {item.Name} debe ser mayor a 0.");
        }
        if (item.Unit == PrecioUnit.Pieza && item.Quantity != Math.Truncate(item.Quantity))
        {
            throw new DomainException($"{item.Name} se cobra por pieza: la cantidad va sin decimales.");
        }
        if (item.Quantity > 999)
        {
            throw new DomainException($"La cantidad de {item.Name} es demasiado grande.");
        }
        return new CotizacionLine(item.PrecioId, item.Name, item.LineaServicioId, item.Quantity, item.Unit, item.Amount, Round(item.Amount * item.Quantity));
    }

    private static string Quantity(decimal quantity) => quantity.ToString("0.##", Spanish);

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
