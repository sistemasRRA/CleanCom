using CleanCom.Api.Common;
using CleanCom.Application.Checklist;
using CleanCom.Domain.Access;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

/// <summary>
/// The checklist of the chofer's shift (docs/03-reglas-de-negocio.md, Checklist del turno): its points (Operación ›
/// Checklist del chofer) and what each shift answered (Evidencias y caja › Checklist, Unidades).
/// </summary>
[ApiController]
[Tags("Checklist del chofer")]
public class ChecklistController(ChecklistItemService items, ShiftChecklistService checklists) : ControllerBase
{
    /// <summary>The points of the checklist, active and inactive, in order.</summary>
    [HttpGet("checklist-chofer")]
    [RequireScreen(Screens.Operacion, AccessLevel.View)]
    public Task<IReadOnlyList<ChecklistItemDto>> List(CancellationToken ct) => items.ListAsync(activeOnly: false, ct);

    [HttpPost("checklist-chofer")]
    [RequireScreen(Screens.Operacion, AccessLevel.Edit)]
    [ProducesResponseType<ChecklistItemDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SaveChecklistItemRequest request, CancellationToken ct)
    {
        var item = await items.SaveAsync(null, request, ct);
        return Created($"/checklist-chofer/{item.Id}", item);
    }

    /// <summary>Changes a point; Active false takes it out of the checklist (the shifts that answered it keep it).</summary>
    [HttpPut("checklist-chofer/{id:int}")]
    [RequireScreen(Screens.Operacion, AccessLevel.Edit)]
    public Task<ChecklistItemDto> Update(int id, SaveChecklistItemRequest request, CancellationToken ct) => items.SaveAsync(id, request, ct);

    /// <summary>The checklists of the start and the end of every shift of a day (yyyy-MM-dd, today when empty).</summary>
    [HttpGet("checklist/turnos")]
    [RequireScreen(Screens.EvidenciasYCaja, AccessLevel.View)]
    public Task<ShiftChecklistsDto> Day([FromQuery(Name = "fecha")] DateOnly? fecha, CancellationToken ct) => checklists.DayAsync(fecha, ct);

    /// <summary>The checklists of a unidad's shifts in the last days (30 when empty, up to 92), newest first.</summary>
    [HttpGet("unidades/{id:int}/checklists")]
    [RequireScreen(Screens.Unidades, AccessLevel.View)]
    public Task<IReadOnlyList<ShiftChecklistDto>> ForUnidad(int id, [FromQuery(Name = "dias")] int? dias, CancellationToken ct) =>
        checklists.ForUnidadAsync(id, dias ?? 30, ct);

    /// <summary>The photo of a checklist answer.</summary>
    [HttpGet("checklist/fotos/{id:int}")]
    [Authorize(Policies.SeesChecklists)]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
    {
        var (content, type) = await checklists.OpenPhotoAsync(id, ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'";
        Response.Headers.CacheControl = "private, max-age=86400";
        return File(content, type);
    }
}
