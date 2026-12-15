using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Routing;

namespace CleanCom.Application.Chofer;

/// <summary>A sucursal where the chofer can leave or take pedidos: the base, a bodega or a tienda.</summary>
public record ChoferLugarDto(int Id, string Name, LugarType Type);

/// <summary>A pedido to leave at a sucursal or to take from one.</summary>
/// <param name="Detail">"Recolectado el lun 14 dic" or "Entrega de hoy, parada 5".</param>
/// <param name="Photos">Photos of this handoff that already reached the API today.</param>
/// <param name="MustLeave">Collected today: the shift does not close until it is left at a sucursal.</param>
public record ChoferHandoffPedidoDto(
    int PedidoId,
    string InvitadoName,
    string? Address,
    int? GarmentsApprox,
    IReadOnlyList<string> LineasServicio,
    string? Detail,
    int Photos,
    bool MustLeave = false);

/// <summary>A handoff the chofer already recorded today.</summary>
public record ChoferHandoffDoneDto(int Id, int PedidoId, string InvitadoName, HandoffKind Kind, string LugarName, DateTimeOffset At, int Photos);

/// <summary>
/// Entregas en sucursal of today's ruta (docs/pantallas/apps/chofer.md): what the chofer has to leave at a sucursal,
/// what they have to take from one for today's entregas, and what they already did.
/// </summary>
/// <param name="PhotoRequired">Sucursal.FotoObligatoria: each handoff needs at least one photo.</param>
/// <param name="Entregar">Pedidos the chofer has (collected, or taken from a sucursal and not delivered).</param>
/// <param name="Recibir">Pedidos of today's pending entregas the chofer does not have yet.</param>
public record ChoferSucursalDto(
    bool PhotoRequired,
    IReadOnlyList<ChoferLugarDto> Lugares,
    IReadOnlyList<ChoferHandoffPedidoDto> Entregar,
    IReadOnlyList<ChoferHandoffPedidoDto> Recibir,
    IReadOnlyList<ChoferHandoffDoneDto> Hechas);

/// <summary>The chofer left a pedido at a sucursal or took it from one. Its photos are sent before.</summary>
/// <param name="At">When it happened on the phone (sin señal it reaches the API later).</param>
public record SucursalHandoffRequest(
    int PedidoId,
    HandoffKind Kind,
    int LugarId,
    string? Notes = null,
    string? LocalId = null,
    DateTimeOffset? At = null,
    double? Lat = null,
    double? Lng = null);

/// <summary>A photo of a handoff that reached the API.</summary>
public record SucursalPhotoDto(int Id, int PedidoId, HandoffKind Kind, DateTimeOffset TakenAt);

/// <summary>A handoff at a sucursal, for the pedido's file in the office.</summary>
/// <param name="Photos">Ids of the photos; the file is at <c>GET /sucursal/fotos/{id}</c>.</param>
public record PedidoHandoffDto(
    int Id,
    HandoffKind Kind,
    DateTimeOffset At,
    string Label,
    string LugarName,
    string RutaCode,
    string? Notes,
    int? DistanceMeters,
    IReadOnlyList<int> Photos);
