using CleanCom.Application.Common;
using CleanCom.Application.Operations;
using CleanCom.Domain.Common;
using CleanCom.Domain.Geography;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Chofer;

/// <summary>
/// Entregas en sucursal in the chofer app (docs/03-reglas-de-negocio.md#entregas-en-sucursal): the chofer leaves at a
/// sucursal what they collected and takes from one what they deliver, pedido by pedido, with photos of how it was
/// handed over. Every action carries the app's local id, so a resend after losing signal is not saved twice.
/// </summary>
public class SucursalHandoffService(
    ICleanComDbContext db,
    IBusinessClock clock,
    ISettingService settings,
    IFileStore files,
    ChoferService chofer,
    SucursalQueries queries)
{
    public const long MaxPhotoBytes = ChoferVisitService.MaxPhotoBytes;
    public const int MaxNotesLength = 500;

    /// <summary>A photo of how the pedido is handed over, sent before the handoff.</summary>
    public async Task<SucursalPhotoDto> UploadPhotoAsync(int pedidoId, HandoffKind kind, Stream content, long length,
        string? localId, double? lat, double? lng, DateTimeOffset? takenAt, CancellationToken ct)
    {
        if (localId is not null && await db.SucursalHandoffPhotos.AsNoTracking().FirstOrDefaultAsync(f => f.LocalId == localId, ct) is { } existing)
        {
            return new SucursalPhotoDto(existing.Id, existing.PedidoId, existing.Kind, existing.TakenAt);
        }
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("Indica si entregas el pedido en la sucursal o lo recibes.");
        }
        var day = chofer.ShiftDay(takenAt);
        var (rutaDia, _) = await chofer.ShiftRutaDiaAsync(day, ct);
        ShiftRules.EnsureOpen(rutaDia.ShiftStartedAt, rutaDia.ShiftEndedAt, day == clock.Today);
        if (!await db.Pedidos.AnyAsync(p => p.Id == pedidoId && p.Active, ct))
        {
            throw new NotFoundException($"El pedido {pedidoId} no existe.");
        }
        if (length <= 0 || length > MaxPhotoBytes)
        {
            throw new DomainException($"La foto debe pesar menos de {MaxPhotoBytes / 1024 / 1024} MB.");
        }
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        var extension = FileSignatures.Image(buffer.GetBuffer().AsSpan(0, (int)buffer.Length))
            ?? throw new DomainException("La foto debe ser una imagen JPG, PNG o WebP.");
        buffer.Position = 0;
        var path = await files.SaveAsync(buffer, $"sucursal/{day:yyyy/MM}", extension, ct);
        var now = clock.UtcNow;
        var photo = new SucursalHandoffPhoto
        {
            RutaDiaId = rutaDia.Id,
            PedidoId = pedidoId,
            Kind = kind,
            FilePath = path,
            ContentType = FileSignatures.ContentType(extension),
            SizeBytes = buffer.Length,
            TakenAt = takenAt is { } t && t <= now ? t : now,
            Location = lat is { } la && lng is { } ln ? Geo.CreatePoint(la, ln) : null,
            LocalId = string.IsNullOrWhiteSpace(localId) ? null : localId,
        };
        db.SucursalHandoffPhotos.Add(photo);
        await db.SaveChangesAsync(ct);
        return new SucursalPhotoDto(photo.Id, photo.PedidoId, photo.Kind, photo.TakenAt);
    }

    /// <summary>
    /// The chofer left the pedido at a sucursal (they must have it) or took it from one (they must not have it yet).
    /// It goes to the pedido's history.
    /// </summary>
    public async Task<ChoferRutaDto> HandOffAsync(SucursalHandoffRequest r, CancellationToken ct)
    {
        if (r.LocalId is not null && await db.SucursalHandoffs.AsNoTracking().Where(h => h.LocalId == r.LocalId)
                .Select(h => (DateOnly?)h.RutaDia!.Date).FirstOrDefaultAsync(ct) is { } sentDay)
        {
            return await chofer.RutaAsync(sentDay, ct);
        }
        if (!Enum.IsDefined(r.Kind))
        {
            throw new DomainException("Indica si entregas el pedido en la sucursal o lo recibes.");
        }
        if (r.Notes is { Length: > MaxNotesLength })
        {
            throw new DomainException($"Las notas deben tener máximo {MaxNotesLength} caracteres.");
        }
        var day = chofer.ShiftDay(r.At);
        var (rutaDia, _) = await chofer.ShiftRutaDiaAsync(day, ct);
        ShiftRules.EnsureOpen(rutaDia.ShiftStartedAt, rutaDia.ShiftEndedAt, day == clock.Today);
        var lugar = await db.Lugares.AsNoTracking().FirstOrDefaultAsync(l => l.Id == r.LugarId && l.Active, ct)
            ?? throw new DomainException("Elige la sucursal.");
        var pedido = await db.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == r.PedidoId && p.Active, ct)
            ?? throw new NotFoundException($"El pedido {r.PedidoId} no existe.");
        if (pedido.Etapa is PedidoEtapa.Cancelado)
        {
            throw new DomainException($"El pedido {pedido.Id} está cancelado.");
        }
        if (await db.SucursalHandoffs.AnyAsync(h => h.RutaDiaId == rutaDia.Id && h.PedidoId == pedido.Id && h.Kind == r.Kind && h.Active, ct))
        {
            throw new DomainException(r.Kind == HandoffKind.EntregaEnSucursal
                ? $"Ya registraste hoy que entregaste el pedido {pedido.Id} en sucursal."
                : $"Ya registraste hoy que recibiste el pedido {pedido.Id} de sucursal.");
        }
        var photos = await db.SucursalHandoffPhotos.CountAsync(f => f.RutaDiaId == rutaDia.Id && f.PedidoId == pedido.Id && f.Kind == r.Kind && f.Active, ct);
        HandoffRules.EnsureCanHandOff(r.Kind, await queries.CarriesAsync(rutaDia.RutaId, pedido.Id, ct), photos,
            await settings.GetBooleanAsync(SettingKeys.SucursalPhotoRequired, ct));

        var at = chofer.ActionTime(r.At, day);
        var point = r.Lat is { } lat && r.Lng is { } lng ? Geo.CreatePoint(lat, lng) : null;
        var notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim();
        db.SucursalHandoffs.Add(new SucursalHandoff
        {
            RutaDiaId = rutaDia.Id,
            PedidoId = pedido.Id,
            Kind = r.Kind,
            LugarId = lugar.Id,
            At = at,
            Location = point,
            DistanceMeters = point is not null && lugar.Location is { } place
                ? ChoferFlow.DistanceMeters(new GeoPoint(point.Y, point.X), new GeoPoint(place.Y, place.X))
                : null,
            Notes = notes,
            LocalId = string.IsNullOrWhiteSpace(r.LocalId) ? null : r.LocalId,
        });
        var what = HandoffRules.Describe(r.Kind, lugar.Name);
        db.PedidoEventos.Add(new PedidoEvento
        {
            PedidoId = pedido.Id,
            Kind = PedidoEventoKind.Sucursal,
            Automatic = true,
            Note = $"{what} ({BusinessTime.ToLocal(at):HH:mm}, {photos} foto{(photos == 1 ? "" : "s")}){(notes is null ? "" : $": {notes}")}",
        });
        await db.SaveChangesAsync(ct);
        var message = r.Kind == HandoffKind.EntregaEnSucursal ? $"Pedido {pedido.Id} entregado en {lugar.Name}." : $"Pedido {pedido.Id} recibido de {lugar.Name}.";
        return await chofer.RutaAsync(day, ct) with { Message = message };
    }
}
