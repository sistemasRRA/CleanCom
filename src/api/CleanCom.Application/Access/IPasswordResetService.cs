namespace CleanCom.Application.Access;

/// <summary>
/// "¿Olvidaste tu contraseña?" of the office (docs/03-reglas-de-negocio.md, Restablecer contraseña de oficina): a
/// link by email, valid Acceso.RestablecerMinutos and used once.
/// </summary>
public interface IPasswordResetService
{
    /// <summary>
    /// Sends the link to the email of the active office user with that user name or email. The answer is the same
    /// when the user does not exist, has no email or already asked Acceso.RestablecerPorHora links in the last hour.
    /// </summary>
    Task RequestAsync(ForgotPasswordRequest request, CancellationToken ct);

    /// <summary>Sets the new password with the link's token, closes the link and every session of the user.</summary>
    Task ResetAsync(ResetForgottenPasswordRequest request, CancellationToken ct);
}
