using CleanCom.Domain.Common;
using CleanCom.Domain.Precios;

namespace CleanCom.Tests.Precios;

/// <summary>
/// docs/03-reglas-de-negocio.md, Cobro: the total of the price list and the payment at the entrega.
/// </summary>
public class ChargeRulesTests
{
    private static PedidoPrenda Prenda(decimal quantity, decimal price, decimal? received = null, PrecioUnit unit = PrecioUnit.Pieza, bool active = true) =>
        new() { Name = "Prenda", Quantity = quantity, Amount = price, ReceivedQuantity = received, Unit = unit, Active = active };

    [Fact]
    public void The_total_is_the_prendas_chosen_at_the_price_of_the_day_while_the_recoleccion_is_open()
    {
        // 2 camisas at $89 and 3.5 kg at $69 → $419.50.
        Assert.Equal(419.50m, ChargeRules.Total([Prenda(2, 89), Prenda(3.5m, 69, unit: PrecioUnit.Kg)]));
    }

    [Fact]
    public void After_the_recoleccion_the_total_is_what_the_chofer_received()
    {
        // Chose 3 camisas, received 2; the kilos were not received.
        var prendas = new[] { Prenda(3, 89, received: 2), Prenda(3.5m, 69, received: 0, unit: PrecioUnit.Kg), Prenda(1, 500, active: false) };

        Assert.Equal(178m, ChargeRules.Total(prendas));
    }

    [Fact]
    public void Without_prendas_there_is_no_total()
    {
        Assert.Null(ChargeRules.Total([]));
        Assert.Null(ChargeRules.Total([Prenda(1, 89, active: false)]));
    }

    [Fact]
    public void The_payment_can_be_split_in_several_formas_de_pago_each_once()
    {
        ChargeRules.EnsurePayments([new(1, 200), new(2, 150)], required: true);

        var repeated = Assert.Throws<DomainException>(() => ChargeRules.EnsurePayments([new(1, 200), new(1, 150)], required: true));
        Assert.Equal("Cada forma de pago va una sola vez; suma sus montos.", repeated.Message);
        Assert.Throws<DomainException>(() => ChargeRules.EnsurePayments([new(1, 0)], required: true));
        Assert.Throws<DomainException>(() => ChargeRules.EnsurePayments([new(1, 1), new(2, 1), new(3, 1), new(4, 1), new(5, 1), new(6, 1)], required: false));
    }

    [Fact]
    public void The_payment_is_required_only_when_asked()
    {
        Assert.Throws<DomainException>(() => ChargeRules.EnsurePayments([], required: true));
        ChargeRules.EnsurePayments([], required: false);
    }

    [Fact]
    public void A_payment_different_from_the_total_is_described()
    {
        Assert.Equal("Cobró $350 de $419.50 (faltan $69.50).", ChargeRules.Difference(419.50m, [new(1, 200), new(2, 150)]));
        Assert.Equal("Cobró $450 de $419.50 (sobran $30.50).", ChargeRules.Difference(419.50m, [new(1, 450)]));
        Assert.Null(ChargeRules.Difference(419.50m, [new(1, 219.50m), new(2, 200)]));
        Assert.Null(ChargeRules.Difference(null, [new(1, 350)]));
    }

    [Fact]
    public void What_was_paid_at_the_recoleccion_is_taken_off_the_total()
    {
        // Total $178, paid $100 ahead: $78 left; paid $200 ahead: nothing left.
        Assert.Equal(78m, ChargeRules.Left(178m, 100m));
        Assert.Equal(0m, ChargeRules.Left(178m, 200m));
        Assert.Null(ChargeRules.Left(null, 100m));
        Assert.Null(ChargeRules.Difference(178m, [new(1, 78)], paidBefore: 100m));
        Assert.Equal("Cobró $180 más $100 en la recolección de $178 (sobran $102).", ChargeRules.Difference(178m, [new(1, 100), new(2, 80)], paidBefore: 100m));
    }

    [Fact]
    public void Partly_paid_at_the_recoleccion_the_rest_is_charged_at_the_entrega()
    {
        Assert.False(ChargeRules.PaidInFull(178m, 100m)); // $78 left: required at the entrega.
        Assert.True(ChargeRules.PaidInFull(178m, 178m));
        Assert.True(ChargeRules.PaidInFull(178m, 200m));
        Assert.True(ChargeRules.PaidInFull(null, 100m)); // No total to compare: what was paid counts.
        Assert.False(ChargeRules.PaidInFull(178m, 0m));
        Assert.False(ChargeRules.PaidInFull(null, 0m));
    }

    [Fact]
    public void A_split_payment_is_shown_in_one_line()
    {
        Assert.Equal(("Efectivo", 350m), ChargeRules.Describe([("Efectivo", 350m)]));
        Assert.Equal(("Efectivo $200 + Tarjeta de crédito $150.50", 350.50m), ChargeRules.Describe([("Efectivo", 200m), ("Tarjeta de crédito", 150.50m)]));
        Assert.Equal(((string?)null, (decimal?)null), ChargeRules.Describe([]));
    }
}
