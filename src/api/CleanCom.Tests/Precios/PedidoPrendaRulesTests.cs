using CleanCom.Domain.Precios;

namespace CleanCom.Tests.Precios;

/// <summary>Prendas del pedido (docs/03-reglas-de-negocio.md, Precios y cotización): líneas and prendas aproximadas.</summary>
public class PedidoPrendaRulesTests
{
    private const int Tintoreria = 1;
    private const int Planchado = 2;
    private const int Lavanderia = 3;

    private static readonly Cotizacion Prendas = CotizacionRules.Calculate(
    [
        new CotizacionItem(10, "Camisa / blusa", Planchado, 59, PrecioUnit.Pieza, 3),
        new CotizacionItem(11, "Pantalón", Planchado, 59, PrecioUnit.Pieza, 2),
        new CotizacionItem(20, "Lavandería por kilo", Lavanderia, 69, PrecioUnit.Kg, 4.5m),
    ], null, null);

    [Fact]
    public void Each_prenda_brings_its_linea_and_the_chosen_ones_stay()
    {
        Assert.Equal([Tintoreria, Planchado, Lavanderia], PedidoPrendaRules.Lineas([Tintoreria, Planchado], Prendas));
        Assert.Equal([Planchado, Lavanderia], PedidoPrendaRules.Lineas(null, Prendas));
        Assert.Equal([Tintoreria], PedidoPrendaRules.Lineas([Tintoreria, Tintoreria], null));
    }

    [Fact]
    public void Without_prendas_aproximadas_typed_they_are_the_pieces_and_kilos_do_not_count()
    {
        // 3 camisas + 2 pantalones = 5; the 4.5 kg of lavandería are not pieces.
        Assert.Equal(5, PedidoPrendaRules.Garments(null, Prendas));
        Assert.Equal(8, PedidoPrendaRules.Garments(8, Prendas));
        Assert.Null(PedidoPrendaRules.Garments(null, null));
        var onlyKilos = CotizacionRules.Calculate([new CotizacionItem(20, "Lavandería por kilo", Lavanderia, 69, PrecioUnit.Kg, 3)], null, null);
        Assert.Null(PedidoPrendaRules.Garments(null, onlyKilos));
    }

    [Fact]
    public void The_chofer_reads_each_prenda_by_pieces_or_kilos()
    {
        Assert.Equal("3 × Camisa / blusa", PedidoPrendaRules.Describe("Camisa / blusa", 3, PrecioUnit.Pieza));
        Assert.Equal("4.5 kg de Lavandería por kilo", PedidoPrendaRules.Describe("Lavandería por kilo", 4.5m, PrecioUnit.Kg));
    }
}
