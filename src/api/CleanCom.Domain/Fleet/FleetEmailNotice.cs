using CleanCom.Domain.Common;

namespace CleanCom.Domain.Fleet;

/// <summary>
/// A fleet notice that went by email to one address (docs/03-reglas-de-negocio.md, Flota, punto 10). Saved before
/// sending, so running the nightly job again the same day never emails it twice.
/// </summary>
public class FleetEmailNotice : Entity
{
    /// <summary>The business day (Mexico City) of the notice.</summary>
    public DateOnly Day { get; set; }
    public string Email { get; set; } = "";
    public int UnidadId { get; set; }
    public FleetAlertEvent Event { get; set; }
    /// <summary>The notice as the email said it ("Seguro vence el lun 14 dic (en 7 días).").</summary>
    public string Text { get; set; } = "";
    /// <summary>Sent by email, or only recorded (test mode or the mail server failed: see EmailDetail).</summary>
    public bool EmailSent { get; set; }
    public string? EmailDetail { get; set; }
}
