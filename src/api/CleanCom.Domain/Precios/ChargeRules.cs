using CleanCom.Domain.Common;

namespace CleanCom.Domain.Precios;

/// <summary>One forma de pago and how much the chofer received with it.</summary>
public readonly record struct PaymentLine(int FormaPagoId, decimal Amount);

/// <summary>
/// What the chofer charges at the entrega (docs/03-reglas-de-negocio.md, Cobro): the total of the price list and the
/// payment received, in one or more formas de pago.
/// </summary>
public static class ChargeRules
{
    public const int MaxPaymentLines = 5;

    /// <summary>
    /// The total to charge: each prenda of the pedido at the price of the day it was scheduled, by what the chofer
    /// received at the recolección (or what was chosen while the recolección is open). Null without prendas.
    /// </summary>
    public static decimal? Total(IEnumerable<PedidoPrenda> prendas)
    {
        var active = prendas.Where(p => p.Active).ToList();
        return active.Count == 0 ? null : active.Sum(p => LineTotal(p.Quantity, p.ReceivedQuantity, p.Amount));
    }

    /// <summary>One prenda: what was received (or chosen while not received) at its price, rounded to cents.</summary>
    public static decimal LineTotal(decimal quantity, decimal? received, decimal price) =>
        Math.Round((received ?? quantity) * price, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Checks the payment of a visit done. An entrega of a pedido needs at least one forma de pago; each forma once and
    /// with an amount greater than zero.
    /// </summary>
    public static void EnsurePayments(IReadOnlyList<PaymentLine> payments, bool required)
    {
        if (required && payments.Count == 0)
        {
            throw new DomainException("Registra el pago: la forma de pago y el monto recibido.");
        }
        if (payments.Count > MaxPaymentLines)
        {
            throw new DomainException($"El pago se divide en {MaxPaymentLines} formas de pago como máximo.");
        }
        if (payments.Any(p => p.Amount <= 0))
        {
            throw new DomainException("El monto de cada forma de pago debe ser mayor a cero.");
        }
        if (payments.Select(p => p.FormaPagoId).Distinct().Count() != payments.Count)
        {
            throw new DomainException("Cada forma de pago va una sola vez; suma sus montos.");
        }
    }

    /// <summary>
    /// Nothing is left to charge at the entrega: something was paid at the recolección and it covers the total, or there
    /// is no total to compare. Partly paid, the rest is charged at the entrega (contra entrega).
    /// </summary>
    public static bool PaidInFull(decimal? total, decimal paidBefore) => paidBefore > 0 && (Left(total, paidBefore) ?? 0) == 0;

    /// <summary>What is left to charge at the entrega: the total less what was paid before (never below zero).</summary>
    public static decimal? Left(decimal? total, decimal paidBefore) => total is { } t ? Math.Max(t - paidBefore, 0) : null;

    /// <summary>
    /// "Cobró $350 de $419.50 (faltan $69.50)." when the payment, with what was paid before (at the recolección),
    /// differs from the total; null when it matches or there is no total to compare.
    /// </summary>
    public static string? Difference(decimal? total, IReadOnlyList<PaymentLine> payments, decimal paidBefore = 0)
    {
        if (total is not { } expected)
        {
            return null;
        }
        var now = payments.Sum(p => p.Amount);
        var gap = now + paidBefore - expected;
        if (gap == 0)
        {
            return null;
        }
        var what = gap < 0 ? $"faltan {CotizacionRules.Money(-gap)}" : $"sobran {CotizacionRules.Money(gap)}";
        var before = paidBefore > 0 ? $" más {CotizacionRules.Money(paidBefore)} en la recolección" : "";
        return $"Cobró {CotizacionRules.Money(now)}{before} de {CotizacionRules.Money(expected)} ({what}).";
    }

    /// <summary>
    /// The payment of a visit in one line and its sum: "Efectivo", or "Efectivo $200 + Tarjeta de crédito $150" when it was
    /// split. Nulls without payment.
    /// </summary>
    public static (string? Formas, decimal? Amount) Describe(IReadOnlyList<(string Forma, decimal Amount)> payments) =>
        payments.Count switch
        {
            0 => (null, null),
            1 => (payments[0].Forma, payments[0].Amount),
            _ => (string.Join(" + ", payments.Select(p => $"{p.Forma} {CotizacionRules.Money(p.Amount)}")), payments.Sum(p => p.Amount)),
        };

    /// <summary>The notice to the office bell.</summary>
    public static string Notice(string invitado, string rutaCode, string difference) =>
        $"Cobro distinto en la entrega de {invitado} (ruta {rutaCode}): {difference}";
}
