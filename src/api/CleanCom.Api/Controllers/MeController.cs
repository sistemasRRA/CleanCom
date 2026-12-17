using CleanCom.Api.Common;
using CleanCom.Application.Agenda;
using CleanCom.Application.Avisos;
using CleanCom.Application.Invitados;
using CleanCom.Application.Legal;
using CleanCom.Application.Promociones;
using CleanCom.Domain.Access;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

/// <summary>
/// The signed-in invitado's own data and addresses (app del invitado). Each endpoint only reaches the invitado
/// linked to the session.
/// </summary>
[ApiController]
[Route("yo")]
[Tags("App del invitado")]
public class MeController(MeService service, InvitadoAgendaService agenda, LegalService legal, AccountDeletionService deletion) : ControllerBase
{
    /// <summary>
    /// Registers this device's Expo push token so the notices of my pedidos arrive by push instead of WhatsApp. Sent on
    /// every start of the app; a token that was another invitado's moves to me.
    /// </summary>
    [HttpPost("dispositivos")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RegisterDevice(RegisterDeviceRequest request, CancellationToken ct)
    {
        await agenda.RegisterDeviceAsync(request, ct);
        return NoContent();
    }

    /// <summary>Signing out: this device stops receiving my notices. An unknown token is ignored.</summary>
    [HttpPost("dispositivos/quitar")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveDevice(RemoveDeviceRequest request, CancellationToken ct)
    {
        await agenda.RemoveDeviceAsync(request, ct);
        return NoContent();
    }

    /// <summary>My sellos and cupones with their code and expiry (Mis beneficios), newest first.</summary>
    [HttpGet("beneficios")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public async Task<IReadOnlyList<BeneficioDto>> Beneficios(CancellationToken ct) =>
        await agenda.BeneficiosAsync(ct);

    /// <summary>
    /// The aviso de privacidad and términos y condiciones I still have to accept (empty when none): the app shows them
    /// before anything else when a version that asks again is published.
    /// </summary>
    [HttpGet("legal")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public Task<IReadOnlyList<LegalDocumentDto>> PendingLegal(CancellationToken ct) => legal.PendingAsync(ct);

    /// <summary>I accept these versions (the current ones); returns what is still pending.</summary>
    [HttpPost("legal/aceptar")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public Task<IReadOnlyList<LegalDocumentDto>> AcceptLegal(AcceptLegalRequest request, CancellationToken ct) => legal.AcceptAsync(request, ct);

    /// <summary>
    /// Eliminar mi cuenta: my name, phones, email, addresses and PIN are anonymized and I cannot sign in again. Not while
    /// a pedido is in progress. Pedidos and tickets stay without my data.
    /// </summary>
    [HttpPost("eliminar-cuenta")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAccount(CancellationToken ct)
    {
        await deletion.DeleteMineAsync(ct);
        return NoContent();
    }

    [HttpGet]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public Task<MeDto> Get(CancellationToken ct) => service.GetAsync(ct);

    /// <summary>Name, email, other phone, "¿cómo nos conociste?" and WhatsApp notices. The phone does not change.</summary>
    [HttpPut]
    [RequireScreen(Screens.AppInvitado, AccessLevel.Edit)]
    public Task<MeDto> Update(UpdateMeRequest request, CancellationToken ct) => service.UpdateAsync(request, ct);

    [HttpGet("direcciones")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public async Task<IReadOnlyList<AddressDto>> Addresses(CancellationToken ct) => (await service.GetAsync(ct)).Addresses;

    /// <summary>The zona is located from the address (polygon, postal code and colonia).</summary>
    [HttpPost("direcciones")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.Edit)]
    public Task<MeDto> AddAddress(SaveAddressRequest request, CancellationToken ct) => service.AddAddressAsync(request, ct);

    [HttpPut("direcciones/{addressId:int}")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.Edit)]
    public Task<MeDto> UpdateAddress(int addressId, SaveAddressRequest request, CancellationToken ct) =>
        service.UpdateAddressAsync(addressId, request, ct);

    /// <summary>Baja lógica of an address.</summary>
    [HttpDelete("direcciones/{addressId:int}")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.Edit)]
    public Task<MeDto> DeactivateAddress(int addressId, CancellationToken ct) => service.DeactivateAddressAsync(addressId, ct);

    /// <summary>"Mis pedidos": the invitado's pedidos, newest first. To ask for a service: POST /agenda/disponibilidad and /agenda/agendar.</summary>
    [HttpGet("pedidos")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public Task<IReadOnlyList<MyPedidoDto>> Pedidos(CancellationToken ct) => agenda.PedidosAsync(ct);

    /// <summary>Seguimiento: the etapas with their time and today's visit. Only the invitado's own pedidos.</summary>
    [HttpGet("pedidos/{id:int}/seguimiento")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public Task<MySeguimientoDto> Seguimiento(int id, CancellationToken ct) => agenda.SeguimientoAsync(id, ct);

    /// <summary>
    /// The photo of the chofer going to the invitado, while the seguimiento shows them (the version in the query only
    /// changes the URL). 404 without photo or when the chofer is not on the way.
    /// </summary>
    [HttpGet("pedidos/{id:int}/chofer/foto")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChoferPhoto(int id, CancellationToken ct)
    {
        if (await agenda.ChoferPhotoAsync(id, ct) is not { } photo)
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "private, max-age=86400";
        return File(photo.Content, photo.ContentType);
    }

    /// <summary>
    /// Days the recolección can move to: from tomorrow before Agenda.CorteCambioDia (12:00), from two days later after
    /// it; visit days of the zona with cupo, without the current one.
    /// </summary>
    [HttpGet("pedidos/{id:int}/cambiar-dia")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public Task<AvailabilityDto> DayChangeOptions(int id, CancellationToken ct) => agenda.DayChangeOptionsAsync(id, ct);

    /// <summary>Moves the recolección; when the day filled up meanwhile, answers Scheduled false with the next one.</summary>
    [HttpPost("pedidos/{id:int}/cambiar-dia")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.Edit)]
    public Task<EntregaResultDto> ChangeDay(int id, ChangeDayRequest request, CancellationToken ct) => agenda.ChangeDayAsync(id, request, ct);

    /// <summary>Cancels up to Agenda.CorteCancelacion (13:00) of the day before the recolección; afterwards only the office.</summary>
    [HttpPost("pedidos/{id:int}/cancelar")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.Edit)]
    public Task<MySeguimientoDto> Cancel(int id, CancelPedidoRequest request, CancellationToken ct) => agenda.CancelAsync(id, request, ct);
}
