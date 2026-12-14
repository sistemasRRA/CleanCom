using CleanCom.Domain.Common;

namespace CleanCom.Domain.Routing;

/// <summary>When something of the shift happens: at its start or at its end (checklist, photo of the dashboard).</summary>
public enum ShiftMoment
{
    Inicio,
    Fin,
}

/// <summary>Which camera of the phone takes the photo of a checklist point.</summary>
public enum ChecklistCamera
{
    Trasera,
    /// <summary>The selfie with the uniform.</summary>
    Frontal,
}

/// <summary>How the chofer found a checklist point.</summary>
public enum ChecklistResult
{
    Bien,
    ConProblemas,
}

/// <summary>
/// A point of the chofer's checklist at the start and the end of the shift (docs/03-reglas-de-negocio.md, Checklist
/// del turno), edited in Operación › Checklist del chofer. Never deleted: a point taken out is marked inactive and the
/// shifts that already answered it keep their answer.
/// </summary>
public class ChecklistItem : Entity, IActivatable
{
    /// <summary>What the chofer checks, as the app shows it ("Frente del vehículo con placas visibles").</summary>
    public string Name { get; set; } = "";
    /// <summary>Optional help shown under the name ("Asientos, palanca, limpieza").</summary>
    public string? Hint { get; set; }
    /// <summary>Position in the checklist, from the lowest.</summary>
    public int SortOrder { get; set; }
    public bool RequiresPhoto { get; set; } = true;
    public ChecklistCamera Camera { get; set; }
    public bool AtStart { get; set; } = true;
    public bool AtEnd { get; set; } = true;
    public bool Active { get; set; } = true;
}

/// <summary>
/// The chofer's answer to one checklist point in one shift (start or end), with its photo once it is uploaded. The name
/// of the point is kept as it was, so renaming it later does not change past shifts.
/// </summary>
public class ShiftChecklistAnswer : Entity
{
    public int RutaDiaId { get; set; }
    public ShiftMoment Moment { get; set; }
    public int ChecklistItemId { get; set; }
    public string ItemName { get; set; } = "";
    public bool RequiresPhoto { get; set; }
    public ChecklistResult Result { get; set; }
    public string? Comment { get; set; }
    /// <summary>The photo on the server's disk (never in SQL Server); null until it arrives.</summary>
    public string? PhotoPath { get; set; }
    public string? PhotoContentType { get; set; }
    public DateTimeOffset? PhotoAt { get; set; }
    /// <summary>Local id of the photo upload in the app; a resend after losing signal is not saved twice.</summary>
    public string? PhotoLocalId { get; set; }
}

/// <summary>
/// The notice that a shift's checklist is missing or incomplete (email and office bell), one per ruta del día and
/// moment, so the job that checks the shifts never sends it twice.
/// </summary>
public class ShiftChecklistAlert : Entity
{
    public int RutaDiaId { get; set; }
    public ShiftMoment Moment { get; set; }
    /// <summary>What was missing, in Spanish, as the email said it.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Who it was sent to (comma separated), as Checklist.CorreosAviso said then.</summary>
    public string Recipients { get; set; } = "";
    /// <summary>Sent by email, or only recorded (test mode, no recipients or the mail server failed: see EmailDetail).</summary>
    public bool EmailSent { get; set; }
    public string? EmailDetail { get; set; }
}

/// <summary>An answer as the chofer sends it from the app.</summary>
public record ChecklistAnswerInput(int ItemId, ChecklistResult Result, string? Comment);

/// <summary>What a shift has of its checklist, to tell what is missing.</summary>
/// <param name="PhotoReceived">The answer's photo arrived (or the point does not ask for one).</param>
public record ChecklistAnswerState(int ItemId, string ItemName, bool PhotoReceived);

/// <summary>
/// Pure rules of the shift checklist (docs/03-reglas-de-negocio.md, Checklist del turno).
/// </summary>
public static class ChecklistRules
{
    public const int MaxCommentLength = 500;

