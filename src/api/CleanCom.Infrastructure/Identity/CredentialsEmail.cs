using CleanCom.Application.Access;
using CleanCom.Application.Common;
using CleanCom.Domain.Access;

namespace CleanCom.Infrastructure.Identity;

/// <summary>
/// The email with the user name and the temporary password (docs/03-reglas-de-negocio.md, Acceso de oficina): when the
/// office creates a user with an email, or assigns a temporary password to one. The user changes it on the first
/// sign-in. A chofer is told to use the chofer app; the others, the office web.
/// </summary>
public static class CredentialsEmail
{
    /// <param name="created">A new user; otherwise a temporary password assigned by the office.</param>
    /// <param name="url">The office web (IOfficeWeb); null when it is not configured.</param>
    public static EmailMessage Message(User user, string role, string password, bool created, string? url)
    {
        var firstName = user.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? user.UserName;
        var chofer = role == Roles.Chofer;
        var where = chofer
            ? "en la app CleanCom Chofer"
            : string.IsNullOrEmpty(url) ? "en la web de oficina de CleanCom" : $"en la web de oficina de CleanCom: {url}";
        var opening = created
            ? $"Se creó tu usuario de CleanCom. Entra {where} con estos datos:"
            : $"Oficina te asignó una contraseña temporal. Entra {where} con estos datos:";
        var forgot = chofer
            ? "Si olvidas tu contraseña, pide a oficina una nueva."
            : "Si olvidas tu contraseña, en la pantalla de acceso usa \"¿Olvidaste tu contraseña?\".";
        return new EmailMessage(
            [user.Email!],
            created ? "Tu usuario de CleanCom" : "Tu contraseña temporal de CleanCom",
            $"""
            Hola {firstName}:

            {opening}

            Usuario: {user.UserName}
            Contraseña temporal: {password}

            Al entrar te pedirá cambiarla por una tuya; la temporal deja de servir.
            {forgot}

            Si no esperabas este correo, avisa a oficina.
            """,
            !chofer && !string.IsNullOrEmpty(url) ? new EmailAction("Entrar a CleanCom", url) : null);
    }

    /// <summary>What the office reads after creating the user or assigning the password.</summary>
    public static CredentialsEmailDto Result(User user, EmailSendResult? result) => result switch
    {
        null => new CredentialsEmailDto(false, "No tiene correo: compártele su usuario y contraseña."),
        { Sent: true } => new CredentialsEmailDto(true, $"Le enviamos su usuario y contraseña a {user.Email}."),
        _ => new CredentialsEmailDto(false, $"No se pudo enviar el correo a {user.Email} ({result.Detail?.TrimEnd('.')}): compártele su usuario y contraseña."),
    };
}
