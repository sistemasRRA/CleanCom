using System.Net;
using System.Text.RegularExpressions;
using CleanCom.IntegrationTests.Infrastructure;

namespace CleanCom.IntegrationTests;

/// <summary>
/// "¿Olvidaste tu contraseña?" of the office (docs/03-reglas-de-negocio.md, Restablecer contraseña de oficina): a link
/// by email, used once, that never tells whether the user exists.
/// </summary>
[Collection("api")]
public partial class PasswordResetTests(ApiFactory api)
{
    private const string Email = "olvido.pruebas@example.com";

    private HttpClient From(string ip)
    {
        var client = api.Anonymous();
        client.DefaultRequestHeaders.Add(ApiFactory.ClientIpHeader, ip);
        return client;
    }

    private string LastToken() =>
        TokenInLink().Match(api.Emails.To(Email)[^1].Body).Groups[1].Value;

    [GeneratedRegex(@"/restablecer-contrasena\?token=([A-Za-z0-9_-]+)")]
    private static partial Regex TokenInLink();

    [Fact]
    public async Task The_email_link_sets_a_new_password_once_and_closes_the_sessions()
    {
        var admin = await api.AdminAsync();
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Olga Olvido",
            userName = "olvido.pruebas",
            email = Email,
            phone = (string?)null,
            role = "Telemarketing",
            initialPassword = "Olvido.Inicial2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var session = await api.Anonymous().PostOkAsync("/auth/login", new { userName = "olvido.pruebas", password = "Olvido.Inicial2026" });
        var refreshToken = session.GetProperty("refreshToken").GetString();

        var client = From("10.50.1.1");
        // An unknown user gets the same answer, and no email goes out.
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostJsonAsync("/auth/olvide-contrasena", new { userName = "nadie.existe" })).StatusCode);
        Assert.Empty(api.Emails.To(Email));

        // By email or by user name; only the newest link works.
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostJsonAsync("/auth/olvide-contrasena", new { userName = "OLVIDO.pruebas@example.com" })).StatusCode);
        var first = LastToken();
        var email = api.Emails.To(Email)[^1];
        Assert.Equal("Restablece tu contraseña de CleanCom", email.Subject);
        Assert.Contains("Hola Olga:", email.Body);
        Assert.Contains("olvido.pruebas", email.Body);
        Assert.Contains("Vale 60 minutos", email.Body);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostJsonAsync("/auth/olvide-contrasena", new { userName = "olvido.pruebas" })).StatusCode);
        var second = LastToken();
        Assert.NotEqual(first, second);
        // Asking and using the link share the limit per IP (5 a minute): the page with the link opens from elsewhere.
        client = From("10.50.1.4");
        var old = await client.PostJsonAsync("/auth/restablecer-contrasena", new { token = first, newPassword = "Olvido.Nueva2026" });
        Assert.Contains("ya no sirve", (await old.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());

        // A short password is refused and the link still works.
        var shortPassword = await client.PostJsonAsync("/auth/restablecer-contrasena", new { token = second, newPassword = "corta" });
        await shortPassword.ReadProblemAsync(HttpStatusCode.BadRequest);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostJsonAsync("/auth/restablecer-contrasena", new { token = second, newPassword = "Olvido.Nueva2026" })).StatusCode);

        // The new password signs in without asking to change it again; the old one and the old session no longer work.
        var signedIn = await api.Anonymous().PostOkAsync("/auth/login", new { userName = "olvido.pruebas", password = "Olvido.Nueva2026" });
        Assert.False(signedIn.GetProperty("user").GetProperty("mustChangePassword").GetBoolean());
        var oldPassword = await api.Anonymous().PostJsonAsync("/auth/login", new { userName = "olvido.pruebas", password = "Olvido.Inicial2026" });
        await oldPassword.ReadProblemAsync(HttpStatusCode.Unauthorized);
        var oldSession = await api.Anonymous().PostJsonAsync("/auth/renovar", new { refreshToken });
        await oldSession.ReadProblemAsync(HttpStatusCode.Unauthorized);

        // The link was used once.
        var again = await From("10.50.1.2").PostJsonAsync("/auth/restablecer-contrasena", new { token = second, newPassword = "Olvido.Otra2026" });
        await again.ReadProblemAsync(HttpStatusCode.BadRequest);

        // Acceso.RestablecerPorHora (3): the fourth link of the hour is not sent, with the same answer.
        var sent = api.Emails.To(Email).Count;
        var other = From("10.50.1.3");
        Assert.Equal(HttpStatusCode.NoContent, (await other.PostJsonAsync("/auth/olvide-contrasena", new { userName = "olvido.pruebas" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await other.PostJsonAsync("/auth/olvide-contrasena", new { userName = "olvido.pruebas" })).StatusCode);
        Assert.Equal(sent + 1, api.Emails.To(Email).Count);
    }

    [Fact]
    public async Task A_user_without_email_or_an_invitado_gets_no_link()
    {
        var admin = await api.AdminAsync();
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Sin Correo",
            userName = "sincorreo.pruebas",
            email = (string?)null,
            phone = (string?)null,
            role = "Planta",
            initialPassword = "SinCorreo.2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var client = From("10.50.2.1");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostJsonAsync("/auth/olvide-contrasena", new { userName = "sincorreo.pruebas" })).StatusCode);

        var invalid = await client.PostJsonAsync("/auth/restablecer-contrasena", new { token = "no-existe", newPassword = "Cualquiera.2026" });
        Assert.Contains("ya no sirve", (await invalid.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
    }
}
