using System.Net;
using System.Text;
using System.Text.Json;
using CleanCom.Application.Avisos;
using CleanCom.Domain.Avisos;
using CleanCom.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CleanCom.Tests.Avisos;

/// <summary>
/// Push through Expo against the answers of its push/send (docs/04-integraciones.md, Notificaciones push): what is sent,
/// when it counts as sent, and which devices are turned off.
/// </summary>
public class ExpoPushSenderTests
{
    private static (ExpoPushSender Sender, List<JsonElement> Requests, List<string?> Auth) Create(Func<JsonElement, string> answer,
        HttpStatusCode status = HttpStatusCode.OK, string? accessToken = null)
    {
        var requests = new List<JsonElement>();
        var auth = new List<string?>();
        var server = new FakeServer(request =>
        {
            var body = JsonDocument.Parse(request.Content!.ReadAsStringAsync().Result).RootElement.Clone();
            requests.Add(body);
            auth.Add(request.Headers.Authorization?.ToString());
            return new HttpResponseMessage(status) { Content = new StringContent(answer(body), Encoding.UTF8, "application/json") };
        });
        var options = Options.Create(new ExpoPushOptions { Enabled = true, AccessToken = accessToken });
        return (new ExpoPushSender(new HttpClient(server), options, NullLogger<ExpoPushSender>.Instance), requests, auth);
    }

    private static AvisoMessage Message(params string[] tokens) =>
        new(7, AvisoCanal.Push, null, "cleancom_chofer_en_camino", ["Ana", "Luis", "ABC123"], "Tu chofer va en camino",
            "Luis va en camino en la unidad ABC123.", tokens, PedidoId: 42, Evento: AvisoEvento.ChoferEnCamino);

    private static string Ok(JsonElement body) =>
        JsonSerializer.Serialize(new { data = body.EnumerateArray().Select((_, i) => new { status = "ok", id = $"ticket-{i}" }) });

    [Fact]
    public async Task Each_device_gets_the_title_text_and_the_pedido_to_open()
    {
        var (sender, requests, auth) = Create(Ok);

        var result = await sender.SendAsync(Message("ExponentPushToken[a]", "ExponentPushToken[b]"), CancellationToken.None);

        Assert.Equal(AvisoState.Enviado, result.State);
        Assert.Null(result.Detail);
        var messages = Assert.Single(requests).EnumerateArray().ToList();
        Assert.Equal(["ExponentPushToken[a]", "ExponentPushToken[b]"], messages.Select(m => m.GetProperty("to").GetString()));
        var first = messages[0];
        Assert.Equal("Tu chofer va en camino", first.GetProperty("title").GetString());
        Assert.Equal("Luis va en camino en la unidad ABC123.", first.GetProperty("body").GetString());
        Assert.Equal("avisos", first.GetProperty("channelId").GetString());
        Assert.Equal("42", first.GetProperty("data").GetProperty("pedidoId").GetString());
        Assert.Equal("ChoferEnCamino", first.GetProperty("data").GetProperty("evento").GetString());
        Assert.Null(Assert.Single(auth));
    }

    [Fact]
    public async Task An_uninstalled_app_is_returned_to_turn_its_device_off_and_the_rest_still_count()
    {
        var (sender, _, _) = Create(_ => """
            {"data":[{"status":"ok","id":"t1"},{"status":"error","message":"not registered","details":{"error":"DeviceNotRegistered"}}]}
            """);

        var result = await sender.SendAsync(Message("ExponentPushToken[a]", "ExponentPushToken[b]"), CancellationToken.None);

        Assert.Equal(AvisoState.Enviado, result.State);
        Assert.Equal("Llegó a 1 de 2 dispositivos.", result.Detail);
        Assert.Equal(["ExponentPushToken[b]"], result.GoneTokens!);
    }

    [Fact]
    public async Task With_every_app_uninstalled_it_fails_and_says_why()
    {
        var (sender, _, _) = Create(_ => """
            {"data":[{"status":"error","message":"not registered","details":{"error":"DeviceNotRegistered"}}]}
            """);

        var result = await sender.SendAsync(Message("ExponentPushToken[a]"), CancellationToken.None);

        Assert.Equal(AvisoState.Fallido, result.State);
        Assert.Equal("El invitado ya no tiene la app en ningún dispositivo.", result.Detail);
        Assert.Equal(["ExponentPushToken[a]"], result.GoneTokens!);
    }

    [Fact]
    public async Task A_rejected_request_fails_with_the_answer_of_expo()
    {
        var (sender, _, _) = Create(_ => """{"errors":[{"code":"PUSH_TOO_MANY_EXPERIENCE_IDS","message":"Mixed projects"}]}""",
            HttpStatusCode.BadRequest);

        var result = await sender.SendAsync(Message("ExponentPushToken[a]"), CancellationToken.None);

        Assert.Equal(AvisoState.Fallido, result.State);
        Assert.Equal("Expo no lo aceptó: Mixed projects.", result.Detail);
        Assert.Empty(result.GoneTokens!);
    }

    [Fact]
    public async Task More_than_a_hundred_devices_go_in_several_requests_with_the_access_token()
    {
        var (sender, requests, auth) = Create(Ok, accessToken: "secreto");
        var tokens = Enumerable.Range(1, ExpoPushSender.Batch + 1).Select(i => $"ExponentPushToken[{i}]").ToArray();

        var result = await sender.SendAsync(Message(tokens), CancellationToken.None);

        Assert.Equal(AvisoState.Enviado, result.State);
        Assert.Equal([ExpoPushSender.Batch, 1], requests.Select(r => r.GetArrayLength()));
        Assert.All(auth, a => Assert.Equal("Bearer secreto", a));
    }

    [Fact]
    public async Task Without_devices_nothing_is_asked_and_it_fails()
    {
        var (sender, requests, _) = Create(Ok);

        var result = await sender.SendAsync(Message(), CancellationToken.None);

        Assert.Equal(AvisoState.Fallido, result.State);
        Assert.Empty(requests);
    }

    private sealed class FakeServer(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(answer(request));
    }
}
