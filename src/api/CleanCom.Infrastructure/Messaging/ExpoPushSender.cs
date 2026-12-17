using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CleanCom.Application.Avisos;
using CleanCom.Domain.Avisos;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CleanCom.Infrastructure.Messaging;

/// <summary>
/// Expo push service (docs/04-integraciones.md, Notificaciones push). On only with <c>Push:Expo:Enabled</c>; the Firebase
/// (Android) and APNs (iPhone) keys live in the app's EAS project, not here. The access token is optional (only if
/// "enhanced push security" is turned on in Expo) and goes in an environment variable or user-secrets.
/// </summary>
public class ExpoPushOptions
{
    public bool Enabled { get; set; }
    public string Url { get; set; } = "https://exp.host/--/api/v2/push/send";
    public string? AccessToken { get; set; }
}

/// <summary>
/// Sends a push notice to every device of the invitado through Expo, up to <see cref="Batch"/> per request. It counts as
/// sent if it reached at least one device; devices Expo says no longer exist (app uninstalled) are returned to be turned
/// off. The data of the notification carries the pedido, so tapping it opens that pedido in the app.
/// </summary>
public class ExpoPushSender(HttpClient http, IOptions<ExpoPushOptions> options, ILogger<ExpoPushSender> logger) : IAvisoSender
{
    /// <summary>Most messages Expo takes in one request.</summary>
    public const int Batch = 100;

    /// <summary>Android notification channel the app creates ("Avisos de tus pedidos").</summary>
    public const string Channel = "avisos";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public AvisoCanal Canal => AvisoCanal.Push;
    public bool TestMode => false;

    public async Task<AvisoSendResult> SendAsync(AvisoMessage message, CancellationToken ct)
    {
        if (message.Tokens.Count == 0)
        {
            return new AvisoSendResult(AvisoState.Fallido, "El invitado ya no tiene la app en ningún dispositivo.");
        }

        var data = new Dictionary<string, string> { ["avisoId"] = message.AvisoId.ToString() };
        if (message.PedidoId is { } pedidoId)
        {
            data["pedidoId"] = pedidoId.ToString();
        }
        if (message.Evento is { } evento)
        {
            data["evento"] = evento.ToString();
        }

        var sent = 0;
        var gone = new List<string>();
        var errors = new List<string>();
        foreach (var chunk in message.Tokens.Chunk(Batch))
        {
            var payload = chunk.Select(token => new ExpoMessage(token, message.Title, message.Text, data, "default", Channel, "high")).ToList();
            using var request = new HttpRequestMessage(HttpMethod.Post, options.Value.Url) { Content = JsonContent.Create(payload, options: Json) };
            if (!string.IsNullOrWhiteSpace(options.Value.AccessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.AccessToken);
            }
            using var response = await http.SendAsync(request, ct);
            var body = await response.Content.ReadFromJsonAsync<ExpoResponse>(Json, ct);
            if (!response.IsSuccessStatusCode || body?.Data is not { } tickets)
            {
                var error = body?.Errors?.FirstOrDefault()?.Message ?? $"HTTP {(int)response.StatusCode}";
                logger.LogWarning("Expo push rejected aviso {AvisoId}: {Error}", message.AvisoId, error);
                errors.Add(error);
                continue;
            }

            // The tickets come in the order of the messages.
            for (var i = 0; i < tickets.Count && i < chunk.Length; i++)
            {
                var ticket = tickets[i];
                if (ticket.Status == "ok")
                {
                    sent++;
                }
                else if (ticket.Details?.Error == "DeviceNotRegistered")
                {
                    gone.Add(chunk[i]);
                }
                else
                {
                    errors.Add(ticket.Details?.Error ?? ticket.Message ?? "error");
                }
            }
        }

        var total = message.Tokens.Count;
        logger.LogInformation("Aviso {AvisoId} by push: {Sent} of {Total} device(s), {Gone} gone", message.AvisoId, sent, total, gone.Count);
        if (sent > 0)
        {
            var detail = sent == total ? null : $"Llegó a {sent} de {total} dispositivos.";
            return new AvisoSendResult(AvisoState.Enviado, detail, gone);
        }
        var reason = gone.Count == total
            ? "El invitado ya no tiene la app en ningún dispositivo."
            : $"Expo no lo aceptó: {string.Join(", ", errors.Distinct())}.";
        return new AvisoSendResult(AvisoState.Fallido, reason, gone);
    }

    private record ExpoMessage(string To, string? Title, string Body, IReadOnlyDictionary<string, string> Data, string Sound, string ChannelId,
        string Priority);

    private record ExpoResponse(List<ExpoTicket>? Data, List<ExpoError>? Errors);

    private record ExpoTicket(string Status, string? Id, string? Message, ExpoTicketDetails? Details);

    private record ExpoTicketDetails(string? Error);

    private record ExpoError(string? Code, string? Message);
}
