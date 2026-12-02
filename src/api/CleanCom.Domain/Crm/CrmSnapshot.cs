namespace CleanCom.Domain.Crm;

/// <summary>
/// The CRM status of an invitado as <see cref="CrmRules"/> calculated it, saved so the CRM list filters, counts and
/// pages in SQL instead of evaluating every invitado on each read. It depends on the day: one evaluated on another day,
/// or before a change to the invitado, their pedidos or addresses, the zonas, rutas or the CRM settings, is stale and
/// is evaluated again before reading. The office's manual status is not here: it is read from the invitado.
/// </summary>
public class CrmSnapshot
{
    public int InvitadoId { get; set; }

    /// <summary>Calculated status (before the office's manual status).</summary>
    public CrmStatus Status { get; set; }

    /// <summary>Why the calculated status, in Spanish.</summary>
    public string Why { get; set; } = "";

    public int ServiceCount { get; set; }
    public int? FrequencyDays { get; set; }
    public DateOnly? LastService { get; set; }
    public DateOnly? LeTocaDate { get; set; }
    public DateOnly? SuggestedVisit { get; set; }
    public DateOnly? NextRecoleccion { get; set; }

    // From the address the CRM uses (the first active one with a zona).
    public int? RutaId { get; set; }
    public string? RutaCode { get; set; }
    public string? ZonaCode { get; set; }
    public string? Neighborhood { get; set; }

    /// <summary>The zona's visit days as bits (1 &lt;&lt; DayOfWeek), so "its ruta comes tomorrow" is a SQL filter.</summary>
    public int VisitDays { get; set; }

    /// <summary>Business day (Mexico City) it was evaluated for.</summary>
    public DateOnly EvaluatedOn { get; set; }

    /// <summary>When it was evaluated (UTC), to compare with the changes made after.</summary>
    public DateTimeOffset EvaluatedAt { get; set; }

    /// <summary>Takes the values of a new evaluation of the same invitado.</summary>
    public void CopyFrom(CrmSnapshot s)
    {
        Status = s.Status;
        Why = s.Why;
        ServiceCount = s.ServiceCount;
        FrequencyDays = s.FrequencyDays;
        LastService = s.LastService;
        LeTocaDate = s.LeTocaDate;
        SuggestedVisit = s.SuggestedVisit;
        NextRecoleccion = s.NextRecoleccion;
        RutaId = s.RutaId;
        RutaCode = s.RutaCode;
        ZonaCode = s.ZonaCode;
        Neighborhood = s.Neighborhood;
        VisitDays = s.VisitDays;
        EvaluatedOn = s.EvaluatedOn;
        EvaluatedAt = s.EvaluatedAt;
    }

    public static int Mask(IEnumerable<DayOfWeek> days) => days.Aggregate(0, (mask, d) => mask | Bit(d));

    public static int Bit(DayOfWeek day) => 1 << (int)day;
}
