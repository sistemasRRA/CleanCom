using CleanCom.Api.Common;
using CleanCom.Application.Catalogs;
using CleanCom.Domain.Access;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

/// <summary>Operación › Formas de pago (docs/03-reglas-de-negocio.md, Cobro).</summary>
[ApiController]
[Route("formas-pago")]
[Tags("Formas de pago")]
[Authorize]
public class FormasPagoController(FormaPagoService service) : ControllerBase
{
    /// <summary>
    /// In their order. The screens that capture a payment (cerrar turno, corte de caja, promociones) ask only the active
    /// ones (<c>activas=true</c>); Operación and the filters ask all.
    /// </summary>
    [HttpGet]
    public Task<IReadOnlyList<FormaPagoDto>> List([FromQuery(Name = "activas")] bool activas, CancellationToken ct) =>
        service.ListAsync(activas, ct);

    [HttpPost]
    [RequireScreen(Screens.Operacion, AccessLevel.Edit)]
    [ProducesResponseType<FormaPagoDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SaveFormaPagoRequest request, CancellationToken ct)
    {
        var forma = await service.SaveAsync(null, request, ct);
        return Created($"/formas-pago/{forma.Id}", forma);
    }

    /// <summary>Changes a forma de pago; Active false takes it out of the lists (what was recorded keeps it).</summary>
    [HttpPut("{id:int}")]
    [RequireScreen(Screens.Operacion, AccessLevel.Edit)]
    public Task<FormaPagoDto> Update(int id, SaveFormaPagoRequest request, CancellationToken ct) => service.SaveAsync(id, request, ct);
}
