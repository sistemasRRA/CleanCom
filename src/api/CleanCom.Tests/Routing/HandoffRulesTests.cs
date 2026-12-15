using CleanCom.Domain.Common;
using CleanCom.Domain.Routing;

namespace CleanCom.Tests.Routing;

/// <summary>docs/03-reglas-de-negocio.md, Entregas en sucursal.</summary>
public class HandoffRulesTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 14, 16, 0, 0, TimeSpan.Zero);

    private static CustodyEvent At(int minutes, CustodyStep step) => new(Day.AddMinutes(minutes), step);

    [Fact]
    public void Nothing_happened_means_the_chofer_does_not_have_it() =>
        Assert.False(HandoffRules.Carries([]));

    [Fact]
    public void Collected_and_not_left_at_a_sucursal_the_chofer_has_it() =>
        Assert.True(HandoffRules.Carries([At(0, CustodyStep.Recolecto)]));

    [Fact]
    public void Collected_and_left_at_Leones_the_chofer_no_longer_has_it() =>
        Assert.False(HandoffRules.Carries([At(0, CustodyStep.Recolecto), At(120, CustodyStep.EntregoEnSucursal)]));

    [Fact]
    public void Taken_from_a_sucursal_and_not_delivered_the_chofer_has_it() =>
        Assert.True(HandoffRules.Carries([At(0, CustodyStep.Recolecto), At(60, CustodyStep.EntregoEnSucursal), At(1440, CustodyStep.RecibioDeSucursal)]));

    [Fact]
    public void Delivered_to_the_invitado_the_chofer_no_longer_has_it() =>
        Assert.False(HandoffRules.Carries([At(0, CustodyStep.RecibioDeSucursal), At(90, CustodyStep.EntregoAlInvitado)]));

    [Fact]
    public void Events_count_by_time_not_by_the_order_they_arrive()
    {
        // The handoff synced after signal came back, but it happened after the recolección.
        Assert.False(HandoffRules.Carries([At(120, CustodyStep.EntregoEnSucursal), At(0, CustodyStep.Recolecto)]));
    }

    [Fact]
    public void Leaving_a_pedido_the_chofer_does_not_have_is_refused()
    {
        var error = Assert.Throws<DomainException>(() => HandoffRules.EnsureCanHandOff(HandoffKind.EntregaEnSucursal, carries: false, photos: 1, photoRequired: true));
        Assert.Contains("no lo traes", error.Message);
    }

    [Fact]
    public void Taking_a_pedido_the_chofer_already_has_is_refused()
    {
        var error = Assert.Throws<DomainException>(() => HandoffRules.EnsureCanHandOff(HandoffKind.RecibeDeSucursal, carries: true, photos: 1, photoRequired: true));
        Assert.Equal("Ya traes este pedido.", error.Message);
    }

    [Theory]
    [InlineData(HandoffKind.EntregaEnSucursal, true, "Toma la foto de cómo entregas el pedido en la sucursal.")]
    [InlineData(HandoffKind.RecibeDeSucursal, false, "Toma la foto de cómo recibes el pedido de la sucursal.")]
    public void Without_a_photo_it_is_refused_when_the_photo_is_required(HandoffKind kind, bool carries, string message)
    {
        var error = Assert.Throws<DomainException>(() => HandoffRules.EnsureCanHandOff(kind, carries, photos: 0, photoRequired: true));
        Assert.Equal(message, error.Message);
    }

    [Theory]
    [InlineData(HandoffKind.EntregaEnSucursal, true)]
    [InlineData(HandoffKind.RecibeDeSucursal, false)]
    public void Without_a_photo_it_is_accepted_when_the_photo_is_optional(HandoffKind kind, bool carries) =>
        HandoffRules.EnsureCanHandOff(kind, carries, photos: 0, photoRequired: false);

    [Fact]
    public void An_entrega_is_closed_only_with_the_pedido_taken_from_a_sucursal()
    {
        var error = Assert.Throws<DomainException>(() => HandoffRules.EnsureCanDeliver(12, carries: false));
        Assert.Equal("Primero registra en Sucursal que recibiste el pedido 12; sin eso no se puede cerrar la entrega.", error.Message);
        HandoffRules.EnsureCanDeliver(12, carries: true);
    }

    [Fact]
    public void The_shift_closes_only_when_what_was_collected_today_was_left_at_a_sucursal()
    {
        var error = Assert.Throws<DomainException>(() => HandoffRules.EnsureCanEndShift(["pedido 12 (Ana López)", "pedido 15 (Luis Pérez)"]));
        Assert.Equal("Antes de cerrar tu turno, registra en Sucursal que dejaste lo que recolectaste: pedido 12 (Ana López), pedido 15 (Luis Pérez).", error.Message);
        HandoffRules.EnsureCanEndShift([]);
    }

    [Theory]
    [InlineData(HandoffKind.EntregaEnSucursal, "Leones", "Entregó en sucursal Leones")]
    [InlineData(HandoffKind.RecibeDeSucursal, "Florida", "Recibió de sucursal Florida")]
    public void The_history_says_what_happened_and_where(HandoffKind kind, string lugar, string expected) =>
        Assert.Equal(expected, HandoffRules.Describe(kind, lugar));
}
