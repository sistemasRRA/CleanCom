using CleanCom.Domain.Precios;

namespace CleanCom.Tests.Precios;

/// <summary>"¿Llegamos?" of Responder rápido (docs/03-reglas-de-negocio.md, Precios y cotización).</summary>
public class LlegamosRulesTests
{
    [Fact]
    public void A_covered_place_says_the_days_and_the_next_visit()
    {
        // Example of the demo: CP 01090, zona K3, Wednesday and Saturday, next visit Wednesday 16 December.
        var text = LlegamosRules.Covered(LlegamosRules.Place(["La Otra Banda"], "01090"), [DayOfWeek.Saturday, DayOfWeek.Wednesday],
            new DateOnly(2026, 12, 16), new DateOnly(2026, 12, 19));
        Assert.Equal("¡Sí llegamos a La Otra Banda (CP 01090)! Pasamos miércoles y sábado. La próxima visita es el miércoles 16 de diciembre, o el sábado 19 de diciembre.", text);
    }

    [Fact]
    public void An_uncovered_place_says_so_by_cp_or_by_name()
    {
        Assert.Equal("Por ahora no llegamos al CP 54690.", LlegamosRules.NotCovered(" 54690 "));
        Assert.Equal("Por ahora no llegamos a Lomas Verdes.", LlegamosRules.NotCovered("Lomas Verdes"));
        Assert.False(LlegamosRules.IsPostalCode("5469"));
    }

    [Fact]
    public void Many_colonias_of_a_cp_are_summarized()
    {
        Assert.Equal("Florida y Guadalupe Inn (CP 01020)", LlegamosRules.Place(["Florida", "Guadalupe Inn"], "01020"));
        Assert.Equal("A, B y 2 colonias más (CP 01000)", LlegamosRules.Place(["A", "B", "C", "D"], "01000"));
    }
}
