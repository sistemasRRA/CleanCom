namespace CleanCom.Application.Access;

public interface IAuthService
{
    Task<SessionDto> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<SessionDto> RefreshAsync(RefreshSessionRequest request, CancellationToken ct);
    Task LogoutAsync(RefreshSessionRequest request, CancellationToken ct);
    Task<SessionDto> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct);
    Task<SessionUserDto> GetUserAsync(int userId, CancellationToken ct);

    /// <summary>Invitado app: sends a sign-in code to the phone (WhatsApp; SMS as backup).</summary>
    Task<CodeSentDto> SendCodeAsync(SendCodeRequest request, CancellationToken ct);

    /// <summary>
    /// Invitado app: checks the code and opens a session. The phone links to its invitado in the CRM, or a new one is
    /// created; the invitado gets a user with the Invitado role the first time.
    /// </summary>
    Task<InvitadoSessionDto> VerifyCodeAsync(VerifyCodeRequest request, CancellationToken ct);

    /// <summary>Invitado app: signs in again with the phone and the PIN (Acceso.PinIntentos before it blocks).</summary>
    Task<SessionDto> PinLoginAsync(PinLoginRequest request, CancellationToken ct);

    Task<PinStatusDto> GetPinStatusAsync(int userId, CancellationToken ct);

    /// <summary>Creates the PIN, or changes it giving the current one.</summary>
    Task<PinStatusDto> SavePinAsync(int userId, SavePinRequest request, CancellationToken ct);

    /// <summary>Confirms the PIN, before the app keeps it for the fingerprint or Face ID sign-in.</summary>
    Task CheckPinAsync(int userId, CheckPinRequest request, CancellationToken ct);
}
