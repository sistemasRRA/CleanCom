using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using CleanCom.Application.Common;
using CleanCom.Domain.Access;
using CleanCom.Domain.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CleanCom.Infrastructure.Messaging;

/// <summary>
/// Twilio Programmable Messaging (docs/04-integraciones.md, Código de verificación). On once AccountSid, AuthToken and
/// From are set; the AuthToken is secret (environment variable or user-secrets).
/// </summary>
public class TwilioOptions
{
    /// <summary>
    /// Turns the SMS off without removing the account (off in appsettings.Development.json, so development keeps the
    /// code in the log and does not spend messages; turn it on with user-secrets to try the SMS).
    /// </summary>
    public bool Enabled { get; set; } = true;
    public string? AccountSid { get; set; }
    public string? AuthToken { get; set; }
    /// <summary>The Twilio number that sends, in E.164 ("+17372212163").</summary>
    public string? From { get; set; }
    public string Url { get; set; } = "https://api.twilio.com/2010-04-01/";

    public bool Configured => Enabled && !string.IsNullOrWhiteSpace(AccountSid) && !string.IsNullOrWhiteSpace(AuthToken) && !string.IsNullOrWhiteSpace(From);
}

/// <summary>The sign-in code of the invitado app by SMS through Twilio, to the Mexican cell phone (+52).</summary>
public class TwilioSmsSender(HttpClient http, IOptions<TwilioOptions> options, ILogger<TwilioSmsSender> logger) : IAccessCodeSender
{
    public const string CountryCode = "+52";

    /// <summary>What the invitado reads.</summary>
    public static string Text(string code, int minutes) =>
        $"Tu código de CleanCom es {code}. Vence en {minutes} minutos. No lo compartas con nadie.";

    public async Task SendAsync(string phone, string code, int minutes, CancellationToken ct)
    {
        var o = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{o.Url.TrimEnd('/')}/Accounts/{o.AccountSid}/Messages.json")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = CountryCode + phone,
                ["From"] = o.From!,
                ["Body"] = Text(code, minutes),
            }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes($"{o.AccountSid}:{o.AuthToken}")));

        using var response = await http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
        {
            logger.LogInformation("Sign-in code sent by SMS to {Phone}", AccessCodes.Mask(phone));
            return;
        }
        var error = await ReadErrorAsync(response, ct);
        logger.LogWarning("Twilio did not send the sign-in code to {Phone}: {Status} {Code} {Message}", AccessCodes.Mask(phone),
            (int)response.StatusCode, error?.Code, error?.Message);
        throw new DomainException("No pudimos enviarte el código por SMS. Revisa tu número o intenta de nuevo en unos minutos.");
    }

    private static async Task<TwilioError?> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<TwilioError>(ct);
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }

    private record TwilioError(int? Code, string? Message);
}

/// <summary>
/// Development with Twilio configured: the code is written to the log and also sent by SMS. A failed SMS (for example, a
/// number not verified in a Twilio trial account) does not stop the sign-in, so the test phones keep working.
/// </summary>
public class DevelopmentSmsSender(LoggingAccessCodeSender log, TwilioSmsSender sms, ILogger<DevelopmentSmsSender> logger) : IAccessCodeSender
{
    public async Task SendAsync(string phone, string code, int minutes, CancellationToken ct)
    {
        await log.SendAsync(phone, code, minutes, ct);
        try
        {
            await sms.SendAsync(phone, code, minutes, ct);
        }
        catch (Exception ex) when ((ex is DomainException or HttpRequestException or TaskCanceledException) && !ct.IsCancellationRequested)
        {
            logger.LogWarning("SMS not sent in development; the code is in the log ({Error})", ex.Message);
        }
    }
}
