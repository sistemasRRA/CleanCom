using CleanCom.Api.Common;
using CleanCom.Application.Access;
using CleanCom.Application.Common;
using CleanCom.Domain.Access;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CleanCom.Api.Controllers;

/// <summary>Sign in and out, token refresh and current user data.</summary>
[ApiController]
[Route("auth")]
[Tags("Sesión")]
public class AuthController(IAuthService service, IPasswordResetService passwordResets) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public Task<SessionDto> Login(LoginRequest request, CancellationToken ct) =>
        service.LoginAsync(request, ct);

    /// <summary>
    /// Invitado app: sends a sign-in code to the cell phone (WhatsApp; SMS as backup). One every
    /// Acceso.CodigoReenvioSegundos and Acceso.CodigosPorHora per hour; limited per IP too.
    /// </summary>
    [HttpPost("codigo")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimits.AccessCodes)]
    public Task<CodeSentDto> SendCode(SendCodeRequest request, CancellationToken ct) =>
        service.SendCodeAsync(request, ct);

    /// <summary>
    /// Invitado app: checks the code (Acceso.CodigoIntentos attempts, valid Acceso.CodigoMinutos) and opens the
    /// session. A phone already in the CRM links to that invitado; a new one is created.
    /// </summary>
    [HttpPost("verificar")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimits.AccessCodes)]
    public Task<InvitadoSessionDto> VerifyCode(VerifyCodeRequest request, CancellationToken ct) =>
        service.VerifyCodeAsync(request, ct);

    /// <summary>
    /// Invitado app: signs in again with the phone and the 4-digit PIN, without a code. A wrong PIN counts toward
    /// Acceso.PinIntentos; out of attempts the PIN is blocked until a code signs in (POST /auth/verificar). An unknown
    /// phone and a phone without PIN get the same answer as a wrong PIN.
    /// </summary>
    [HttpPost("pin")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimits.AccessCodes)]
    public Task<SessionDto> PinLogin(PinLoginRequest request, CancellationToken ct) =>
        service.PinLoginAsync(request, ct);

    /// <summary>Invitado app: whether I already created my PIN.</summary>
    [HttpGet("pin")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public Task<PinStatusDto> PinStatus(CancellationToken ct) =>
        service.GetPinStatusAsync(UserId(), ct);

    /// <summary>
    /// Invitado app: creates my PIN (after the code), or changes it giving the current one. Four digits, not all the same
    /// nor a run like 1234.
    /// </summary>
    [HttpPut("pin")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    public Task<PinStatusDto> SavePin(SavePinRequest request, CancellationToken ct) =>
        service.SavePinAsync(UserId(), request, ct);

    /// <summary>Invitado app: confirms my PIN before the app keeps it for the fingerprint or Face ID sign-in.</summary>
    [HttpPost("pin/comprobar")]
    [RequireScreen(Screens.AppInvitado, AccessLevel.View)]
    [EnableRateLimiting(RateLimits.AccessCodes)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CheckPin(CheckPinRequest request, CancellationToken ct)
    {
        await service.CheckPinAsync(UserId(), request, ct);
        return NoContent();
    }

    [HttpPost("renovar")]
    [AllowAnonymous]
    public Task<SessionDto> Refresh(RefreshSessionRequest request, CancellationToken ct) =>
        service.RefreshAsync(request, ct);

    [HttpPost("cerrar")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshSessionRequest request, CancellationToken ct)
    {
        await service.LogoutAsync(request, ct);
        return NoContent();
    }

    /// <summary>
    /// Office: "¿Olvidaste tu contraseña?". Sends a link by email to the user with that user name or email; always 204, so
    /// nobody learns which users exist. Acceso.RestablecerPorHora links per user and hour; limited per IP too.
    /// </summary>
    [HttpPost("olvide-contrasena")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimits.PasswordResets)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        await passwordResets.RequestAsync(request, ct);
        return NoContent();
    }

    /// <summary>Office: the new password with the email link (valid Acceso.RestablecerMinutos, used once). Closes every session.</summary>
    [HttpPost("restablecer-contrasena")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimits.PasswordResets)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(ResetForgottenPasswordRequest request, CancellationToken ct)
    {
        await passwordResets.ResetAsync(request, ct);
        return NoContent();
    }

    /// <summary>Available even while the initial password has not been changed.</summary>
    [HttpPost("cambiar-contrasena")]
    [Authorize(Policies.SignedIn)]
    public Task<SessionDto> ChangePassword(ChangePasswordRequest request, CancellationToken ct) =>
        service.ChangePasswordAsync(UserId(), request, ct);

    /// <summary>Available even while the initial password has not been changed.</summary>
    [HttpGet("yo")]
    [Authorize(Policies.SignedIn)]
    public Task<SessionUserDto> Me(CancellationToken ct) =>
        service.GetUserAsync(UserId(), ct);

    private int UserId() =>
        User.GetUserId() ?? throw new UnauthorizedException("La sesión no es válida.");
}
