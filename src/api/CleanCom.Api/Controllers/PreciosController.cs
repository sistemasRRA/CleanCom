using CleanCom.Api.Common;
using CleanCom.Application.Precios;
using CleanCom.Domain.Access;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

/// <summary>Precios and the quote of Responder rápido and the invitado app (docs/pantallas/oficina/precios.md).</summary>
[ApiController]
[Tags("Precios")]
public class PreciosController(PrecioService precios, LlegamosService llegamos) : ControllerBase
{
    /// <summary>The price list by línea de servicio, the note of each quote and, for the office, the promotions for the quote.</summary>
    [HttpGet("precios")]
    [Authorize(Policy = Policies.SeesPrecios)]
    public Task<PreciosDto> List(CancellationToken ct) => precios.ListAsync(User.IsInRole(Roles.Invitado), ct);

    /// <summary>Saves the whole list in this order; a garment or group left out is given de baja.</summary>
    [HttpPut("precios")]
    [RequireScreen(Screens.Precios, AccessLevel.Edit)]
    public Task<PreciosDto> Save(SavePreciosRequest request, CancellationToken ct) => precios.SaveAsync(request, ct);

    /// <summary>"Regresar a la lista original".</summary>
    [HttpPost("precios/restaurar")]
    [RequireScreen(Screens.Precios, AccessLevel.Edit)]
    public Task<PreciosDto> Restore(CancellationToken ct) => precios.RestoreAsync(ct);

    /// <summary>
    /// The quote with its WhatsApp text. The office may choose a promotion or a discount by hand; the invitado app
    /// quotes without discounts.
    /// </summary>
    [HttpPost("precios/cotizar")]
    [Authorize(Policy = Policies.SeesPrecios)]
    public Task<CotizacionDto> Quote(CotizarRequest request, CancellationToken ct) =>
        precios.QuoteAsync(request, User.IsInRole(Roles.Invitado), ct);

    /// <summary>"¿Llegamos?": whether CleanCom reaches a CP or colonia, when it comes by and the answer to paste.</summary>
    [HttpGet("responder/llegamos")]
    [RequireScreen(Screens.ResponderRapido, AccessLevel.View)]
    public Task<LlegamosDto> Llegamos([FromQuery(Name = "q")] string? query, CancellationToken ct) => llegamos.FindAsync(query, ct);
}
