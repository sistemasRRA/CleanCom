using System.Text;
using System.Text.RegularExpressions;
using CleanCom.Application.Common;

namespace CleanCom.Infrastructure.Messaging;

/// <summary>The contacts at the bottom of every email (Correo.Pie* settings); an empty one is left out.</summary>
public record EmailFooter(string Slogan, string Description, string WhatsApp, string Email);

/// <summary>
/// The HTML version of the system's emails, with the design of cleancom.mx: logo, the text, a button for the main link,
/// and at the bottom the banner with the slogan and the contacts on navy. Tables and inline styles only, since Gmail
/// and Outlook drop most CSS. The plain text goes along as the alternative.
/// </summary>
public static partial class EmailLayout
{
    /// <summary>Content-ID of the logo, attached inside the email.</summary>
    public const string LogoId = "cleancom-logo";

    private const string Navy = "#22345C";
    private const string Banner = "#7FA3D6";
    private const string Page = "#EEF1F6";
    private const string Text = "#1F2A44";
    private const string Muted = "#6B7591";
    private const string Font = "'Poppins', 'Segoe UI', Arial, sans-serif";

    /// <summary>The logo (488 × 108 PNG), from the assembly.</summary>
    public static byte[] Logo()
    {
        using var stream = typeof(EmailLayout).Assembly.GetManifestResourceStream("CleanCom.EmailLogo.png")
            ?? throw new InvalidOperationException("The email logo is not embedded.");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    public static string Html(EmailMessage message, EmailFooter footer)
    {
        var html = new StringBuilder();
        html.Append($"""
            <!DOCTYPE html>
            <html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{E(message.Subject)}</title></head>
            <body style="margin:0;padding:0;background:{Page};">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{Page};"><tr><td align="center" style="padding:24px 12px;">
            <table role="presentation" width="600" cellpadding="0" cellspacing="0" style="width:100%;max-width:600px;background:#FFFFFF;border-radius:16px;overflow:hidden;font-family:{Font};color:{Text};">
            <tr><td style="padding:28px 32px 8px;"><img src="cid:{LogoId}" width="150" height="33" alt="CleanCom" style="display:block;border:0;"></td></tr>
            <tr><td style="padding:12px 32px 0;"><h1 style="margin:0;font-size:20px;line-height:28px;font-weight:600;color:{Navy};">{E(message.Subject)}</h1></td></tr>
            <tr><td style="padding:8px 32px 28px;font-size:15px;line-height:23px;">
            """);

        foreach (var paragraph in Paragraphs(message.Body))
        {
            // The main link's line becomes the button; the link stays below it in small letters.
            if (message.Action is { } action && paragraph.Any(l => l.Trim() == action.Url))
            {
                var rest = paragraph.Where(l => l.Trim() != action.Url).ToList();
                if (rest.Count > 0)
                {
                    html.Append(Paragraph(rest));
                }
                html.Append($"""
                    <table role="presentation" cellpadding="0" cellspacing="0" style="margin:8px 0 20px;"><tr><td style="background:{Navy};border-radius:999px;">
                    <a href="{E(action.Url)}" style="display:inline-block;padding:13px 28px;font-size:15px;font-weight:600;color:#FFFFFF;text-decoration:none;">{E(action.Label)}</a>
                    </td></tr></table>
                    <p style="margin:0 0 16px;font-size:12px;line-height:18px;color:{Muted};">¿No funciona el botón? Copia esta liga en tu navegador:<br><a href="{E(action.Url)}" style="color:{Muted};word-break:break-all;">{E(action.Url)}</a></p>
                    """);
                continue;
            }
            html.Append(Paragraph(paragraph));
        }

        html.Append("</td></tr>");
        html.Append(Footer(footer));
        html.Append("</table></td></tr></table></body></html>");
        return html.ToString();
    }

    private static string Footer(EmailFooter footer)
    {
        var html = new StringBuilder();
        // Banner: logo and slogan on light blue, like the one at the end of cleancom.mx.
        html.Append($"""
            <tr><td style="padding:0 16px;"><table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{Banner};border-radius:16px;"><tr>
            <td width="200" style="width:200px;padding:22px 24px;vertical-align:middle;"><img src="cid:{LogoId}" width="110" height="24" alt="CleanCom" style="display:block;border:0;">
            """);
        if (!string.IsNullOrWhiteSpace(footer.Description))
        {
            html.Append($"""<div style="margin-top:8px;font-size:12px;line-height:17px;color:{Navy};">{E(footer.Description)}</div>""");
        }
        html.Append("</td>");
        if (!string.IsNullOrWhiteSpace(footer.Slogan))
        {
            html.Append($"""<td style="padding:22px 24px 22px 0;vertical-align:middle;font-size:19px;line-height:25px;font-weight:600;color:{Navy};">{E(footer.Slogan)}</td>""");
        }
        html.Append("</tr></table></td></tr>");

        // Contacts on navy.
        var lines = new List<string>();
        if (WhatsAppLink(footer.WhatsApp) is { } wa)
        {
            lines.Add($"""WhatsApp: <a href="{wa}" style="color:#FFFFFF;text-decoration:none;">{E(footer.WhatsApp.Trim())}</a>""");
        }
        if (!string.IsNullOrWhiteSpace(footer.Email))
        {
            lines.Add($"""<a href="mailto:{E(footer.Email.Trim())}" style="color:#FFFFFF;text-decoration:none;">{E(footer.Email.Trim())}</a>""");
        }
        html.Append($"""<tr><td style="background:{Navy};padding:28px 32px;font-size:13px;line-height:22px;color:#D5DDEE;border-top:16px solid #FFFFFF;">""");
        if (lines.Count > 0)
        {
            html.Append($"""<div style="font-size:15px;font-weight:600;color:#FFFFFF;margin-bottom:6px;">Sobre CleanCom</div>{string.Join("<br>", lines)}""");
        }
        html.Append($"""<div style="margin-top:{(lines.Count > 0 ? 14 : 0)}px;font-size:11px;line-height:16px;color:#AEB9D3;">Correo automático del sistema CleanCom. No respondas a este mensaje.</div></td></tr>""");
        return html.ToString();
    }

    /// <summary>wa.me link of a Mexican number (10 digits); null when there is none.</summary>
    public static string? WhatsAppLink(string? phone)
    {
        var digits = new string((phone ?? "").Where(char.IsAsciiDigit).ToArray());
        return digits.Length switch
        {
            10 => $"https://wa.me/52{digits}",
            12 when digits.StartsWith("52", StringComparison.Ordinal) => $"https://wa.me/{digits}",
            _ => null,
        };
    }

    /// <summary>Paragraphs split by blank lines, each with its lines.</summary>
    private static IEnumerable<List<string>> Paragraphs(string body) =>
        Regex.Split(body.Replace("\r\n", "\n").Trim(), @"\n\s*\n")
            .Select(p => p.Split('\n').Select(l => l.TrimEnd()).ToList())
            .Where(p => p.Any(l => l.Length > 0));

    private static string Paragraph(IEnumerable<string> lines) =>
        $"""<p style="margin:0 0 16px;">{string.Join("<br>", lines.Select(Linked))}</p>""";

    /// <summary>Encodes the line and turns its web addresses into links.</summary>
    private static string Linked(string line) =>
        Url().Replace(E(line), m => $"""<a href="{m.Value}" style="color:{Navy};">{m.Value}</a>""");

    /// <summary>Only the characters that break HTML; accents stay as they are (the email is UTF-8).</summary>
    private static string E(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    [GeneratedRegex(@"https?://[^\s<]+")]
    private static partial Regex Url();
}
