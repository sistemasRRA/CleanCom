using CleanCom.Domain.Avisos;

namespace CleanCom.Application.Avisos;

/// <summary>A notice to an invitado as the office sees it (pedido history, WhatsApp y metas).</summary>
/// <param name="WhatsAppLink">To send it by hand: opens WhatsApp on the number with the text written. Only WhatsApp notices.</param>
/// <param name="Detail">Why it was omitted or failed, or the provider's answer.</param>
public record AvisoDto(
    int Id,
    AvisoEvento Evento,
    string EventoName,
    AvisoCanal? Canal,
    AvisoState State,
    int InvitadoId,
    string InvitadoName,
    string? Phone,
    int? PedidoId,
    string? Title,
    string Text,
    string? Detail,
    string? WhatsAppLink,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt);

/// <summary>Answer of <c>GET /avisos</c>.</summary>
/// <param name="ToSendByHand">WhatsApp notices waiting for the office to send them by hand.</param>
/// <param name="WhatsAppConnected">False while WhatsApp runs in test mode (no Meta account): every WhatsApp notice is sent by hand.</param>
/// <param name="PushConnected">False while push runs in test mode: push notices are only recorded.</param>
public record AvisosDto(IReadOnlyList<AvisoDto> Avisos, int ToSendByHand, bool WhatsAppConnected, bool PushConnected);

/// <param name="Variables">What {{1}}, {{2}}… are, in order.</param>
public record PlantillaDto(
    int Id,
    AvisoEvento Evento,
    string EventoName,
    IReadOnlyList<string> Variables,
    string MetaName,
    string WhatsAppText,
    string PushTitle,
    string PushText,
    bool Active);

public record SavePlantillaRequest(string MetaName, string WhatsAppText, string PushTitle, string PushText, bool Active);

/// <summary>The texts filled in with sample data.</summary>
public record PlantillaPreviewDto(string WhatsApp, string PushTitle, string PushText);

/// <summary>A notice of the bell: of the invitado app (invitado and pedido) or of the operation (unidad, ruta day).</summary>
/// <param name="RutaDate">The day of <paramref name="RutaDiaId"/>, to open it in Rutas.</param>
public record AvisoOficinaDto(
    int Id,
    AvisoOficinaKind Kind,
    int? InvitadoId,
    string? InvitadoName,
    int? PedidoId,
    int? UnidadId,
    string? UnidadPlate,
    string Text,
    DateTimeOffset CreatedAt,
    DateTimeOffset? AttendedAt,
    string? AttendedByName,
    int? RutaDiaId = null,
    DateOnly? RutaDate = null);

/// <summary>Which notices of the bell a user sees, by the screens they can open.</summary>
/// <param name="Invitados">Agendar, Pedidos or Clientes (CRM): what the invitados do in the app.</param>
/// <param name="Flota">Unidades, Rutas or Panel del día: fallas reported from the chofer app.</param>
public record AvisosOficinaScope(bool Invitados, bool Flota);

/// <summary>Answer of <c>GET /avisos-oficina</c>: the ones not attended and the latest attended.</summary>
public record AvisosOficinaDto(int Pending, IReadOnlyList<AvisoOficinaDto> Avisos);

/// <summary>Body of <c>POST /avisos-oficina/atendidos</c>: the notices to mark as attended at once.</summary>
public record AttendAvisosOficinaRequest(IReadOnlyList<int> Ids);

/// <param name="Token">Expo push token ("ExponentPushToken[…]").</param>
/// <param name="Platform">ios, android or web.</param>
public record RegisterDeviceRequest(string Token, string Platform);

/// <param name="Token">The Expo push token of this device, to stop sending to it (signing out).</param>
public record RemoveDeviceRequest(string Token);

/// <summary>
/// What a sender gets: the notice already filled in, and the device tokens for push. The pedido and the event go in the
/// push data, so tapping the notification opens that pedido in the app.
/// </summary>
public record AvisoMessage(int AvisoId, AvisoCanal Canal, string? Phone, string MetaName, IReadOnlyList<string> Values, string? Title,
    string Text, IReadOnlyList<string> Tokens, int? PedidoId = null, AvisoEvento? Evento = null);

/// <summary>How a send ended: Enviado, Simulado (test mode), ParaMandarAMano or Fallido.</summary>
/// <param name="GoneTokens">Push tokens the provider says no longer exist (app uninstalled): their devices are turned off.</param>
public record AvisoSendResult(AvisoState State, string? Detail = null, IReadOnlyList<string>? GoneTokens = null);
