namespace CleanCom.Application.Chofer;

/// <summary>Where the phone is; empty when the chofer did not give location permission.</summary>
/// <param name="LocalId">Id the app gives the action; a resend after losing signal is answered without an error.</param>
/// <param name="At">When it happened on the phone (it may sync later, sin señal); now when empty.</param>
public record ChoferLocationRequest(double? Lat, double? Lng, string? LocalId = null, DateTimeOffset? At = null);

/// <param name="ConfirmOutsideRadius">The chofer confirms arriving farther than Gps.ToleranciaMetros; the office sees it.</param>
public record ArriveRequest(double? Lat, double? Lng, bool ConfirmOutsideRadius, string? LocalId = null, DateTimeOffset? At = null);

/// <summary>
/// "Cerrar visita": what was done. Prendas for a recolección; forma (an active one of Operación › Formas de pago) and
/// monto of the reference payment for an entrega.
/// The photos and signature are uploaded first (POST /chofer/evidencias, /chofer/evidencias/firma).
/// </summary>
/// <param name="LocalId">Id the app gives the action; a resend after losing signal is answered without closing twice.</param>
/// <param name="Prendas">
/// A recolección whose pedido has prendas: what the chofer received of each one (every prenda once; pieces counted,
/// kilos the quantity scheduled or 0). See PrendaChecklist.
/// </param>
/// <param name="Payments">
/// The payment received, split by forma de pago (each one once). Required at the entrega of a pedido. See ChargeRules.
/// </param>
public record CloseVisitRequest(
    string? LocalId,
    int? Garments,
    string? Notes,
    IReadOnlyList<PaymentRequest>? Payments,
    double? Lat,
    double? Lng,
    DateTimeOffset? At = null,
    IReadOnlyList<ReceivedPrendaRequest>? Prendas = null);

/// <summary>One forma de pago of the payment received at the entrega and its amount.</summary>
public record PaymentRequest(int FormaPagoId, decimal Amount);

/// <summary>What the chofer received of one prenda of the pedido (<c>Id</c> of the prenda in the ruta).</summary>
public record ReceivedPrendaRequest(int Id, decimal Quantity);

/// <summary>"No realizada": motivo of the catalog (visitas no realizadas) and/or written, with its photo uploaded first.</summary>
public record NotDoneRequest(string? LocalId, int? ReasonId, string? Note, double? Lat, double? Lng, DateTimeOffset? At = null);

/// <summary>
/// The invitado's signature as strokes drawn on a canvas of <paramref name="Width"/> × <paramref name="Height"/>:
/// each stroke is a flat list x1, y1, x2, y2…. The API draws the image, so no file from the phone is stored as is.
/// </summary>
public record SignatureRequest(int ParadaId, string? LocalId, double Width, double Height, IReadOnlyList<IReadOnlyList<double>> Strokes, DateTimeOffset? TakenAt);

/// <summary>An uploaded photo or signature.</summary>
public record EvidenceDto(int Id, int ParadaId, CleanCom.Domain.Routing.EvidenceKind Kind, DateTimeOffset TakenAt, int? DistanceMeters);

/// <summary>A motivo for a visit not done (Operación › Otros catálogos).</summary>
public record ChoferReasonDto(int Id, string Text);
