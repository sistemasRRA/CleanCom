using CleanCom.Application.Common;
using CleanCom.Application.Operations;
using CleanCom.Domain.Agenda;
using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Chofer;

/// <summary>
/// Who has a pedido's clothes and what the chofer has to leave at or take from a sucursal
/// (docs/03-reglas-de-negocio.md#entregas-en-sucursal). The clothes travel in the ruta's unidad, so custody is per ruta.
/// </summary>
public class SucursalQueries(ICleanComDbContext db, ISettingService settings, IFileStore files)
{
    /// <summary>What the chofer of a ruta del día leaves and takes at a sucursal today.</summary>
    public async Task<ChoferSucursalDto> ForRutaDiaAsync(RutaDia rutaDia, CancellationToken ct)
    {
        var photoRequired = await settings.GetBooleanAsync(SettingKeys.SucursalPhotoRequired, ct);
        var lugares = (await db.Lugares.AsNoTracking().Where(l => l.Active).ToListAsync(ct))
            .OrderBy(l => l.Type == LugarType.Base ? 0 : l.Type == LugarType.Tienda ? 1 : 2).ThenBy(l => l.Name)
            .Select(l => new ChoferLugarDto(l.Id, l.Name, l.Type)).ToList();

        var carried = await CarriedAsync(rutaDia.RutaId, ct);
        var entregas = await db.Paradas.AsNoTracking()
            .Where(p => p.RutaDiaId == rutaDia.Id && p.Active && p.Kind == ParadaKind.Entrega && p.PedidoId != null
                && (p.State == ParadaState.Pendiente || p.State == ParadaState.EnCamino || p.State == ParadaState.EnSitio))
            .Select(p => p.PedidoId!.Value).Distinct().ToListAsync(ct);
        var toReceive = entregas.Where(id => !carried.ContainsKey(id)).ToList();

        var ids = carried.Keys.Concat(toReceive).Distinct().ToList();
        var pedidos = await db.Pedidos.AsNoTracking().Where(p => ids.Contains(p.Id))
            .Select(p => new
            {
                p.Id,
                p.Invitado!.Name,
                p.Address!.Street, p.Address.ExteriorNumber, p.Address.Neighborhood,
                p.GarmentsApprox,
                Lineas = p.LineasServicio.Select(l => l.LineaServicio!.Name).ToList(),
            })
            .ToDictionaryAsync(p => p.Id, ct);
        var photos = await db.SucursalHandoffPhotos.AsNoTracking().Where(f => f.RutaDiaId == rutaDia.Id && f.Active)
            .GroupBy(f => new { f.PedidoId, f.Kind }).Select(g => new { g.Key.PedidoId, g.Key.Kind, Count = g.Count() })
            .ToListAsync(ct);
        int Photos(int pedidoId, HandoffKind kind) => photos.FirstOrDefault(p => p.PedidoId == pedidoId && p.Kind == kind)?.Count ?? 0;

        ChoferHandoffPedidoDto Row(int id, HandoffKind kind, string? detail, bool mustLeave = false)
        {
            var p = pedidos[id];
            var address = p.Street + (p.ExteriorNumber is null ? "" : $" {p.ExteriorNumber}") + (p.Neighborhood is null ? "" : $", {p.Neighborhood}");
            return new ChoferHandoffPedidoDto(id, p.Name, address, p.GarmentsApprox, p.Lineas, detail, Photos(id, kind), mustLeave);
        }

        var entregar = carried.Where(c => pedidos.ContainsKey(c.Key)).OrderBy(c => c.Value.At).ThenBy(c => c.Key)
            .Select(c => Row(c.Key, HandoffKind.EntregaEnSucursal, c.Value.Detail, MustLeave(c.Value, rutaDia.Date))).ToList();
        var recibir = toReceive.Where(pedidos.ContainsKey).Order()
            .Select(id => Row(id, HandoffKind.RecibeDeSucursal, "Entrega de hoy")).ToList();

        var hechas = await db.SucursalHandoffs.AsNoTracking().Where(h => h.RutaDiaId == rutaDia.Id && h.Active)
            .OrderBy(h => h.At).ThenBy(h => h.Id)
            .Select(h => new { h.Id, h.PedidoId, h.Pedido!.Invitado!.Name, h.Kind, Lugar = h.Lugar!.Name, h.At })
            .ToListAsync(ct);
        return new ChoferSucursalDto(photoRequired, lugares, entregar, recibir,
            hechas.Select(h => new ChoferHandoffDoneDto(h.Id, h.PedidoId, h.Name, h.Kind, h.Lugar, h.At, Photos(h.PedidoId, h.Kind))).ToList());
    }

