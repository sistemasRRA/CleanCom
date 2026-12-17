using System.Net;
using System.Text;
using CleanCom.Domain.Common;
using CleanCom.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CleanCom.Tests.Access;

/// <summary>
/// The sign-in code by SMS through Twilio (docs/04-integraciones.md, Código de verificación), against the answers of its
/// Messages API.
/// </summary>
public class TwilioSmsSenderTests
{
    private static readonly TwilioOptions Account = new() { AccountSid = "AC123", AuthToken = "secreto", From = "+17372212163" };

    private static (TwilioSmsSender Sender, List<(HttpRequestMessage Request, string Body)> Requests) Create(HttpStatusCode status, string answer)
    {
        var requests = new List<(HttpRequestMessage, string)>();
        var server = new FakeServer(request =>
        {
            requests.Add((request, request.Content!.ReadAsStringAsync().Result));
            return new HttpResponseMessage(status) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
        });
        return (new TwilioSmsSender(new HttpClient(server), Options.Create(Account), NullLogger<TwilioSmsSender>.Instance), requests);
    }

    [Fact]
    public async Task The_code_goes_to_the_mexican_cell_phone_from_the_twilio_number()
    {
        var (sender, requests) = Create(HttpStatusCode.Created, """{"sid":"SM1","status":"queued"}""");

        await sender.SendAsync("5587693992", "123456", 10, CancellationToken.None);

        var (request, body) = Assert.Single(requests);
        Assert.Equal("https://api.twilio.com/2010-04-01/Accounts/AC123/Messages.json", request.RequestUri!.ToString());
        Assert.Equal("Basic", request.Headers.Authorization!.Scheme);
        Assert.Equal("AC123:secreto", Encoding.ASCII.GetString(Convert.FromBase64String(request.Headers.Authorization.Parameter!)));
        var form = body.Split('&').Select(p => p.Split('=')).ToDictionary(p => p[0], p => WebUtility.UrlDecode(p[1]));
        Assert.Equal("+525587693992", form["To"]);
        Assert.Equal("+17372212163", form["From"]);
        Assert.Equal("Tu código de CleanCom es 123456. Vence en 10 minutos. No lo compartas con nadie.", form["Body"]);
    }

    [Fact]
    public async Task A_refused_sms_tells_the_invitado_without_the_details_of_twilio()
    {
        var (sender, _) = Create(HttpStatusCode.BadRequest,
            """{"code":21608,"message":"The number is unverified. Trial accounts cannot send messages to unverified numbers","status":400}""");

        var error = await Assert.ThrowsAsync<DomainException>(() => sender.SendAsync("5511112222", "123456", 10, CancellationToken.None));

        Assert.Equal("No pudimos enviarte el código por SMS. Revisa tu número o intenta de nuevo en unos minutos.", error.Message);
    }

    [Fact]
    public async Task In_development_a_failed_sms_does_not_stop_the_sign_in_the_code_is_in_the_log()
    {
        var (sms, requests) = Create(HttpStatusCode.BadRequest, """{"code":21608,"message":"unverified"}""");
        var development = new DevelopmentSmsSender(new LoggingAccessCodeSender(NullLogger<LoggingAccessCodeSender>.Instance), sms,
            NullLogger<DevelopmentSmsSender>.Instance);

        await development.SendAsync("5511112222", "123456", 10, CancellationToken.None);

        Assert.Single(requests);
    }

    [Fact]
    public void It_is_on_only_with_the_account_the_token_and_the_number()
    {
        Assert.True(Account.Configured);
        Assert.False(new TwilioOptions { AccountSid = "AC123", AuthToken = "secreto" }.Configured);
        Assert.False(new TwilioOptions { AccountSid = "AC123", From = "+17372212163" }.Configured);
        // Turned off (development): the account stays, no SMS goes out.
        Assert.False(new TwilioOptions { Enabled = false, AccountSid = "AC123", AuthToken = "secreto", From = "+17372212163" }.Configured);
    }

    private sealed class FakeServer(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(answer(request));
    }
}
