using CleanCom.Domain.Common;
using CleanCom.Domain.Precios;
using CleanCom.Domain.Promociones;

namespace CleanCom.Tests.Precios;

/// <summary>Precios y cotización (docs/03-reglas-de-negocio.md): the quote, its discounts and the WhatsApp text.</summary>
public class CotizacionRulesTests
{
    private const int Tintoreria = 1;
    private const int Lavanderia = 2;

    private static readonly CotizacionItem Camisa = new(10, "Camisa / blusa", Tintoreria, 89, PrecioUnit.Pieza, 2);
    private static readonly CotizacionItem Kilo = new(20, "Lavandería por kilo", Lavanderia, 69, PrecioUnit.Kg, 3.5m);

    [Fact]
    public void Each_garment_is_its_price_by_pieces_or_kilos()
    {
        var quote = CotizacionRules.Calculate([Camisa, Kilo], null, null);
        Assert.Equal(178m, quote.Lines[0].Total);
        Assert.Equal(241.5m, quote.Lines[1].Total);
        Assert.Equal(419.5m, quote.Subtotal);
        Assert.Equal(419.5m, quote.Total);
        // Kilos do not count as prendas when scheduling.
        Assert.Equal(2, quote.Garments);
    }

    [Fact]
    public void A_percentage_promotion_of_a_linea_discounts_only_that_linea()
    {
        var promo = new CotizacionPromocion(1, "Lavado 20%", DiscountType.Porcentaje, 20, Lavanderia, "Lavandería", null);
        var quote = CotizacionRules.Calculate([Camisa, Kilo], promo, null);
        Assert.Equal(48.3m, quote.Discount);
        Assert.Equal(371.2m, quote.Total);
        Assert.Equal("Lavado 20% (20%)", quote.DiscountLabel);
    }

    [Fact]
    public void A_promotion_that_does_not_apply_says_why_and_discounts_nothing()
    {
        var forShoes = new CotizacionPromocion(1, "Tenis $50", DiscountType.Monto, 50, 5, "Calzado (7shoes)", null);
        var quote = CotizacionRules.Calculate([Camisa], forShoes, null);
        Assert.Equal(0, quote.Discount);
        Assert.Equal("Tenis $50 es para Calzado (7shoes) y la cotización no la incluye.", quote.DiscountNotApplied);

        var fromAmount = new CotizacionPromocion(2, "Bienvenida", DiscountType.Monto, 100, null, null, 300);
        quote = CotizacionRules.Calculate([Camisa], fromAmount, null);
        Assert.Equal(0, quote.Discount);
        Assert.Equal("Bienvenida aplica desde $300; la cotización suma $178.", quote.DiscountNotApplied);
    }

    [Fact]
    public void An_amount_never_leaves_the_total_below_zero()
    {
        var promo = new CotizacionPromocion(1, "Cortesía", DiscountType.Monto, 500, null, null, null);
        Assert.Equal(0, CotizacionRules.Calculate([Camisa], promo, null).Total);
        Assert.Equal(0, CotizacionRules.Calculate([Camisa], null, new CotizacionManualDiscount(null, 500)).Total);
    }

    [Fact]
    public void A_discount_by_hand_is_a_percentage_or_pesos_never_both()
    {
        var quote = CotizacionRules.Calculate([Camisa], null, new CotizacionManualDiscount(10, null));
        Assert.Equal(17.8m, quote.Discount);
        Assert.Equal("Descuento 10%", quote.DiscountLabel);
        Assert.Throws<DomainException>(() => CotizacionRules.Calculate([Camisa], null, new CotizacionManualDiscount(10, 20)));
        Assert.Throws<DomainException>(() => CotizacionRules.Calculate([Camisa], null, new CotizacionManualDiscount(120, null)));
        Assert.Throws<DomainException>(() => CotizacionRules.Calculate([Camisa],
            new CotizacionPromocion(1, "X", DiscountType.Porcentaje, 10, null, null, null), new CotizacionManualDiscount(10, null)));
    }

    [Fact]
    public void Pieces_go_without_decimals_and_free_items_are_not_buttons()
    {
        Assert.Throws<DomainException>(() => CotizacionRules.Calculate([Camisa with { Quantity = 1.5m }], null, null));
        Assert.Throws<DomainException>(() => CotizacionRules.Calculate([], null, null));
        Assert.False(CotizacionRules.IsQuotable(DiscountType.ArticuloGratis));
        Assert.False(CotizacionRules.IsQuotable(DiscountType.PrecioEspecial));
    }

    [Fact]
    public void The_text_to_paste_lists_each_garment_the_discount_and_the_note()
    {
        var quote = CotizacionRules.Calculate([Camisa, Kilo], null, new CotizacionManualDiscount(null, 19.5m));
        Assert.Equal(
            "*Cotización CleanCom*\n2 × Camisa / blusa: $178\n3.5 kg de Lavandería por kilo: $241.50\nSubtotal: $419.50\nDescuento $19.50: -$19.50\n*Total: $400*\n\nPago al recibir.",
            CotizacionRules.Text(quote, " Pago al recibir. "));
        Assert.Equal("$1,199", CotizacionRules.Money(1199));
    }

    [Fact]
    public void The_original_list_has_each_group_and_garment_once_with_a_price()
    {
        Assert.Equal(7, PrecioDefaults.Groups.Count);
        Assert.Equal(PrecioDefaults.Groups.Count, PrecioDefaults.Groups.Select(g => g.Name).Distinct().Count());
        Assert.All(PrecioDefaults.Groups, g =>
        {
            Assert.NotEmpty(g.Items);
            Assert.Equal(g.Items.Count, g.Items.Select(i => i.Name).Distinct().Count());
            Assert.All(g.Items, i => Assert.True(i.Amount > 0));
        });
        // The demo list: a camisa in tintorería is $89 and the kilo of lavandería $69.
        Assert.Contains(("Camisa / blusa", 89m, PrecioUnit.Pieza), PrecioDefaults.Groups[0].Items);
        Assert.Contains(PrecioDefaults.Groups, g => g.Name == "Planchado" && g.Aliases.Contains("Planchaduría"));
    }
}
