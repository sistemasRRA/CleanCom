using System.Globalization;
using CleanCom.Domain.Common;

namespace CleanCom.Domain.Kpis;

/// <summary>
/// An indicator that closed a period in rojo, emailed to the responsable of its goal (docs/03-reglas-de-negocio.md, KPIs,
/// Alerta en rojo). Saved before sending, so each indicator, period, ruta and responsable is emailed once.
/// </summary>
public class KpiRedAlert : Entity
{
    public KpiPeriod Period { get; set; }
    public DateOnly PeriodStart { get; set; }
    public string IndicadorKey { get; set; } = "";
    /// <summary>The ruta of the goal; null for the whole company.</summary>
    public int? RutaId { get; set; }
    public int UserId { get; set; }
    public string Email { get; set; } = "";
    public decimal? Value { get; set; }
    public decimal Green { get; set; }
    /// <summary>Sent by email, or only recorded (test mode, no email or the mail server failed: see EmailDetail).</summary>
    public bool EmailSent { get; set; }
    public string? EmailDetail { get; set; }
}

/// <summary>When and how the red alerts go out.</summary>
public static class KpiAlerts
{
    /// <summary>A period that closed longer ago than this is not alerted anymore (the job was down, or the first run).</summary>
    public const int CatchUpDays = 7;

    /// <summary>
    /// The periods to alert today: the last closed week, month and quarter, when they closed at most
    /// <see cref="CatchUpDays"/> days ago. Running every night, each one is seen the night after it closes.
    /// </summary>
    public static IReadOnlyList<(KpiPeriod Period, DateRange Range)> ClosedPeriods(DateOnly today) =>
        Enum.GetValues<KpiPeriod>()
            .Select(p => (Period: p, Range: KpiRules.Previous(p, today)))
            .Where(c => today.DayNumber - c.Range.End.DayNumber <= CatchUpDays)
            .ToList();

    private static readonly CultureInfo Mexico = CultureInfo.GetCultureInfo("es-MX");

    /// <summary>As the KPIs screen shows it: "8.5", "75%", "$12,300"; "sin datos" without a value.</summary>
    public static string Format(KpiUnit unit, decimal? value) => value is not { } v
        ? "sin datos"
        : unit switch
        {
            KpiUnit.Porcentaje => $"{Math.Round(v, 2).ToString("#,0.##", Mexico)}%",
            KpiUnit.Pesos => Math.Round(v, 0).ToString("$#,0", Mexico),
            _ => Math.Round(v, 2).ToString("#,0.##", Mexico),
        };
}
