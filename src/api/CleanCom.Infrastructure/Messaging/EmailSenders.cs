using System.Net;
using System.Net.Mail;
using System.Text;
using CleanCom.Application.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CleanCom.Infrastructure.Messaging;

/// <summary>
/// The mail server (docs/04-integraciones.md, Correo). Any provider with SMTP works: SendGrid, Amazon SES, Azure
/// Communication Services, Microsoft 365 or Google Workspace. The password goes in an environment variable or
/// user-secrets (Email__Smtp__Password), never in the repository.
/// </summary>
public class SmtpOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    /// <summary>STARTTLS (port 587) or TLS; only off for a local test server.</summary>
    public bool EnableSsl { get; set; } = true;
    public string? User { get; set; }
    public string? Password { get; set; }
    /// <summary>The sender's address, of a domain with SPF and DKIM ("avisos@cleancom.mx").</summary>
    public string? From { get; set; }
    public string FromName { get; set; } = "CleanCom";
}

/// <summary>Sends by SMTP. A failure of the mail server is answered with its reason, never thrown.</summary>
public class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public bool TestMode => false;

    public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken ct)
    {
        var o = options.Value;
        try
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(o.From!, o.FromName),
                Subject = message.Subject,
                Body = message.Body,
                IsBodyHtml = false,
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8,
            };
            foreach (var to in message.To)
            {
                mail.To.Add(to);
            }
            using var client = new SmtpClient(o.Host, o.Port) { EnableSsl = o.EnableSsl, DeliveryMethod = SmtpDeliveryMethod.Network };
            if (!string.IsNullOrEmpty(o.User))
            {
                client.Credentials = new NetworkCredential(o.User, o.Password);
            }
            await client.SendMailAsync(mail, ct);
            logger.LogInformation("Email \"{Subject}\" sent to {Count} recipient(s)", message.Subject, message.To.Count);
            return new EmailSendResult(true, null);
        }
        catch (Exception e) when (e is SmtpException or FormatException or InvalidOperationException)
        {
            logger.LogError(e, "Email \"{Subject}\" not sent", message.Subject);
            return new EmailSendResult(false, $"El servidor de correo no lo aceptó: {e.Message}");
        }
    }
}

/// <summary>While no mail server is configured (Email:Smtp:Host): the email is only written to the log.</summary>
public class TestEmailSender(ILogger<TestEmailSender> logger) : IEmailSender
{
    public bool TestMode => true;

    public Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken ct)
    {
        logger.LogInformation("Email in test mode, not sent, to {To}: {Subject}\n{Body}", string.Join(", ", message.To), message.Subject, message.Body);
        return Task.FromResult(new EmailSendResult(false, "Modo de prueba: no hay servidor de correo configurado (Email:Smtp)."));
    }
}
