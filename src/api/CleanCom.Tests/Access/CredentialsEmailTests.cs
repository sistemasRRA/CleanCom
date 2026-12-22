using CleanCom.Application.Common;
using CleanCom.Domain.Access;
using CleanCom.Infrastructure.Identity;

namespace CleanCom.Tests.Access;

/// <summary>
/// The user name and the temporary password by email (docs/03-reglas-de-negocio.md, Acceso de oficina): when the office
/// creates a user with an email or assigns a temporary password, and what the office reads afterwards.
/// </summary>
public class CredentialsEmailTests
{
    private static User Ana(string? email = "ana@example.com") =>
        new() { UserName = "ana.lopez", FullName = "Ana López Ruiz", Email = email };

    [Fact]
    public void A_new_office_user_gets_the_user_name_the_password_and_the_link_to_the_web()
    {
        var message = CredentialsEmail.Message(Ana(), Roles.Telemarketing, "Inicial.2026", created: true, "https://oficina.cleancom.mx/");

        Assert.Equal(["ana@example.com"], message.To);
        Assert.Equal("Tu usuario de CleanCom", message.Subject);
        Assert.Contains("Hola Ana:", message.Body);
        Assert.Contains("Usuario: ana.lopez", message.Body);
        Assert.Contains("Contraseña temporal: Inicial.2026", message.Body);
        Assert.Contains("https://oficina.cleancom.mx/", message.Body);
        Assert.Contains("¿Olvidaste tu contraseña?", message.Body);
        Assert.Equal(new EmailAction("Entrar a CleanCom", "https://oficina.cleancom.mx/"), message.Action);
    }

    [Fact]
    public void A_chofer_is_sent_to_the_app_and_a_reset_says_temporary_password()
    {
        var message = CredentialsEmail.Message(Ana(), Roles.Chofer, "Nueva.2026", created: false, "https://oficina.cleancom.mx/");

        Assert.Equal("Tu contraseña temporal de CleanCom", message.Subject);
        Assert.Contains("la app CleanCom Chofer", message.Body);
        Assert.Contains("pide a oficina una nueva", message.Body);
        Assert.DoesNotContain("oficina.cleancom.mx", message.Body);
        Assert.Null(message.Action);
    }

    [Fact]
    public void Without_the_web_address_there_is_no_button()
    {
        var message = CredentialsEmail.Message(Ana(), Roles.Gerencia, "Inicial.2026", created: true, null);
        Assert.Contains("en la web de oficina de CleanCom con estos datos", message.Body);
        Assert.Null(message.Action);
    }

    [Fact]
    public void The_office_reads_whether_it_went_out()
    {
        Assert.Equal(new(false, "No tiene correo: compártele su usuario y contraseña."), CredentialsEmail.Result(Ana(null), null));
        Assert.Equal(new(true, "Le enviamos su usuario y contraseña a ana@example.com."),
            CredentialsEmail.Result(Ana(), new EmailSendResult(true, null)));
        Assert.Equal(
            new(false, "No se pudo enviar el correo a ana@example.com (El servidor de correo no lo aceptó: buzón lleno): compártele su usuario y contraseña."),
            CredentialsEmail.Result(Ana(), new EmailSendResult(false, "El servidor de correo no lo aceptó: buzón lleno.")));
    }
}
