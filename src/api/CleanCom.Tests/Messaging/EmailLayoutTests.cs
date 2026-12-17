using CleanCom.Application.Common;
using CleanCom.Infrastructure.Messaging;

namespace CleanCom.Tests.Messaging;

/// <summary>
/// The HTML version of the system's emails (docs/04-integraciones.md, Correo): the text as paragraphs, a button for the
/// main link, and the banner and contacts of the Correo.Pie* settings at the bottom.
/// </summary>
public class EmailLayoutTests
{
    private static readonly EmailFooter Footer = new("Recolección y entrega de tu ropa, impecable y a tiempo.", "Tintorería a domicilio", "56 1001 9101", "hola@cleancom.mx");

    /// <summary>Writes the HTML of an email to look at it in a browser: CLEANCOM_EMAIL_PREVIEW=C:/temp/correo.html.</summary>
    private static string Render(EmailMessage message, EmailFooter? footer = null)
    {
        var html = EmailLayout.Html(message, footer ?? Footer);
        if (Environment.GetEnvironmentVariable("CLEANCOM_EMAIL_PREVIEW") is { Length: > 0 } path)
        {
            File.WriteAllText(path.Replace(".html", $"-{message.Subject.Length}.html"), html.Replace($"cid:{EmailLayout.LogoId}", "data:image/png;base64," + Convert.ToBase64String(EmailLayout.Logo())));
        }
        return html;
    }

    [Fact]
    public void The_text_is_encoded_in_paragraphs_with_its_links()
    {
        var html = Render(new EmailMessage(["a@example.com"], "Checklist de inicio de turno: Ruta K <prueba>",
            "Ruta K · Prueba Chofer K: no ha iniciado su turno.\n\nDía: jue 17 dic\nHora del aviso: 9:48\n\nMás en https://oficina.cleancom.mx/evidencias?x=1&y=2"));

        Assert.Contains("Ruta K &lt;prueba&gt;", html);
        Assert.Contains("<p style=\"margin:0 0 16px;\">Día: jue 17 dic<br>Hora del aviso: 9:48</p>", html);
        Assert.Contains("<a href=\"https://oficina.cleancom.mx/evidencias?x=1&amp;y=2\"", html);
        Assert.Contains($"cid:{EmailLayout.LogoId}", html);
    }

    [Fact]
    public void The_main_link_becomes_a_button_and_stays_below_it_to_copy()
    {
        const string link = "https://oficina.cleancom.mx/restablecer-contrasena?token=abc_123";
        var html = Render(new EmailMessage(["a@example.com"], "Restablece tu contraseña de CleanCom",
            $"Hola Olga:\n\nAbre esta liga para crear una nueva:\n{link}\n\nSi no fuiste tú, ignora este correo.",
            new EmailAction("Crear contraseña nueva", link)));

        Assert.Contains(">Crear contraseña nueva</a>", html);
        Assert.Contains("<p style=\"margin:0 0 16px;\">Abre esta liga para crear una nueva:</p>", html);
        Assert.Contains("¿No funciona el botón?", html);
    }

    [Fact]
    public void The_footer_has_the_banner_and_contacts_and_leaves_out_the_empty_ones()
    {
        var html = Render(new EmailMessage(["a@example.com"], "Aviso", "Texto"));
        Assert.Contains("Recolección y entrega de tu ropa, impecable y a tiempo.", html);
        Assert.Contains("href=\"https://wa.me/525610019101\"", html);
        Assert.Contains("href=\"mailto:hola@cleancom.mx\"", html);

        var bare = Render(new EmailMessage(["a@example.com"], "Aviso", "Texto"), new EmailFooter("", "", "", ""));
        Assert.DoesNotContain("Sobre CleanCom", bare);
        Assert.DoesNotContain("wa.me", bare);
        Assert.Contains("Correo automático del sistema CleanCom", bare);
    }

    [Theory]
    [InlineData("56 1001 9101", "https://wa.me/525610019101")]
    [InlineData("+52 56 1001 9101", "https://wa.me/525610019101")]
    [InlineData("1001 9101", null)]
    [InlineData("", null)]
    public void WhatsApp_link_of_a_mexican_number(string phone, string? link) =>
        Assert.Equal(link, EmailLayout.WhatsAppLink(phone));

    [Fact]
    public void The_logo_is_inside_the_assembly() =>
        Assert.True(EmailLayout.Logo().Length > 1000);
}
