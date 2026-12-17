using CleanCom.Application.Kpis;
using CleanCom.Domain.Kpis;

namespace CleanCom.Tests.Kpis;

/// <summary>
/// The red alert of the KPIs (docs/03-reglas-de-negocio.md, KPIs, Alerta en rojo): the periods that just closed, and the
/// email to the responsable.
/// </summary>
public class KpiRedAlertTests
{
    [Fact]
    public void Monday_alerts_the_week_that_closed_yesterday_and_the_month_and_quarter_only_within_seven_days()
    {
        // Monday 7 December 2026: the week of 30 nov–6 dic closed yesterday; November closed 6 days ago; Q3 long ago.
        var closed = KpiAlerts.ClosedPeriods(new DateOnly(2026, 12, 7));
        Assert.Contains((KpiPeriod.Semana, new DateRange(new DateOnly(2026, 11, 30), new DateOnly(2026, 12, 6))), closed);
        Assert.Contains((KpiPeriod.Mes, new DateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30))), closed);
        Assert.DoesNotContain(closed, c => c.Period == KpiPeriod.Trimestre);

        // Friday 1 January 2027: December and the 4th quarter closed yesterday.
        var newYear = KpiAlerts.ClosedPeriods(new DateOnly(2027, 1, 1));
        Assert.Contains(newYear, c => c.Period == KpiPeriod.Trimestre && c.Range.Start == new DateOnly(2026, 10, 1));
        Assert.Contains(newYear, c => c.Period == KpiPeriod.Mes && c.Range.Start == new DateOnly(2026, 12, 1));
    }

    [Theory]
    [InlineData(KpiUnit.Numero, 8.456, "8.46")]
    [InlineData(KpiUnit.Numero, 100000, "100,000")]
    [InlineData(KpiUnit.Porcentaje, 75, "75%")]
    [InlineData(KpiUnit.Porcentaje, 82.5, "82.5%")]
    [InlineData(KpiUnit.Pesos, 12300.4, "$12,300")]
    public void Values_read_as_on_the_KPIs_screen(KpiUnit unit, double value, string text) =>
        Assert.Equal(text, KpiAlerts.Format(unit, (decimal)value));

    [Fact]
    public void Without_a_value_it_says_so() => Assert.Equal("sin datos", KpiAlerts.Format(KpiUnit.Numero, null));

    [Fact]
    public void One_email_lists_the_company_first_then_each_ruta()
    {
        var message = KpiRedEmails.Message("gina@example.com", "Gina Pérez", "Semana del 7 al 13 dic 2026",
        [
            new KpiRedItem("llegadas-a-tiempo", "Llegadas a tiempo", KpiUnit.Porcentaje, 3, "K", 78, 90),
            new KpiRedItem("clientes-atendidos", "Clientes atendidos", KpiUnit.Numero, null, null, 41, 50),
        ], "https://oficina.cleancom.mx/kpis");

        Assert.Equal("2 KPIs en rojo (Semana del 7 al 13 dic 2026)", message.Subject);
        Assert.Contains("Hola Gina:\n\nEstos indicadores de los que eres responsable cerraron en rojo (Semana del 7 al 13 dic 2026):\n\n"
            + "- Clientes atendidos (empresa): 41; meta verde 50.\n- Llegadas a tiempo (Ruta K): 78%; meta verde 90%.\n", message.Body);
        Assert.Equal("Ver KPIs", message.Action?.Label);

        var one = KpiRedEmails.Message("gina@example.com", "Gina", "Noviembre 2026",
            [new KpiRedItem("cobro-anticipado", "Cobro anticipado", KpiUnit.Porcentaje, null, null, null, 60)], link: null);
        Assert.Equal("KPI en rojo: Cobro anticipado (Noviembre 2026)", one.Subject);
        Assert.Contains("Este indicador del que eres responsable cerró en rojo", one.Body);
        Assert.Null(one.Action);
    }
}
