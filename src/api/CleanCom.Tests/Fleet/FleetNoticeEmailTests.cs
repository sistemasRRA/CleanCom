using CleanCom.Application.Fleet;
using CleanCom.Domain.Fleet;

namespace CleanCom.Tests.Fleet;

/// <summary>
/// The fleet notices by email (docs/03-reglas-de-negocio.md, Flota, punto 10): one email per address with all of
/// today's notices, grouped by unidad.
/// </summary>
public class FleetNoticeEmailTests
{
    private static readonly DateOnly Today = new(2026, 12, 17);

    [Fact]
    public void One_email_lists_the_notices_of_each_unidad_with_a_button_to_Unidades()
    {
        var message = FleetNoticeEmails.Message("admin@example.com",
        [
            new DueFleetNotice(2, "NY2222B", "Italika Tornado", FleetAlertEvent.Seguro, "Seguro vence el jue 24 dic (en 7 días)."),
            new DueFleetNotice(1, "A12BCD", "Nissan NV200", FleetAlertEvent.PagoRecurrente, "Tenencia: pago el dom 20 dic (en 3 días)."),
            new DueFleetNotice(2, "NY2222B", "Italika Tornado", FleetAlertEvent.Servicio, "Servicio el jue 17 dic."),
        ], Today, "https://oficina.cleancom.mx/unidades");

        Assert.Equal(["admin@example.com"], message.To);
        Assert.Equal("Avisos de flota: 3 avisos para hoy (jue 17 dic)", message.Subject);
        Assert.Contains("Estos avisos de las unidades tocan hoy:\n\nA12BCD · Nissan NV200\n- Tenencia: pago el dom 20 dic (en 3 días).\n\nNY2222B · Italika Tornado\n- Seguro vence el jue 24 dic (en 7 días).\n- Servicio el jue 17 dic.\n", message.Body);
        Assert.Contains("\nhttps://oficina.cleancom.mx/unidades\n", message.Body);
        Assert.Equal("Abrir Unidades", message.Action?.Label);
    }

    [Fact]
    public void One_notice_reads_in_singular_and_without_web_address_there_is_no_button()
    {
        var message = FleetNoticeEmails.Message("admin@example.com",
            [new DueFleetNotice(1, "A12BCD", "", FleetAlertEvent.TarjetaCirculacion, "Tarjeta de circulación vence el sáb 16 ene (en 30 días).")],
            Today, link: null);

        Assert.Equal("Avisos de flota: 1 aviso para hoy (jue 17 dic)", message.Subject);
        Assert.StartsWith("Este aviso de las unidades toca hoy:\n\nA12BCD\n- Tarjeta", message.Body);
        Assert.Null(message.Action);
    }

    [Fact]
    public void A_falla_says_who_reported_what_and_when_with_a_button_to_the_unidad()
    {
        // 15:48 UTC is 9:48 in Mexico City.
        var report = new FallaReport(5, "NY2222B", "Italika Tornado", "K", "Prueba Chofer K", "alta", "Se apagó en Insurgentes y no arranca",
            new DateTimeOffset(2026, 12, 17, 15, 48, 0, TimeSpan.Zero), HasPhoto: true);
        var message = FleetNoticeEmails.Falla("admin@example.com", report, "https://oficina.cleancom.mx/unidades?unidad=5");

        Assert.Equal("Falla alta en la unidad NY2222B (Ruta K)", message.Subject);
        Assert.StartsWith("Prueba Chofer K reportó una falla alta en la unidad NY2222B · Italika Tornado (Ruta K):\n\nSe apagó en Insurgentes y no arranca\n\nDía: jue 17 dic\nHora del reporte: 9:48\nCon foto", message.Body);
        Assert.Equal("Ver la unidad", message.Action?.Label);
        Assert.Equal("https://oficina.cleancom.mx/unidades?unidad=5", message.Action?.Url);

        var withoutRuta = FleetNoticeEmails.Falla("admin@example.com", report with { Ruta = null, HasPhoto = false }, link: null);
        Assert.Equal("Falla alta en la unidad NY2222B", withoutRuta.Subject);
        Assert.Contains("Sin foto.", withoutRuta.Body);
        Assert.Null(withoutRuta.Action);
    }

    [Theory]
    // Thursday 17 December 2026: 4 is Thursday (1 Monday … 7 Sunday).
    [InlineData(4, "07:00", "07:00", true)]
    [InlineData(4, "07:00", "06:59", false)]
    [InlineData(4, "07:00", "23:30", true)]
    [InlineData(1, "07:00", "09:00", false)]
    [InlineData(0, "00:00", "09:00", false)]
    [InlineData(8, "00:00", "09:00", false)]
    public void The_weekly_summary_goes_on_its_day_from_its_hour(int weekday, string at, string now, bool due) =>
        Assert.Equal(due, FleetSummaries.IsDue(Today, TimeOnly.Parse(now), weekday, TimeOnly.Parse(at)));

    [Fact]
    public void Sunday_is_seven() =>
        Assert.True(FleetSummaries.IsDue(new DateOnly(2026, 12, 20), new TimeOnly(8, 0), 7, new TimeOnly(7, 0)));

    [Fact]
    public void The_summary_counts_and_lists_overdue_first_by_unidad()
    {
        var message = FleetNoticeEmails.WeeklySummary("admin@example.com",
        [
            new PendingFleetItem(1, "A12BCD", "Nissan NV200", FleetAlertEvent.Servicio, FleetAlertLevel.PorVencer, "Servicio el lun 4 ene (en 18 días).", new DateOnly(2027, 1, 4)),
            new PendingFleetItem(1, "A12BCD", "Nissan NV200", FleetAlertEvent.Seguro, FleetAlertLevel.Vencido, "Seguro: venció el lun 14 dic.", new DateOnly(2026, 12, 14)),
            new PendingFleetItem(2, "NY2222B", "", FleetAlertEvent.PagoRecurrente, FleetAlertLevel.PorVencer, "Tenencia: pago el dom 20 dic (en 3 días).", new DateOnly(2026, 12, 20)),
        ], Today, 30, "https://oficina.cleancom.mx/unidades");

        Assert.Equal("Resumen semanal de flota (jue 17 dic): 1 vencido o con falla y 2 por vencer", message.Subject);
        Assert.StartsWith("Lo que ya venció o vence en los próximos 30 días en las unidades: 1 vencido o con falla y 2 por vencer.\n\nA12BCD · Nissan NV200\n- Seguro: venció el lun 14 dic.\n- Servicio el lun 4 ene (en 18 días).\n\nNY2222B\n- Tenencia", message.Body);
        Assert.Equal("Abrir Unidades", message.Action?.Label);
    }

    [Fact]
    public void Recipients_and_channels_split_by_comma_or_semicolon() =>
        Assert.Equal(["a@example.com", "Logistica", "Correo"], FleetNoticeEmails.Split(" a@example.com; Logistica ,,Correo"));
}
