using CleanCom.Domain.Fleet;
using CleanCom.Domain.Routing;

namespace CleanCom.Application.Chofer;

/// <summary>A unidad as the chofer sees it at the start of the shift.</summary>
/// <param name="Name">Brand and model ("Nissan NV200").</param>
/// <param name="Km">Last known odometer reading; the starting km cannot be lower.</param>
/// <param name="Issues">Out of service, open falla or expired documents, in Spanish (a warning; it does not block).</param>
public record ChoferUnidadDto(int Id, string Plate, string Name, int Km, IReadOnlyList<string> Issues);

/// <summary>Total of one forma de pago: recorded in the visits or declared at the end of the shift.</summary>
public record PaymentTotalDto(int FormaPagoId, string FormaPago, decimal Amount, int Count);

/// <summary>
/// The chofer's shift on the day shown (docs/pantallas/apps/chofer.md, Flujo del turno, steps 1 and 7).
/// </summary>
/// <param name="Unidad">The unidad the office assigned to the ruta that day in Rutas; null until then (no shift without it).</param>
/// <param name="Recorded">
/// Reference payments the chofer recorded in the visits of the shift, per forma de pago; the app shows them when
/// declaring the corte de caja.
/// </param>
/// <param name="Declared">What the chofer declared at the end of the shift (corte de caja); empty before.</param>
/// <param name="OpenParadas">Paradas not closed yet (pending, en camino or en sitio).</param>
/// <param name="MaxKmPerShift">Unidad.KmMaximoPorTurno: above it the API asks to confirm the reading.</param>
/// <param name="LunchStartedAt">"Salir a comer"; the pending paradas are timed again from the return.</param>
/// <param name="StartPhoto">The old photo of the dashboard at the start was received (before the checklist).</param>
/// <param name="ChecklistItems">
/// The active points of the checklist (Operación › Checklist del chofer), kept by the app to fill it in without signal.
/// </param>
/// <param name="StartChecklist">What the chofer answered at the start, and which photos arrived.</param>
/// <param name="EndChecklist">What the chofer answered at the end, and which photos arrived.</param>
public record ChoferShiftDto(
    DateTimeOffset? StartedAt,
    int? StartKm,
    DateTimeOffset? EndedAt,
    int? EndKm,
    ChoferUnidadDto? Unidad,
    IReadOnlyList<PaymentTotalDto> Recorded,
    IReadOnlyList<PaymentTotalDto> Declared,
    int OpenParadas,
    int MaxKmPerShift,
    DateTimeOffset? LunchStartedAt,
    DateTimeOffset? LunchEndedAt,
    bool StartPhoto,
    bool EndPhoto,
    IReadOnlyList<CleanCom.Application.Checklist.ChecklistItemDto> ChecklistItems,
    IReadOnlyList<CleanCom.Application.Checklist.ChecklistAnswerDto> StartChecklist,
    IReadOnlyList<CleanCom.Application.Checklist.ChecklistAnswerDto> EndChecklist);

/// <summary>Inicio de turno: the odometer reading of the unidad the office assigned.</summary>
/// <param name="Confirm">The chofer confirms a reading the API asked about (more than Unidad.KmMaximoPorTurno).</param>
/// <param name="LocalId">Id the app gives the action; a resend after losing signal is answered without an error.</param>
/// <param name="At">When it happened on the phone (it may sync later, sin señal); now when empty.</param>
/// <param name="Checklist">The answers of the start checklist (every active point of the start); the photos follow, one by one.</param>
public record StartShiftRequest(
    int Km,
    bool Confirm = false,
    string? LocalId = null,
    DateTimeOffset? At = null,
    IReadOnlyList<CleanCom.Application.Checklist.ChecklistAnswerRequest>? Checklist = null);

/// <summary>What the chofer says they collected with one forma de pago.</summary>
public record DeclaredPaymentRequest(int FormaPagoId, decimal Amount);

/// <summary>Fin de turno: odometer reading and the declaration for the corte de caja.</summary>
/// <param name="Declared">Amount per forma de pago; a forma left out counts as nothing collected.</param>
/// <param name="Confirm">The chofer confirms a long shift or closing with paradas still open.</param>
/// <param name="Checklist">The answers of the end checklist; the photos follow, one by one.</param>
public record EndShiftRequest(
    int Km,
    IReadOnlyList<DeclaredPaymentRequest> Declared,
    string? Notes = null,
    bool Confirm = false,
    string? LocalId = null,
    DateTimeOffset? At = null,
    IReadOnlyList<CleanCom.Application.Checklist.ChecklistAnswerRequest>? Checklist = null);

/// <summary>A falla of the unidad of the day, reported from the app with an optional photo.</summary>
public record ReportFailureRequest(string Description, FailureSeverity Severity, string? LocalId = null, DateTimeOffset? At = null);

/// <summary>"Salir a comer" or "Regresé de comer".</summary>
/// <param name="LocalId">Id the app gives the action; a resend after losing signal is answered without an error.</param>
/// <param name="At">When it happened on the phone (it may sync later, sin señal); now when empty.</param>
public record LunchRequest(string? LocalId = null, DateTimeOffset? At = null);

/// <summary>The optional photo of the dashboard with the odometer reading, sent with the file (multipart).</summary>
public record DashboardPhotoRequest(ShiftMoment Moment, string? LocalId = null, DateTimeOffset? At = null);
