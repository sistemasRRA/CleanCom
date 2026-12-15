using CleanCom.Api.Common;
using CleanCom.Application.Chofer;
using CleanCom.Application.Tracking;
using CleanCom.Domain.Access;
using CleanCom.Domain.Routing;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

/// <summary>
/// Endpoints of the chofer app. They work on the operador linked to the signed-in user.
/// </summary>
[ApiController]
[Route("chofer")]
[Tags("App del chofer")]
public class ChoferController(
    ChoferService service,
    ChoferVisitService visits,
    ChoferShiftService shifts,
    LocationService locations,
    ChoferPreviewService preview,
    SucursalHandoffService sucursal) : ControllerBase
{
    /// <summary>
    /// Inicio de turno: the unidad (the office's, or the one the chofer chooses) and its starting km. Lower than the
    /// unidad's km is rejected; more than Unidad.KmMaximoPorTurno above it answers 409 until the chofer confirms.
    /// </summary>
    [HttpPost("turno/iniciar")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<ChoferRutaDto> StartShift(StartShiftRequest request, CancellationToken ct) =>
        shifts.StartAsync(request, ct);

    /// <summary>
    /// Fin de turno: final km and what was collected per forma de pago (corte de caja). A long shift or paradas still
    /// open answer 409 until the chofer confirms.
    /// </summary>
    [HttpPost("turno/cerrar")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<ChoferRutaDto> EndShift(EndShiftRequest request, CancellationToken ct) =>
        shifts.EndAsync(request, ct);

    /// <summary>"Salir a comer": once a day, shift open, no visit in progress. The pending paradas count Comida.Minutos.</summary>
    [HttpPost("comida/iniciar")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<ChoferRutaDto> StartLunch(LunchRequest request, CancellationToken ct) =>
        shifts.StartLunchAsync(request, ct);

    /// <summary>"Regresé de comer": the pending paradas are timed again from that moment.</summary>
    [HttpPost("comida/terminar")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<ChoferRutaDto> EndLunch(LunchRequest request, CancellationToken ct) =>
        shifts.EndLunchAsync(request, ct);

    /// <summary>
    /// The photo of one point of the checklist of the start (Inicio) or the end (Fin) of the shift, after "Iniciar turno"
    /// or "Cerrar turno". Office sees it in Evidencias y caja › Checklist and in Unidades.
    /// </summary>
    [HttpPost("turno/checklist/foto")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    [RequestSizeLimit(CleanCom.Application.Checklist.ShiftChecklistService.MaxPhotoBytes + 64 * 1024)]
    public async Task<ChoferRutaDto> ChecklistPhoto([FromForm] ChecklistPhotoUpload form, CancellationToken ct)
    {
        if (form.File is null)
        {
            throw new CleanCom.Domain.Common.DomainException("Falta la foto del checklist.");
        }
        await using var content = form.File.OpenReadStream();
        return await shifts.ChecklistPhotoAsync(
            new CleanCom.Application.Checklist.ChecklistPhotoRequest(form.Moment, form.ItemId, form.LocalId, form.At), content, form.File.Length, ct);
    }

    /// <summary>Optional photo of the dashboard at the start (Inicio) or end (Fin) of the shift; kept in Unidades.</summary>
    [HttpPost("turno/foto")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    [RequestSizeLimit(ChoferShiftService.MaxPhotoBytes + 64 * 1024)]
    public async Task<ChoferRutaDto> DashboardPhoto([FromForm] DashboardPhotoUpload form, CancellationToken ct)
    {
        if (form.File is null)
        {
            throw new CleanCom.Domain.Common.DomainException("Falta la foto del tablero.");
        }
        await using var content = form.File.OpenReadStream();
        return await shifts.DashboardPhotoAsync(new DashboardPhotoRequest(form.Moment, form.LocalId, form.At), content, form.File.Length, ct);
    }

    /// <summary>A falla of the unidad of the day, with gravedad and an optional photo; it stays open in Unidades.</summary>
    [HttpPost("fallas")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    [RequestSizeLimit(ChoferShiftService.MaxPhotoBytes + 64 * 1024)]
    public async Task<ChoferRutaDto> ReportFailure([FromForm] FailureUpload form, CancellationToken ct)
    {
        var request = new ReportFailureRequest(form.Description ?? "", form.Severity, form.LocalId, form.At);
        if (form.File is null)
        {
            return await shifts.ReportFailureAsync(request, null, 0, ct);
        }
        await using var content = form.File.OpenReadStream();
        return await shifts.ReportFailureAsync(request, content, form.File.Length, ct);
    }

    /// <summary>
    /// Vista del chofer (office, read only): what the chofer of a ruta sees on a day (yyyy-MM-dd; today when empty),
    /// with the same paradas, order and times as the app, and their last position.
    /// </summary>
    [HttpGet("vista")]
    [RequireScreen(Screens.VistaDelChofer, AccessLevel.View)]
    public Task<ChoferPreviewDto> Preview([FromQuery(Name = "ruta")] int rutaId, [FromQuery(Name = "fecha")] DateOnly? date, CancellationToken ct) =>
        preview.GetAsync(rutaId, date, ct);

    /// <summary>
    /// GPS readings of the phone during the shift (every 30 to 60 s; the ones kept without signal go together). The
    /// last one goes to the office's live map and some to the recorrido. Without a ruta today they are not saved.
    /// </summary>
    [HttpPost("ubicacion")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<LocationResultDto> RecordLocation(ChoferLocationsRequest request, CancellationToken ct) =>
        locations.RecordAsync(request, ct);

    /// <summary>
    /// Paradas of the chofer's ruta on a day (yyyy-MM-dd; today in Mexico City when empty): the ruta the office assigned
    /// that day, or the usual ruta. Same order and estimated times as the Rutas screen.
    /// </summary>
    [HttpGet("ruta")]
    [RequireScreen(Screens.AppChofer, AccessLevel.View)]
    public Task<ChoferRutaDto> Ruta([FromQuery(Name = "fecha")] DateOnly? date, CancellationToken ct) =>
        service.RutaAsync(date, ct);

    /// <summary>"En camino" to a parada of today's ruta: in the assigned order and one at a time.</summary>
    [HttpPost("paradas/{id:int}/en-camino")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<ChoferRutaDto> EnCamino(int id, ChoferLocationRequest request, CancellationToken ct) =>
        service.EnCaminoAsync(id, request, ct);

    /// <summary>
    /// "Llegué": real arrival time. Farther than Gps.ToleranciaMetros answers 409 until the chofer confirms
    /// (confirmOutsideRadius); the office sees it marked.
    /// </summary>
    [HttpPost("paradas/{id:int}/llegue")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<ChoferRutaDto> Arrive(int id, ArriveRequest request, CancellationToken ct) =>
        service.ArriveAsync(id, request, ct);

    /// <summary>
    /// Photo of a visit (JPG, PNG or WebP, up to 8 MB), saved on the server's disk. Same localId twice returns the first one.
    /// </summary>
    [HttpPost("evidencias")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    [RequestSizeLimit(ChoferVisitService.MaxPhotoBytes + 64 * 1024)]
    public async Task<EvidenceDto> UploadPhoto([FromForm] PhotoUpload form, CancellationToken ct)
    {
        await using var content = form.File.OpenReadStream();
        return await visits.UploadPhotoAsync(form.ParadaId, content, form.File.ContentType, form.File.Length, form.LocalId,
            form.Lat, form.Lng, form.TakenAt, ct);
    }

    /// <summary>Motivos for "no realizada".</summary>
    [HttpGet("motivos")]
    [RequireScreen(Screens.AppChofer, AccessLevel.View)]
    public Task<IReadOnlyList<ChoferReasonDto>> Reasons(CancellationToken ct) =>
        visits.ReasonsAsync(ct);

    /// <summary>The invitado's signature as strokes; the API draws it.</summary>
    [HttpPost("evidencias/firma")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<EvidenceDto> Sign(SignatureRequest request, CancellationToken ct) =>
        visits.SignAsync(request, ct);

    /// <summary>Cerrar visita: recolección → Recolectado, entrega → Entregado. Photo first when Visita.FotoObligatoria.</summary>
    [HttpPost("paradas/{id:int}/cerrar")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<ChoferRutaDto> Close(int id, CloseVisitRequest request, CancellationToken ct) =>
        visits.CloseAsync(id, request, ct);

    /// <summary>No realizada: motivo and photo; the pedido is rescheduled to the next day with cupo.</summary>
    [HttpPost("paradas/{id:int}/no-realizada")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<ChoferRutaDto> NotDone(int id, NotDoneRequest request, CancellationToken ct) =>
        visits.NotDoneAsync(id, request, ct);

    /// <summary>
    /// Entrega en sucursal: the chofer left a pedido they have at a sucursal, or took from one a pedido they deliver
    /// (Kind). Photos first when Sucursal.FotoObligatoria. It goes to the pedido's history.
    /// </summary>
    [HttpPost("sucursal")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    public Task<ChoferRutaDto> HandOff(SucursalHandoffRequest request, CancellationToken ct) =>
        sucursal.HandOffAsync(request, ct);

    /// <summary>
    /// Photo of how a pedido is handed over at a sucursal (JPG, PNG or WebP, up to 8 MB), before "Entregar" or
    /// "Recibir". Same localId twice returns the first one.
    /// </summary>
    [HttpPost("sucursal/fotos")]
    [RequireScreen(Screens.AppChofer, AccessLevel.Edit)]
    [RequestSizeLimit(SucursalHandoffService.MaxPhotoBytes + 64 * 1024)]
    public async Task<SucursalPhotoDto> HandOffPhoto([FromForm] SucursalPhotoUpload form, CancellationToken ct)
    {
        await using var content = form.File.OpenReadStream();
        return await sucursal.UploadPhotoAsync(form.PedidoId, form.Kind, content, form.File.Length, form.LocalId,
            form.Lat, form.Lng, form.TakenAt, ct);
    }
}

/// <summary>Multipart form of a falla of the unidad; the photo is optional.</summary>
public class FailureUpload
{
    public string? Description { get; set; }
    public CleanCom.Domain.Fleet.FailureSeverity Severity { get; set; }
    public IFormFile? File { get; set; }
    public string? LocalId { get; set; }
    public DateTimeOffset? At { get; set; }
}

/// <summary>Multipart form of a photo.</summary>
public class PhotoUpload
{
    public int ParadaId { get; set; }
    public IFormFile File { get; set; } = null!;
    public string? LocalId { get; set; }
    public double? Lat { get; set; }
    public double? Lng { get; set; }
    public DateTimeOffset? TakenAt { get; set; }
}

public class DashboardPhotoUpload
{
    public ShiftMoment Moment { get; set; }
    public IFormFile? File { get; set; }
    public string? LocalId { get; set; }
    public DateTimeOffset? At { get; set; }
}

public class ChecklistPhotoUpload
{
    public ShiftMoment Moment { get; set; }
    public int ItemId { get; set; }
    public IFormFile? File { get; set; }
    public string? LocalId { get; set; }
    public DateTimeOffset? At { get; set; }
}

/// <summary>Multipart form of a photo of a handoff at a sucursal.</summary>
public class SucursalPhotoUpload
{
    public int PedidoId { get; set; }
    public HandoffKind Kind { get; set; }
    public IFormFile File { get; set; } = null!;
    public string? LocalId { get; set; }
    public double? Lat { get; set; }
    public double? Lng { get; set; }
    public DateTimeOffset? TakenAt { get; set; }
}
