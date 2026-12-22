using CleanCom.Application.Common;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Common;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.Time;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Avisos;

/// <summary>
/// Avisos al invitado and to the office (docs/03-reglas-de-negocio.md, Avisos al invitado). Agenda, Pedidos and the
/// chofer app record here what happened; <see cref="AvisoDispatcher"/> sends it in the background. Recording never
/// fails the request that triggered it.
/// </summary>
public class AvisoService(ICleanComDbContext db, IBusinessClock clock, ICurrentUser currentUser, IEnumerable<IAvisoSender> senders,
    IRecipientDirectory directory, IValidator<AttendAvisosOficinaRequest> attendValidator)
{
    /// <summary>The same notice of the same pedido again within this time is a repeat (a double click, a resend) and is skipped.</summary>
    public static readonly TimeSpan RepeatWindow = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Records the notice of <paramref name="evento"/> for <paramref name="pedido"/> (tracked; it may be new). The
    /// caller saves. Nothing is recorded when the event's template is inactive or the invitado is a tienda interna.
    /// </summary>
    /// <param name="date">The date the notice tells (new recolección or entrega date); default the pedido's.</param>
    /// <param name="chofer">Who goes and in which unidad, for the en camino notices.</param>
    /// <param name="turno">The turno the notice tells; default the pedido's (recolección).</param>
    public async Task PedidoAsync(Pedido pedido, AvisoEvento evento, CancellationToken ct, DateOnly? date = null, Turno? turno = null, ChoferAviso? chofer = null)
    {
        var plantilla = await db.Plantillas.AsNoTracking().FirstOrDefaultAsync(p => p.Evento == evento, ct);
        var invitado = await db.Invitados.AsNoTracking().Where(i => i.Id == pedido.InvitadoId)
            .Select(i => new { i.Name, i.Type, i.ReceivesWhatsApp, i.ReceivesPush, i.WhatsAppPhone }).FirstOrDefaultAsync(ct);
        if (plantilla is not { Active: true } || invitado is null || !AvisoRules.IsNotified(invitado.Type))
        {
            return;
        }

        var first = AvisoRules.FirstName(invitado.Name);
        IReadOnlyList<string> values = evento switch
        {
            AvisoEvento.RecoleccionAgendada or AvisoEvento.CambioDeDia =>
                [first, AvisoRules.Date(date ?? pedido.RecoleccionDate), AvisoRules.Turno(turno ?? pedido.Turno, pedido.SpecificTime)],
            AvisoEvento.EntregaConfirmada =>
                [first, (date ?? pedido.EntregaDate) is { } entrega ? AvisoRules.Date(entrega) : "", AvisoRules.Turno(turno ?? Turno.CualquierHora, null)],
            AvisoEvento.PedidoCancelado => [first, pedido.Id.ToString()],
            AvisoEvento.RecoleccionRealizada => [first, AvisoRules.Garments(pedido.GarmentsApprox)],
            AvisoEvento.ChoferEnCamino or AvisoEvento.EntregaEnCamino => [first, chofer?.Name ?? "tu chofer", chofer?.Plate ?? "de CleanCom"],
            _ => [first],
        };
        var joined = string.Join(AvisoRules.ValueSeparator, values);
        if (pedido.Id != 0)
        {
            var since = clock.UtcNow - RepeatWindow;
            if (await db.Avisos.AnyAsync(a => a.PedidoId == pedido.Id && a.Evento == evento && a.Values == joined && a.CreatedAt >= since, ct))
            {
                return;
            }
        }

        var devices = await db.DispositivosPush.CountAsync(d => d.InvitadoId == pedido.InvitadoId && d.Active, ct);
        var canal = AvisoRules.Channel(devices, invitado.ReceivesPush, invitado.ReceivesWhatsApp, invitado.WhatsAppPhone);
        var push = canal == AvisoCanal.Push;
        db.Avisos.Add(new Aviso
        {
            InvitadoId = pedido.InvitadoId,
            Pedido = pedido,
            Evento = evento,
            Canal = canal,
            Phone = canal == AvisoCanal.WhatsApp ? invitado.WhatsAppPhone : null,
            MetaName = plantilla.MetaName,
            Values = joined,
            Title = push ? AvisoRules.Render(plantilla.PushTitle, values) : null,
            Text = AvisoRules.Render(push ? plantilla.PushText : plantilla.WhatsAppText, values),
            State = canal is null ? AvisoState.Omitido : AvisoState.Pendiente,
            Detail = canal is null ? AvisoRules.OmittedReason(devices, invitado.ReceivesPush, invitado.ReceivesWhatsApp) : null,
        });
    }

    /// <summary>The notice of a change of etapa, when that etapa has one (<see cref="AvisoRules.ForEtapa"/>). The caller saves.</summary>
    public Task EtapaAsync(Pedido pedido, PedidoEtapa to, CancellationToken ct) =>
        AvisoRules.ForEtapa(to) is { } evento ? PedidoAsync(pedido, evento, ct) : Task.CompletedTask;

    /// <summary>A notice to the office (the bell) about what the invitado did in the app. The caller saves.</summary>
    public void Oficina(AvisoOficinaKind kind, Pedido pedido, string text) =>
        db.AvisosOficina.Add(new AvisoOficina { Kind = kind, InvitadoId = pedido.InvitadoId, PedidoId = pedido.Id == 0 ? null : pedido.Id, Text = text });

    /// <summary>A notice to the office (the bell) about a falla the chofer reported from the app. The caller saves.</summary>
    public void OficinaFalla(int unidadId, string text) =>
        db.AvisosOficina.Add(new AvisoOficina { Kind = AvisoOficinaKind.FallaUnidad, UnidadId = unidadId, Text = text.Length > 500 ? text[..499] + "…" : text });

    // ---------------- reading and sending by hand ----------------

    public async Task<AvisosDto> ListAsync(AvisoState? state, int? pedidoId, CancellationToken ct)
    {
        var query = db.Avisos.AsNoTracking().AsQueryable();
        if (state is { } s)
        {
            query = query.Where(a => a.State == s);
        }
        if (pedidoId is { } p)
        {
            query = query.Where(a => a.PedidoId == p);
        }
        var avisos = await ToDtosAsync(query.OrderByDescending(a => a.Id).Take(200), ct, newestFirst: true);
        var toSend = await db.Avisos.CountAsync(a => a.State == AvisoState.ParaMandarAMano, ct);
        return new AvisosDto(avisos, toSend, Connected(AvisoCanal.WhatsApp), Connected(AvisoCanal.Push));
    }

    public async Task<IReadOnlyList<AvisoDto>> ForPedidoAsync(int pedidoId, CancellationToken ct) =>
        await ToDtosAsync(db.Avisos.AsNoTracking().Where(a => a.PedidoId == pedidoId), ct);

    /// <summary>"Ya lo mandé": the office sent a WhatsApp notice by hand.</summary>
    public async Task<AvisoDto> MarkSentByHandAsync(int id, CancellationToken ct)
    {
        var aviso = await db.Avisos.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw new NotFoundException("El aviso no existe.");
        if (aviso.State != AvisoState.ParaMandarAMano)
        {
            throw new DomainException("Este aviso no está pendiente de mandar a mano.");
        }
        aviso.State = AvisoState.MandadoAMano;
        aviso.Detail = null;
        aviso.SentAt = clock.UtcNow;
        await db.SaveChangesAsync(ct);
        return (await ToDtosAsync(db.Avisos.AsNoTracking().Where(a => a.Id == id), ct))[0];
    }

    // ---------------- office bell ----------------

    /// <summary>
    /// The notices not attended yet and the last attended ones (2 days) that the user sees: of the invitado app and/or
    /// of flota, by their screens.
    /// </summary>
    public async Task<AvisosOficinaDto> OficinaListAsync(AvisosOficinaScope scope, CancellationToken ct)
    {
        var since = clock.UtcNow.AddDays(-2);
        var visible = db.AvisosOficina.AsNoTracking()
            .Where(a => AvisoOficina.FlotaKinds.Contains(a.Kind) ? scope.Flota : scope.Invitados);
        // Separate limits, so a busy day of attended ones never hides one still pending.
        var pending = await ProjectAsync(visible.Where(a => a.AttendedAt == null).OrderByDescending(a => a.Id).Take(MaxPending), ct);
        var attended = await ProjectAsync(visible.Where(a => a.AttendedAt >= since).OrderByDescending(a => a.Id).Take(MaxAttended), ct);
        var count = pending.Count < MaxPending ? pending.Count : await OficinaPendingCountAsync(scope, ct);

        var names = await directory.UsersAsync(attended.Where(r => r.AttendedBy is not null).Select(r => r.AttendedBy!.Value).Distinct().ToList(), ct);
        var rows = pending.Concat(attended).OrderByDescending(r => r.Id)
            .Select(r => new AvisoOficinaDto(r.Id, r.Kind, r.InvitadoId, r.InvitadoName, r.PedidoId, r.UnidadId, r.UnidadPlate, r.Text,
                r.CreatedAt, r.AttendedAt, r.AttendedBy is { } by && names.TryGetValue(by, out var user) ? user.Name : null,
                r.RutaDiaId, r.RutaDate))
            .ToList();
        return new AvisosOficinaDto(count, rows);
    }

    /// <summary>The most notices still pending the bell lists (the count says how many there are).</summary>
    public const int MaxPending = 200;

    /// <summary>The most notices attended in the last 2 days the bell lists.</summary>
    public const int MaxAttended = 100;

    private sealed record OficinaRow(
        int Id, AvisoOficinaKind Kind, int? InvitadoId, string? InvitadoName, int? PedidoId, int? UnidadId, string? UnidadPlate,
        string Text, DateTimeOffset CreatedAt, DateTimeOffset? AttendedAt, int? AttendedBy, int? RutaDiaId, DateOnly? RutaDate);

    private Task<List<OficinaRow>> ProjectAsync(IQueryable<AvisoOficina> query, CancellationToken ct) =>
        query.Select(a => new OficinaRow(
                a.Id, a.Kind, a.InvitadoId,
                db.Invitados.Where(i => i.Id == a.InvitadoId).Select(i => i.Name).FirstOrDefault(),
                a.PedidoId, a.UnidadId,
                db.Unidades.Where(u => u.Id == a.UnidadId).Select(u => u.Plate).FirstOrDefault(),
                a.Text, a.CreatedAt, a.AttendedAt, a.AttendedBy, a.RutaDiaId,
                db.RutaDias.Where(d => d.Id == a.RutaDiaId).Select(d => (DateOnly?)d.Date).FirstOrDefault()))
            .ToListAsync(ct);

    /// <summary>The bell's count (notices not attended that the user sees), without loading them.</summary>
    public Task<int> OficinaPendingCountAsync(AvisosOficinaScope scope, CancellationToken ct) =>
        db.AvisosOficina.CountAsync(a => a.AttendedAt == null && (AvisoOficina.FlotaKinds.Contains(a.Kind) ? scope.Flota : scope.Invitados), ct);

    public async Task<AvisosOficinaDto> AttendAsync(int id, AvisosOficinaScope scope, CancellationToken ct)
    {
        var aviso = await db.AvisosOficina.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw new NotFoundException("El aviso no existe.");
        if (!(AvisoOficina.FlotaKinds.Contains(aviso.Kind) ? scope.Flota : scope.Invitados))
        {
            throw new NotFoundException("El aviso no existe.");
        }
        if (aviso.AttendedAt is null)
        {
            aviso.AttendedAt = clock.UtcNow;
            aviso.AttendedBy = currentUser.Id;
            await db.SaveChangesAsync(ct);
        }
        return await OficinaListAsync(scope, ct);
    }

    /// <summary>
    /// Marks several at once for everyone ("Marcar todos como atendidos"). Those the user does not see, or already
    /// attended, are left as they are.
    /// </summary>
    public async Task<AvisosOficinaDto> AttendManyAsync(AttendAvisosOficinaRequest r, AvisosOficinaScope scope, CancellationToken ct)
    {
        await attendValidator.ValidateAndThrowAsync(r, ct);
        var ids = r.Ids;
        var avisos = await db.AvisosOficina
            .Where(a => ids.Contains(a.Id) && a.AttendedAt == null)
            .Where(a => AvisoOficina.FlotaKinds.Contains(a.Kind) ? scope.Flota : scope.Invitados)
            .ToListAsync(ct);
        if (avisos.Count > 0)
        {
            var now = clock.UtcNow;
            foreach (var aviso in avisos)
            {
                aviso.AttendedAt = now;
                aviso.AttendedBy = currentUser.Id;
            }
            await db.SaveChangesAsync(ct);
        }
        return await OficinaListAsync(scope, ct);
    }

    // ---------------- devices ----------------

    /// <summary>The invitado app registers its push token (again on every start). A token moved to another invitado leaves the old one.</summary>
    public async Task RegisterDeviceAsync(int invitadoId, RegisterDeviceRequest r, CancellationToken ct)
    {
        var token = r.Token.Trim();
        var device = await db.DispositivosPush.FirstOrDefaultAsync(d => d.Token == token, ct);
        if (device is null)
        {
            device = new DispositivoPush { Token = token };
            db.DispositivosPush.Add(device);
        }
        device.InvitadoId = invitadoId;
        device.Platform = r.Platform.Trim().ToLowerInvariant();
        device.LastSeenAt = clock.UtcNow;
        device.Active = true;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Signing out: this device stops receiving the invitado's notices (soft delete). Only the invitado's own device; an
    /// unknown token is ignored. Signing in again registers it.
    /// </summary>
    public async Task RemoveDeviceAsync(int invitadoId, RemoveDeviceRequest r, CancellationToken ct)
    {
        var token = r.Token.Trim();
        var device = await db.DispositivosPush.FirstOrDefaultAsync(d => d.Token == token && d.InvitadoId == invitadoId && d.Active, ct);
        if (device is null)
        {
            return;
        }
        device.Active = false;
        await db.SaveChangesAsync(ct);
    }

    private bool Connected(AvisoCanal canal) => senders.FirstOrDefault(s => s.Canal == canal) is { TestMode: false };

    private async Task<List<AvisoDto>> ToDtosAsync(IQueryable<Aviso> query, CancellationToken ct, bool newestFirst = false)
    {
        var rows = await query.Join(db.Invitados, a => a.InvitadoId, i => i.Id, (a, i) => new { Aviso = a, i.Name }).ToListAsync(ct);
        var ordered = newestFirst ? rows.OrderByDescending(x => x.Aviso.Id) : rows.OrderBy(x => x.Aviso.Id);
        return ordered.Select(x =>
        {
            var a = x.Aviso;
            var link = a.Canal == AvisoCanal.WhatsApp && a.Phone is { } phone ? AvisoRules.WhatsAppLink(phone, a.Text) : null;
            return new AvisoDto(a.Id, a.Evento, AvisoRules.Name(a.Evento), a.Canal, a.State, a.InvitadoId, x.Name, a.Phone, a.PedidoId, a.Title,
                a.Text, a.Detail, link, a.CreatedAt, a.SentAt);
        }).ToList();
    }
}

/// <summary>The chofer of an en camino notice: first name and the unidad's plate.</summary>
public record ChoferAviso(string Name, string Plate);
