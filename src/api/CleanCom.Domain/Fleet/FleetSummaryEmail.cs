using CleanCom.Domain.Common;

namespace CleanCom.Domain.Fleet;

/// <summary>
/// The weekly fleet summary that went to one address (docs/03-reglas-de-negocio.md, Flota, punto 12). Saved before
/// sending, so it goes once a week per address.
/// </summary>
public class FleetSummaryEmail : Entity
{
    /// <summary>The business day (Mexico City) it was sent for.</summary>
    public DateOnly Day { get; set; }
    public string Email { get; set; } = "";
    /// <summary>How many pending items it listed.</summary>
    public int Items { get; set; }
    /// <summary>Sent by email, or only recorded (test mode or the mail server failed: see EmailDetail).</summary>
    public bool EmailSent { get; set; }
    public string? EmailDetail { get; set; }
}

/// <summary>When the weekly summary goes out (Flota.ResumenDia, Flota.ResumenHora).</summary>
public static class FleetSummaries
{
    /// <summary>
    /// Today is the summary's day (1 Monday … 7 Sunday; 0 or anything else: off) and its hour has come. A day the API is
    /// down past that hour goes out as soon as it comes back the same day; another day, the next week.
    /// </summary>
    public static bool IsDue(DateOnly today, TimeOnly now, int weekday, TimeOnly at) =>
        weekday is >= 1 and <= 7 && (int)today.DayOfWeek == weekday % 7 && now >= at;
}