    /// <summary>
    /// The points the chofer must answer at a moment: the active ones of that moment that existed when the chofer filled
    /// it in (a point added later, while the start waited for signal, is not asked for).
    /// </summary>
    public static IReadOnlyList<ChecklistItem> Required(IEnumerable<ChecklistItem> items, ShiftMoment moment, DateTimeOffset filledAt) =>
        items.Where(i => i.Active && (moment == ShiftMoment.Inicio ? i.AtStart : i.AtEnd) && i.CreatedAt <= filledAt)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.Id)
            .ToList();

    /// <summary>
    /// Checks the answers against the points: every required one answered once, a point "Con problemas" says what in
    /// its comment, and no point that does not exist. Returns the error in Spanish, or null when they are complete.
    /// </summary>
    public static string? Validate(IReadOnlyList<ChecklistItem> required, IReadOnlyCollection<int> knownItemIds, IReadOnlyList<ChecklistAnswerInput> answers)
    {
        if (answers.GroupBy(a => a.ItemId).Any(g => g.Count() > 1))
        {
            return "El checklist trae un punto repetido.";
        }
        if (answers.Any(a => !knownItemIds.Contains(a.ItemId)))
        {
            return "El checklist trae un punto que no existe. Actualiza la app.";
        }
        var answered = answers.Select(a => a.ItemId).ToHashSet();
        var missing = required.Where(i => !answered.Contains(i.Id)).Select(i => i.Name).ToList();
        if (missing.Count > 0)
        {
            return $"Completa el checklist: falta {List(missing)}.";
        }
        var noComment = answers.Where(a => a.Result == ChecklistResult.ConProblemas && string.IsNullOrWhiteSpace(a.Comment))
            .Select(a => required.FirstOrDefault(i => i.Id == a.ItemId)?.Name).OfType<string>().ToList();
        if (noComment.Count > 0)
        {
            return $"Escribe qué problema tiene {List(noComment)}.";
        }
        return null;
    }

    /// <summary>
    /// When the job checks a moment of the shift: the departure from the base (start) or the ruta's return time
    /// (end, Saturday's on Saturdays), plus the tolerance to gather the evidence (Checklist.ToleranciaMinutos).
    /// Example: departure 9:00 and 20 minutes → 9:20.
    /// </summary>
    public static TimeOnly Deadline(TimeOnly reference, int toleranceMinutes) => reference.AddMinutes(toleranceMinutes);

    /// <summary>
    /// What is missing of one moment of a shift, in Spanish, or null when it is complete. <paramref name="done"/> is
    /// whether the chofer did that moment (started or closed the shift from the app); <paramref name="answers"/> what
    /// the chofer answered then.
    /// </summary>
    public static string? Missing(ShiftMoment moment, bool done, bool closedByOffice, IReadOnlyList<ChecklistAnswerState> answers)
    {
        if (!done)
        {
            return moment == ShiftMoment.Inicio
                ? "no ha iniciado su turno ni hecho el checklist de inicio"
                : "no ha cerrado su turno ni hecho el checklist de cierre";
        }
        if (answers.Count == 0)
        {
            return moment == ShiftMoment.Inicio
                ? "inició su turno sin checklist de inicio"
                : closedByOffice ? "oficina cerró su turno; no hizo el checklist de cierre" : "cerró su turno sin checklist de cierre";
        }
        var photos = answers.Where(a => !a.PhotoReceived).Select(a => a.ItemName).ToList();
        return photos.Count == 0 ? null : $"faltan fotos del checklist de {(moment == ShiftMoment.Inicio ? "inicio" : "cierre")}: {string.Join(", ", photos)}";
    }

    /// <summary>The email addresses of Checklist.CorreosAviso: separated by commas, semicolons or spaces.</summary>
    public static IReadOnlyList<string> Recipients(string? text) =>
        (text ?? "").Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>A plausible email address: text, one @ and a domain with a dot.</summary>
    public static bool IsEmail(string text)
    {
        var at = text.IndexOf('@');
        return at > 0 && at == text.LastIndexOf('@') && text.IndexOf('.', at) > at + 1 && !text.EndsWith('.') && !text.Any(char.IsWhiteSpace);
    }

    private static string List(IReadOnlyList<string> names) =>
        names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} y {names[^1]}";
}