    /// <summary>
    /// What the chofer collected on the day of the ruta and has not left at a sucursal yet: without leaving it, the
    /// shift does not close. "pedido 12 (Ana López)".
    /// </summary>
    public async Task<IReadOnlyList<string>> CollectedNotLeftAsync(RutaDia rutaDia, CancellationToken ct)
    {
        var pending = (await CarriedAsync(rutaDia.RutaId, ct)).Where(c => MustLeave(c.Value, rutaDia.Date)).Select(c => c.Key).Order().ToList();
        var names = await db.Pedidos.AsNoTracking().Where(p => pending.Contains(p.Id))
            .Select(p => new { p.Id, p.Invitado!.Name }).ToDictionaryAsync(p => p.Id, p => p.Name, ct);
        return pending.Select(id => $"pedido {id} ({names.GetValueOrDefault(id)})").ToList();
    }

    /// <summary>Collected on that day (not taken from a sucursal, nor collected on an earlier day).</summary>
    private static bool MustLeave((DateTimeOffset At, CustodyStep Step, string Detail) carried, DateOnly day) =>
        carried.Step == CustodyStep.Recolecto && BusinessTime.Date(carried.At) == day;

    /// <summary>Whether the chofer of a ruta has the pedido's clothes now.</summary>
    public async Task<bool> CarriesAsync(int rutaId, int pedidoId, CancellationToken ct)
    {
        var events = await EventsAsync(rutaId, [pedidoId], ct);
        return events.TryGetValue(pedidoId, out var list) && HandoffRules.Carries(list);
    }

    /// <summary>
    /// The pedidos the chofer of a ruta has, with when and how they got them. Candidates: collected by the ruta and
    /// not at planta yet (the POS ticket says it arrived), or taken from a sucursal and not delivered.
    /// </summary>
    private async Task<Dictionary<int, (DateTimeOffset At, CustodyStep Step, string Detail)>> CarriedAsync(int rutaId, CancellationToken ct)
    {
        var collected = await db.Paradas.AsNoTracking()
            .Where(p => p.Active && p.Kind == ParadaKind.Recoleccion && p.State == ParadaState.Realizada && p.PedidoId != null
                && p.RutaDia!.RutaId == rutaId && p.Pedido!.Active && p.Pedido.Etapa == PedidoEtapa.Recolectado)
            .Select(p => p.PedidoId!.Value).Distinct().ToListAsync(ct);
        var taken = await db.SucursalHandoffs.AsNoTracking()
            .Where(h => h.Active && h.Kind == HandoffKind.RecibeDeSucursal && h.RutaDia!.RutaId == rutaId && h.Pedido!.Active
                && h.Pedido.Etapa != PedidoEtapa.Entregado && h.Pedido.Etapa != PedidoEtapa.Cancelado)
            .Select(h => h.PedidoId).Distinct().ToListAsync(ct);
        var ids = collected.Concat(taken).Distinct().ToList();
        var events = await EventsAsync(rutaId, ids, ct);
        var result = new Dictionary<int, (DateTimeOffset, CustodyStep, string)>();
        foreach (var (id, list) in events)
        {
            if (!HandoffRules.Carries(list))
            {
                continue;
            }
            var last = list.OrderBy(e => e.At).Last();
            var day = AgendaCalculator.Format(BusinessTime.Date(last.At));
            result[id] = (last.At, last.Step, last.Step == CustodyStep.Recolecto ? $"Recolectado el {day}" : $"Recibido de sucursal el {day}");
        }
        return result;
    }

