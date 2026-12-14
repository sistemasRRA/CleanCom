using CleanCom.Domain.Routing;

namespace CleanCom.Application.Checklist;

/// <summary>A point of the chofer's checklist (Operación › Checklist del chofer).</summary>
/// <param name="SortOrder">Position in the checklist, from the lowest.</param>
/// <param name="AtStart">Asked when starting the shift.</param>
/// <param name="AtEnd">Asked when closing the shift.</param>
public record ChecklistItemDto(
    int Id,
    string Name,
    string? Hint,
    int SortOrder,
    bool RequiresPhoto,
    ChecklistCamera Camera,
    bool AtStart,
    bool AtEnd,
    bool Active);

public record SaveChecklistItemRequest(
    string Name,
    string? Hint,
    int SortOrder,
    bool RequiresPhoto,
    ChecklistCamera Camera,
    bool AtStart,
    bool AtEnd,
    bool Active = true);

/// <summary>An answer of the chofer as the app sends it with "Iniciar turno" or "Cerrar turno".</summary>
/// <param name="Comment">Optional; required when the point is "Con problemas".</param>
public record ChecklistAnswerRequest(int ItemId, ChecklistResult Result, string? Comment);

/// <summary>The photo of one checklist point, sent with the file (multipart) after the shift action.</summary>
/// <param name="LocalId">Id the app gives the upload; a resend after losing signal is not saved twice.</param>
public record ChecklistPhotoRequest(ShiftMoment Moment, int ItemId, string? LocalId = null, DateTimeOffset? At = null);

/// <summary>An answer of a shift: how the point was found, the comment and whether its photo arrived.</summary>
/// <param name="PhotoId">Id to open the photo (GET /checklist/fotos/{id}); null until it arrives or when not asked.</param>
public record ChecklistAnswerDto(
    int ItemId,
    string ItemName,
    ChecklistResult Result,
    string? Comment,
    bool RequiresPhoto,
    int? PhotoId,
    DateTimeOffset? PhotoAt);

/// <summary>
/// One moment (start or end) of a shift's checklist for the office.
/// </summary>
/// <param name="Done">The chofer started (or closed) the shift; the checklist goes with it.</param>
/// <param name="Due">Its time passed (departure or return plus Checklist.ToleranciaMinutos): what is missing gets a notice.</param>
/// <param name="Missing">What is missing, in Spanish ("faltan fotos del checklist de inicio: Llantas"); null when complete.</param>
/// <param name="Problems">Points answered "Con problemas".</param>
/// <param name="AlertSentAt">When the notice of a missing checklist went out (email and bell); null when there was none.</param>
/// <param name="AlertDetail">What the notice said, and whether the email went out.</param>
public record ShiftChecklistMomentDto(
    ShiftMoment Moment,
    bool Done,
    bool Due,
    DateTimeOffset? At,
    string? Missing,
    int Problems,
    IReadOnlyList<ChecklistAnswerDto> Answers,
    DateTimeOffset? AlertSentAt,
    string? AlertDetail);

/// <summary>The checklist of one ruta del día (Evidencias y caja › Checklist, Unidades).</summary>
public record ShiftChecklistDto(
    int RutaDiaId,
    DateOnly Date,
    string DateLabel,
    string RutaCode,
    string RutaColor,
    string? ChoferName,
    int? UnidadId,
    string? UnidadPlate,
    ShiftChecklistMomentDto Start,
    ShiftChecklistMomentDto End);

/// <summary>The checklists of a day (Evidencias y caja › Checklist).</summary>
/// <param name="Incomplete">Shifts with something missing at the start or the end.</param>
public record ShiftChecklistsDto(DateOnly Date, string Label, IReadOnlyList<ShiftChecklistDto> Turnos, int Incomplete);
