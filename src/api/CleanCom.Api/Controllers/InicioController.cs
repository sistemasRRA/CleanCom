using CleanCom.Api.Common;
using CleanCom.Application.Access;
using CleanCom.Application.Avisos;
using CleanCom.Application.Inicio;
using CleanCom.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

/// <summary>The office home: "Tu día", with only the blocks of the screens the user's role can see.</summary>
[ApiController]
[Route("inicio")]
[Tags("Inicio")]
public class InicioController(InicioService service, IPermissionStore permissions, IAuthorizationService authorization) : ControllerBase
{
    /// <summary>
    /// Today's numbers: rutas (Panel del día or Rutas), cupo of today and the next 2 days (Agendar), notices of the bell
    /// not attended, "Llamar hoy" (CRM), unidades with pending items (Unidades) and pedidos in planta (Pedidos or Tickets
    /// en planta). A block the role cannot see comes as null.
    /// </summary>
    [HttpGet]
    public async Task<InicioDto> Get(CancellationToken ct)
    {
        var role = User.FindFirst(CleanComClaims.Role)?.Value;
        var granted = string.IsNullOrEmpty(role) ? [] : await permissions.GetAsync(role, ct);
        var invitados = (await authorization.AuthorizeAsync(User, Policies.SeesAvisosInvitados)).Succeeded;
        var flota = (await authorization.AuthorizeAsync(User, Policies.SeesAvisosFlota)).Succeeded;
        return await service.GetAsync(granted, invitados || flota ? new AvisosOficinaScope(invitados, flota) : null, ct);
    }
}