    /// <summary>What happened to each pedido's clothes in the ruta: recolecciones, handoffs and entregas closed.</summary>
    private async Task<Dictionary<int, List<CustodyEvent>>> EventsAsync(int rutaId, IReadOnlyList<int> pedidoIds, CancellationToken ct)
    {
        var visits = await db.Paradas.AsNoTracking()
            .Where(p => p.Active && p.State == ParadaState.Realizada && p.ClosedAt != null && p.PedidoId != null
                && pedidoIds.Contains(p.PedidoId.Value) && p.RutaDia!.RutaId == rutaId
                && (p.Kind == ParadaKind.Recoleccion || p.Kind == ParadaKind.Entrega))
            .Select(p => new { PedidoId = p.PedidoId!.Value, p.Kind, At = p.ClosedAt!.Value })
            .ToListAsync(ct);
        var handoffs = await db.SucursalHandoffs.AsNoTracking()
            .Where(h => h.Active && pedidoIds.Contains(h.PedidoId) && h.RutaDia!.RutaId == rutaId)
            .Select(h => new { h.PedidoId, h.Kind, h.At })
            .ToListAsync(ct);
        return visits.Select(v => (v.PedidoId, Event: new CustodyEvent(v.At, v.Kind == ParadaKind.Recoleccion ? CustodyStep.Recolecto : CustodyStep.EntregoAlInvitado)))
            .Concat(handoffs.Select(h => (h.PedidoId, Event: new CustodyEvent(h.At,
                h.Kind == HandoffKind.EntregaEnSucursal ? CustodyStep.EntregoEnSucursal : CustodyStep.RecibioDeSucursal))))
            .GroupBy(x => x.PedidoId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Event).ToList());
    }

    /// <summary>The handoffs of a pedido at sucursales, with their photos, for its file in the office.</summary>
    public async Task<IReadOnlyList<PedidoHandoffDto>> ForPedidoAsync(int pedidoId, CancellationToken ct)
    {
        var handoffs = await db.SucursalHandoffs.AsNoTracking().Where(h => h.PedidoId == pedidoId && h.Active)
            .OrderBy(h => h.At).ThenBy(h => h.Id)
            .Select(h => new { h.Id, h.RutaDiaId, h.Kind, h.At, h.RutaDia!.Date, Lugar = h.Lugar!.Name, h.RutaDia.Ruta!.Code, h.Notes, h.DistanceMeters })
            .ToListAsync(ct);
        var photos = await db.SucursalHandoffPhotos.AsNoTracking().Where(f => f.PedidoId == pedidoId && f.Active)
            .OrderBy(f => f.TakenAt).Select(f => new { f.Id, f.RutaDiaId, f.Kind }).ToListAsync(ct);
        return handoffs.Select(h => new PedidoHandoffDto(h.Id, h.Kind, h.At, AgendaCalculator.Format(h.Date), h.Lugar, h.Code,
                h.Notes, h.DistanceMeters,
                photos.Where(f => f.RutaDiaId == h.RutaDiaId && f.Kind == h.Kind).Select(f => f.Id).ToList()))
            .ToList();
    }

    /// <summary>The file of a handoff photo, for the office.</summary>
    public async Task<(Stream Content, string ContentType)> OpenPhotoAsync(int id, CancellationToken ct)
    {
        var photo = await db.SucursalHandoffPhotos.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id && f.Active, ct)
            ?? throw new NotFoundException("La foto no existe.");
        var stream = files.OpenRead(photo.FilePath)
            ?? throw new NotFoundException("El archivo de la foto no está en el servidor.");
        return (stream, photo.ContentType);
    }
}
