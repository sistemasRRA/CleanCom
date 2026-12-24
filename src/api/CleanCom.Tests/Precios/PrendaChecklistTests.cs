using CleanCom.Domain.Common;
using CleanCom.Domain.Precios;

namespace CleanCom.Tests.Precios;

/// <summary>docs/03-reglas-de-negocio.md, Cerrar visita › Prendas recibidas.</summary>
public class PrendaChecklistTests
{
    // The invitado chose 2 camisas, 1 saco and 3.5 kg of lavandería.
    private static readonly PedidoPrenda Camisa = new() { Id = 1, Name = "Camisa / blusa", Unit = PrecioUnit.Pieza, Quantity = 2 };
    private static readonly PedidoPrenda Saco = new() { Id = 2, Name = "Saco", Unit = PrecioUnit.Pieza, Quantity = 1 };
    private static readonly PedidoPrenda Kilos = new() { Id = 3, Name = "Lavandería por kilo", Unit = PrecioUnit.Kg, Quantity = 3.5m };
    private static readonly PedidoPrenda[] Pieces = [Camisa, Saco];

    private static ReceivedPrenda[] Received(params (int Id, decimal Quantity)[] items) =>
        items.Select(i => new ReceivedPrenda(i.Id, i.Quantity)).ToArray();

    [Fact]
    public void A_pedido_without_prendas_needs_no_checklist()
    {
        Assert.Empty(PrendaChecklist.Check([], null, 5));
        Assert.Empty(PrendaChecklist.Differences([], new Dictionary<int, decimal>(), 5));
    }

    [Fact]
    public void Everything_as_chosen_has_no_differences()
    {
        var received = PrendaChecklist.Check(Pieces, Received((1, 2), (2, 1)), 3);
        Assert.Equal(2, received[1]);
        Assert.Empty(PrendaChecklist.Differences(Pieces, received, 3));
    }

    [Fact]
    public void A_missing_piece_is_a_difference()
    {
        var received = PrendaChecklist.Check(Pieces, Received((1, 1), (2, 1)), 2);
        Assert.Equal(["Camisa / blusa: recibió 1 de 2"], PrendaChecklist.Differences(Pieces, received, 2));
    }

    [Fact]
    public void Prendas_recogidas_beyond_the_list_are_counted_outside_it()
    {
        var received = PrendaChecklist.Check(Pieces, Received((1, 2), (2, 1)), 6);
        Assert.Equal(["3 prendas fuera de la lista"], PrendaChecklist.Differences(Pieces, received, 6));
        received = PrendaChecklist.Check(Pieces, Received((1, 2), (2, 1)), 4);
        Assert.Equal(["1 prenda fuera de la lista"], PrendaChecklist.Differences(Pieces, received, 4));
    }

    [Fact]
    public void Kilos_are_only_received_or_not()
    {
        PedidoPrenda[] prendas = [Camisa, Kilos];
        var received = PrendaChecklist.Check(prendas, Received((1, 2), (3, 0)), 2);
        Assert.Equal(["Lavandería por kilo: no se recibió"], PrendaChecklist.Differences(prendas, received, 2));
        // Received: its pieces are not counted, so the prendas recogidas beyond the list are not a difference.
        received = PrendaChecklist.Check(prendas, Received((1, 2), (3, 3.5m)), 15);
        Assert.Empty(PrendaChecklist.Differences(prendas, received, 15));
    }

    [Fact]
    public void Every_prenda_is_checked_once()
    {
        var missing = Assert.Throws<DomainException>(() => PrendaChecklist.Check(Pieces, Received((1, 2)), 2));
        Assert.Contains("marca cuántas recibiste de cada una", missing.Message);
        Assert.Throws<DomainException>(() => PrendaChecklist.Check(Pieces, null, 3));
        Assert.Throws<DomainException>(() => PrendaChecklist.Check(Pieces, Received((1, 2), (1, 2)), 4));
        var other = Assert.Throws<DomainException>(() => PrendaChecklist.Check(Pieces, Received((1, 2), (9, 1)), 3));
        Assert.Equal("Una de las prendas no es de este pedido.", other.Message);
    }

    [Fact]
    public void Pieces_are_whole_and_within_range()
    {
        Assert.Throws<DomainException>(() => PrendaChecklist.Check(Pieces, Received((1, 1.5m), (2, 1)), 3));
        Assert.Throws<DomainException>(() => PrendaChecklist.Check(Pieces, Received((1, -1), (2, 1)), 3));
        Assert.Throws<DomainException>(() => PrendaChecklist.Check(Pieces, Received((1, 501), (2, 1)), 600));
    }

    [Fact]
    public void Prendas_recogidas_cannot_be_fewer_than_the_pieces_checked()
    {
        var error = Assert.Throws<DomainException>(() => PrendaChecklist.Check(Pieces, Received((1, 2), (2, 1)), 2));
        Assert.Equal("Las prendas recogidas (2) no pueden ser menos que las que marcaste en la lista (3).", error.Message);
    }

    [Fact]
    public void Each_line_tells_its_own_difference()
    {
        Assert.Equal("recibió 3 de 2", PrendaChecklist.LineDifference(PrecioUnit.Pieza, 2, 3));
        Assert.Equal("no se recibió", PrendaChecklist.LineDifference(PrecioUnit.Kg, 3.5m, 0));
        Assert.Null(PrendaChecklist.LineDifference(PrecioUnit.Kg, 3.5m, 3.5m));
        Assert.Null(PrendaChecklist.LineDifference(PrecioUnit.Pieza, 2, 2));
        Assert.Null(PrendaChecklist.LineDifference(PrecioUnit.Pieza, 2, null));
    }

    [Fact]
    public void The_notice_names_the_invitado_the_ruta_and_the_differences()
    {
        Assert.Equal("Prendas distintas en la recolección de Paula (ruta F): Saco: recibió 0 de 1; 2 prendas fuera de la lista.",
            PrendaChecklist.Notice("Paula", "F", ["Saco: recibió 0 de 1", "2 prendas fuera de la lista"]));
        Assert.Equal(500, PrendaChecklist.Notice("Paula", "F", [new string('x', 600)]).Length);
    }
}
