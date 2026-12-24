using CleanCom.Domain.Common;
using CleanCom.Domain.Routing;

namespace CleanCom.Tests.Routing;

/// <summary>Corte de caja (docs/03-reglas-de-negocio.md, Cobro).</summary>
public class CorteCajaRulesTests
{
    private const int Efectivo = 1, Credito = 2, CoDi = 4, Tarjeta = 6;

    // The catalog in order: the old "Tarjeta" is turned off.
    private static readonly (int Id, bool Active)[] Formas = [(Efectivo, true), (Credito, true), (CoDi, true), (Tarjeta, false)];

    private static Dictionary<int, decimal> Amounts(decimal efectivo, decimal credito = 0) =>
        new() { [Efectivo] = efectivo, [Credito] = credito };

    [Fact]
    public void Every_active_forma_de_pago_is_compared_in_order_and_a_missing_one_counts_as_zero()
    {
        var lines = CorteCajaRules.Lines(Formas, Amounts(350, 200), Amounts(350, 200), new Dictionary<int, decimal?>());
        Assert.Equal([Efectivo, Credito, CoDi], lines.Select(l => l.FormaPagoId));
        var codi = lines.Single(l => l.FormaPagoId == CoDi);
        Assert.Equal(0, codi.Declared);
        Assert.Null(codi.VsPos);
        Assert.DoesNotContain(lines, l => l.HasDifference);
    }

    [Fact]
    public void A_forma_de_pago_turned_off_shows_only_when_a_source_has_an_amount_in_it()
    {
        // Charged before the forma was turned off: it still has to be counted.
        var registered = new Dictionary<int, decimal> { [Efectivo] = 100, [Tarjeta] = 200 };
        var lines = CorteCajaRules.Lines(Formas, registered, new Dictionary<int, decimal>(), new Dictionary<int, decimal?>());
        Assert.Equal([Efectivo, Credito, CoDi, Tarjeta], lines.Select(l => l.FormaPagoId));
        Assert.True(lines.Single(l => l.FormaPagoId == Tarjeta).HasDifference);
        // Only the POS has it.
        var pos = new Dictionary<int, decimal?> { [Tarjeta] = 0 };
        Assert.Contains(CorteCajaRules.Lines(Formas, new Dictionary<int, decimal>(), new Dictionary<int, decimal>(), pos), l => l.FormaPagoId == Tarjeta);
    }

    [Fact]
    public void Missing_money_is_a_negative_difference_against_the_visits_and_the_pos()
    {
        // Example of the document: recorded $350 in cash, declared $330, POS $350 → $20 missing against both.
        var line = new CorteLine(Efectivo, Registered: 350, Declared: 330, Pos: 350);
        Assert.Equal(-20, line.VsRegistered);
        Assert.Equal(-20, line.VsPos);
        Assert.True(line.HasDifference);
        // Matching the visits but not the POS is still a difference.
        Assert.True(new CorteLine(Credito, 200, 200, 250).HasDifference);
    }

    [Fact]
    public void A_corte_with_differences_needs_a_note_to_close()
    {
        var lines = new[] { new CorteLine(Efectivo, 350, 330, null) };
        Assert.Contains("anota qué pasó", Assert.Throws<DomainException>(() => CorteCajaRules.EnsureCanClose(false, lines, " ")).Message);
        CorteCajaRules.EnsureCanClose(false, lines, "Faltaron $20 de cambio; se descuentan.");
        CorteCajaRules.EnsureCanClose(false, [new CorteLine(Efectivo, 350, 350, 350)], null);
        Assert.Throws<DomainException>(() => CorteCajaRules.EnsureCanClose(true, [], "x"));
    }

    [Fact]
    public void Only_a_closed_corte_is_reopened_and_with_a_reason()
    {
        Assert.Contains("no está cerrado", Assert.Throws<DomainException>(() => CorteCajaRules.EnsureCanReopen(false, "x")).Message);
        Assert.Contains("por qué se reabre", Assert.Throws<DomainException>(() => CorteCajaRules.EnsureCanReopen(true, " ")).Message);
        CorteCajaRules.EnsureCanReopen(true, "Se capturó mal el punto de venta.");
    }

    [Fact]
    public void The_folio_is_the_date_and_the_ruta()
    {
        Assert.Equal("CC-20261126-F", CorteCajaRules.Folio(new DateOnly(2026, 11, 26), "F"));
    }
}
