using CleanCom.Application.Checklist;
using CleanCom.Application.Avisos;
using CleanCom.Application.Common;
using CleanCom.Application.Fleet;
using CleanCom.Application.Operations;
using CleanCom.Application.Promociones;
using CleanCom.Application.Rutas;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Agenda;
using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;
using CleanCom.Domain.Geography;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.People;
using CleanCom.Domain.Precios;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Chofer;

/// <summary>
/// What the chofer app shows and records (docs/pantallas/apps/chofer.md). The chofer is the operador linked to the
/// signed-in user.
/// </summary>
public class ChoferService(
    ICleanComDbContext db,
    ICurrentUser currentUser,
    IBusinessClock clock,
    ISettingService settings,
    RutaDiaService plans,
    IOperacionNotifier notifier,
    BeneficioService beneficios,
    AvisoService avisos,
    UnidadService unidades,
    ChecklistItemService checklistItems,
    ShiftChecklistService checklists,
    SucursalQueries sucursal,
    CleanCom.Application.Catalogs.FormaPagoService formasPago)
{
    /// <summary>The chofer's ruta on a day, or why there is none.</summary>
    private sealed record Resolved(Operador? Operador, Ruta? Ruta, RutaDia? RutaDia, bool Assigned, string? Problem);

    /// <summary>
    /// Paradas of the chofer's ruta on a day (today in Mexico City when empty). The ruta is the one the office assigned
    /// to this operador that day; otherwise their usual ruta, unless the office gave that day to another operador.
    /// </summary>
    public async Task<ChoferRutaDto> RutaAsync(DateOnly? date, CancellationToken ct)
    {
        var day = date ?? clock.Today;
        return await BuildAsync(day, await ResolveAsync(day, ct), ct);
    }

    /// <summary>
    /// Vista del chofer (docs/pantallas/oficina/vista-del-chofer.md): exactly what the chofer of a ruta sees on a day,
    /// for the office. The chofer is the one assigned that day, or the operador whose usual ruta it is.
    /// </summary>
    public async Task<ChoferRutaDto> PreviewAsync(int rutaId, DateOnly? date, CancellationToken ct)
    {
        var day = date ?? clock.Today;
        var ruta = await db.Rutas.AsNoTracking().FirstOrDefaultAsync(r => r.Id == rutaId && r.Active, ct)
            ?? throw new NotFoundException("La ruta no existe o está inactiva.");
        var rutaDia = await db.RutaDias.AsNoTracking().Include(d => d.Ruta).FirstOrDefaultAsync(d => d.RutaId == rutaId && d.Date == day, ct);
        Operador? operador;
        if (rutaDia?.OperadorId is { } assignedId)
        {
            operador = await db.Operadores.AsNoTracking().FirstOrDefaultAsync(o => o.Id == assignedId, ct);
        }
        else
        {
            // Same as Rutas: the operador whose usual ruta it is, unless the office gave them another ruta that day.
            var busy = await db.RutaDias.AsNoTracking().Where(d => d.Date == day && d.OperadorId != null).Select(d => d.OperadorId!.Value).ToListAsync(ct);
            operador = await db.Operadores.AsNoTracking().Where(o => o.Active && o.UsualRutaId == rutaId && !busy.Contains(o.Id))
                .OrderBy(o => o.Name).FirstOrDefaultAsync(ct);
        }

        var view = await BuildAsync(day, new Resolved(operador, ruta, rutaDia, rutaDia?.OperadorId is not null, null), ct);
        return operador is null
            ? view with { Notice = $"Sin ruta asignada: logística no ha asignado chofer a la ruta {ruta.Code} el {view.Label}." }
            : view;
    }

    /// <summary>What the chofer sees, once it is known whose ruta and which day.</summary>
    private async Task<ChoferRutaDto> BuildAsync(DateOnly day, Resolved resolved, CancellationToken ct)
    {
        var label = AgendaCalculator.Format(day);
        if (resolved.Problem is not null || resolved.Ruta is null)
        {
            return new ChoferRutaDto(day, label, resolved.Operador?.Name, null, false, resolved.Problem, []);
        }
        var ruta = resolved.Ruta;
        var rutaInfo = new ChoferRutaInfoDto(ruta.Id, ruta.Code, ruta.Name, ruta.Color);
        var orderRequired = await settings.GetBooleanAsync(SettingKeys.VisitOrderRequired, ct);
        var tolerance = await settings.GetIntegerAsync(SettingKeys.GpsToleranceMeters, ct);
        var isToday = day == clock.Today;
        var photoRequired = await settings.GetBooleanAsync(SettingKeys.VisitPhotoRequired, ct);

        var nonWorking = await db.NonWorkingDays.AsNoTracking()
            .Where(d => d.Active && d.Date == day).Select(d => d.Reason).FirstOrDefaultAsync(ct);
        if (resolved.RutaDia is not { } rutaDia)
        {
            return new ChoferRutaDto(day, label, resolved.Operador?.Name, rutaInfo, false,
                nonWorking is null ? $"La ruta {ruta.Code} no tiene paradas el {label}." : $"Día inhábil: {nonWorking}.", [],
                isToday, null, orderRequired, tolerance, photoRequired, Shift: await ShiftAsync(null, resolved.Operador?.Id, day, 0, ct),
                FormasPago: await formasPago.ListAsync(activeOnly: true, ct));
        }

        // Same order and estimated times as the Rutas screen.
        var plan = await plans.PlanAsync(rutaDia.Id, ct);
        var details = await db.Paradas.AsNoTracking()
            .Where(p => p.RutaDiaId == rutaDia.Id && p.Active)
            .Select(p => new
            {
                p.Id,
                p.EnCaminoAt,
                p.ArrivedAt,
                p.ArrivedDistanceMeters,
                p.ArrivedOutsideRadius,
                p.ClosedAt,
                Photos = p.Evidence.Count(e => e.Active && e.Kind == EvidenceKind.Foto),
                Signed = p.Evidence.Any(e => e.Active && e.Kind == EvidenceKind.Firma),
                Phone = p.Pedido == null ? null : p.Pedido.Invitado!.WhatsAppPhone,
                Lineas = p.Pedido == null ? new List<string>() : p.Pedido.LineasServicio.Select(l => l.LineaServicio!.Name).ToList(),
                Interior = p.Address == null ? null : p.Address.InteriorNumber,
                References = p.Address == null ? null : p.Address.References,
            })
            .ToDictionaryAsync(p => p.Id, ct);

        var reserved = await beneficios.ForPedidosAsync(
            plan.Paradas.Where(p => p.Kind == ParadaKind.Recoleccion && p.PedidoId is not null).Select(p => p.PedidoId!.Value).Distinct().ToList(), ct);
        var prendas = await CleanCom.Application.Precios.PedidoPrendaQueries.ByPedidoAsync(db,
            plan.Paradas.Where(p => (p.Kind == ParadaKind.Recoleccion || VisitClosing.IsEntrega(p.Kind)) && p.PedidoId is not null)
                .Select(p => p.PedidoId!.Value).Distinct().ToList(), ct);
        var paidAhead = await ChargeQueries.PaidAtRecoleccionAsync(db,
            plan.Paradas.Where(p => VisitClosing.IsEntrega(p.Kind) && p.PedidoId is not null).Select(p => p.PedidoId!.Value).Distinct().ToList(), ct);
        var motivos = (await db.Reasons.AsNoTracking()
                .Where(r => r.Active && (r.Type == ReasonType.FailedEntrega || r.Type == ReasonType.FailedRecoleccion))
                .OrderBy(r => r.Text).Select(r => new { r.Type, r.Id, r.Text }).ToListAsync(ct))
            .ToLookup(r => r.Type, r => new ChoferReasonDto(r.Id, r.Text));
        var paradas = plan.Paradas.Select(p =>
        {
            var d = details[p.Id];
            var applied = p.Kind == ParadaKind.Recoleccion && p.PedidoId is { } pedidoId
                ? reserved[pedidoId].Select(b => new ChoferBeneficioDto(b.Code, b.Name, b.Mechanic, b.Condition, b.UsedAt is not null)).ToList()
                : [];
            var address = p.Address is not null && d.Interior is not null ? InsertInterior(p.Address, d.Interior) : p.Address;
            var paidBefore = VisitClosing.IsEntrega(p.Kind) && p.PedidoId is { } aheadId ? paidAhead.GetValueOrDefault(aheadId) : 0;
            decimal? total = VisitClosing.IsEntrega(p.Kind) && p.PedidoId is { } charged && prendas.TryGetValue(charged, out var toCharge)
                ? toCharge.ChargeTotal
                : null;
            return new ChoferParadaDto(
                p.Id, p.Order, p.Kind, p.Category, p.State, p.Turno, p.SpecificTime, p.Before, p.Priority, p.PedidoId,
                p.Name, d.Phone, address, d.References, p.ZonaCode, p.Lat, p.Lng, p.GarmentsApprox, d.Lineas, p.Notes,
                p.Activity, p.Viaje, p.Arrival, d.EnCaminoAt, d.ArrivedAt, d.ArrivedDistanceMeters, d.ArrivedOutsideRadius,
                d.ClosedAt, d.Photos, d.Signed, applied,
                p.Kind == ParadaKind.Recoleccion && p.PedidoId is { } withPrendas && prendas.TryGetValue(withPrendas, out var list)
                    ? list.Items.Select(i => new ChoferPrendaDto(i.Id, i.Name, i.Quantity, i.Unit, i.Text, i.Received)).ToList()
                    : null,
                VisitClosing.NotDoneReasonType(p.Kind) is { } reasonType ? motivos[reasonType].ToList() : [],
                ChargeRules.Left(total, paidBefore),
                VisitClosing.Payment(p.Kind, p.Category, p.PedidoId is not null, ChargeRules.PaidInFull(total, paidBefore)),
                paidBefore > 0 ? paidBefore : null);
        }).ToList();

        var next = isToday ? ChoferFlow.Next(Flow(paradas)) : null;
        var notice = nonWorking is not null ? $"Día inhábil: {nonWorking}." : paradas.Count == 0 ? $"La ruta {ruta.Code} no tiene paradas el {label}." : null;
        var open = paradas.Count(p => p.State is ParadaState.Pendiente or ParadaState.EnCamino or ParadaState.EnSitio);
        return new ChoferRutaDto(day, label, resolved.Operador?.Name, rutaInfo, resolved.Assigned, notice, paradas,
            isToday, next?.Id, orderRequired, tolerance, photoRequired, Shift: await ShiftAsync(rutaDia, resolved.Operador?.Id, day, open, ct),
            Sucursal: isToday ? await sucursal.ForRutaDiaAsync(rutaDia, ct) : null,
            FormasPago: await formasPago.ListAsync(activeOnly: true, ct));
    }

    /// <summary>
    /// The shift on the day shown: start and end, the unidad (or the ones to choose from) and the payments recorded and
    /// declared for the corte de caja.
    /// </summary>
    private async Task<ChoferShiftDto> ShiftAsync(RutaDia? rutaDia, int? operadorId, DateOnly day, int openParadas, CancellationToken ct)
    {
        var maxKm = await settings.GetIntegerAsync(SettingKeys.UnidadMaxKmPerShift, ct);
        // The one the office assigned in Rutas, else the chofer's usual one (fixed when the shift starts); the chofer does not choose.
        var (dayUnidadId, _) = await DayUnidad.ResolveAsync(db, rutaDia?.UnidadId, operadorId, day, rutaDia?.Id, ct);
        var unidad = dayUnidadId is { } unidadId ? await UnidadAsync(unidadId, ct) : null;

        IReadOnlyList<PaymentTotalDto> recorded = [], declared = [];
        if (rutaDia is not null)
        {
            recorded = await db.ReferencePayments.AsNoTracking()
                .Where(r => r.Active && db.Paradas.Any(p => p.Id == r.ParadaId && p.RutaDiaId == rutaDia.Id && p.Active))
                .GroupBy(r => new { r.FormaPagoId, r.FormaPago!.Name, r.FormaPago.SortOrder })
                .OrderBy(g => g.Key.SortOrder).ThenBy(g => g.Key.FormaPagoId)
                .Select(g => new PaymentTotalDto(g.Key.FormaPagoId, g.Key.Name, g.Sum(r => r.Amount), g.Count()))
                .ToListAsync(ct);
            declared = await db.CortesCaja.AsNoTracking().Where(c => c.RutaDiaId == rutaDia.Id)
                .SelectMany(c => c.Lines)
                .OrderBy(l => l.FormaPago!.SortOrder).ThenBy(l => l.FormaPagoId)
                .Select(l => new PaymentTotalDto(l.FormaPagoId, l.FormaPago!.Name, l.Declared, 0))
                .ToListAsync(ct);
        }
        var items = await checklistItems.ListAsync(activeOnly: true, ct);
        IReadOnlyList<ChecklistAnswerDto> start = [], end = [];
        if (rutaDia is not null)
        {
            start = await checklists.AnswersAsync(rutaDia.Id, ShiftMoment.Inicio, ct);
            end = await checklists.AnswersAsync(rutaDia.Id, ShiftMoment.Fin, ct);
        }
        return new ChoferShiftDto(rutaDia?.ShiftStartedAt, rutaDia?.StartKm, rutaDia?.ShiftEndedAt, rutaDia?.EndKm,
            unidad, recorded, declared, openParadas, maxKm, rutaDia?.LunchStartedAt, rutaDia?.LunchEndedAt,
            rutaDia?.StartPhotoId is not null, rutaDia?.EndPhotoId is not null, items, start, end);
    }

    private async Task<ChoferUnidadDto?> UnidadAsync(int unidadId, CancellationToken ct)
    {
        var unidad = await db.Unidades.AsNoTracking().FirstOrDefaultAsync(u => u.Id == unidadId, ct);
        if (unidad is null)
        {
            return null;
        }
        var issues = unidad.Active ? await unidades.IssuesAsync(unidadId, ct) : ["La unidad está dada de baja."];
        return new ChoferUnidadDto(unidad.Id, unidad.Plate, $"{unidad.Brand} {unidad.Model}".Trim(), unidad.Km, issues);
    }

    /// <summary>
    /// The day of a shift action: the day it happened on the phone (it may sync later, sin señal), today when empty.
    /// </summary>
    internal DateOnly ShiftDay(DateTimeOffset? at) =>
        at is { } t ? BusinessTime.Date(t <= clock.UtcNow ? t : clock.UtcNow) : clock.Today;

    /// <summary>
    /// The chofer's RutaDia (tracked) on a day for a shift action, and their operador. The office creates it when it
    /// assigns the unidad (or schedules something); without it there is no unidad to start the shift with.
    /// </summary>
    internal async Task<(RutaDia RutaDia, Operador Operador)> ShiftRutaDiaAsync(DateOnly day, CancellationToken ct)
    {
        var resolved = await ResolveAsync(day, ct);
        if (resolved.Problem is not null || resolved.Ruta is null || resolved.Operador is null)
        {
            throw new DomainException(resolved.Problem ?? "No tienes ruta este día.");
        }
        if (resolved.RutaDia is not { } found)
        {
            throw new DomainException(
                $"Oficina no te ha asignado unidad el {AgendaCalculator.Format(day)}. Pide a Logística que te la asigne en Rutas.");
        }
        return (await db.RutaDias.FirstAsync(d => d.Id == found.Id, ct), resolved.Operador);
    }

    /// <summary>The chofer's RutaDia on a day without creating it, and their operador's name; null when there is none.</summary>
    internal async Task<(RutaDia? RutaDia, string? OperadorName)> DayAsync(DateOnly day, CancellationToken ct)
    {
        var resolved = await ResolveAsync(day, ct);
        return (resolved.RutaDia, resolved.Operador?.Name);
    }

    /// <summary>"En camino": the chofer leaves for this parada (step 3); the invitado is told (chofer or entrega en camino).</summary>
    public async Task<ChoferRutaDto> EnCaminoAsync(int paradaId, ChoferLocationRequest r, CancellationToken ct)
    {
        var (parada, ordered, orderRequired) = await LoadForFlowAsync(paradaId, ct);
        var date = parada.RutaDia!.Date;
        // A resend of an action that already reached the API (sin señal) is answered without an error.
        if (r.LocalId is not null && parada.EnCaminoAt is not null)
        {
            return await RutaAsync(date, ct);
        }
        ChoferFlow.EnsureCanStart(ordered.First(p => p.Id == paradaId), ordered, orderRequired);
        // A parada added after the shift started keeps its estimate now, before the plan counts it as started.
        await plans.KeepEstimatesAsync(parada.RutaDiaId, parada.Id, ct);
        var at = ActionTime(r.At, date);
        // Leaving for a parada ends a lunch the chofer did not mark as over.
        if (parada.RutaDia.LunchStartedAt is { } lunch && parada.RutaDia.LunchEndedAt is null)
        {
            parada.RutaDia.LunchEndedAt = LunchRules.End(lunch, at);
        }
        parada.State = ParadaState.EnCamino;
        parada.EnCaminoAt = at;
        parada.EnCaminoLocation = r.Lat is { } fromLat && r.Lng is { } fromLng ? Geo.CreatePoint(fromLat, fromLng) : null;
        var choferAviso = await ChoferAvisoAsync(parada.RutaDia, ct);
        // EntregaConfirmada → EnCamino when the chofer goes to that entrega (Pedidos › Etapas).
        if (parada.Kind == ParadaKind.Entrega && parada.PedidoId is { } pedidoId
            && await db.Pedidos.FirstOrDefaultAsync(p => p.Id == pedidoId && p.Active, ct) is { } pedido)
        {
            PedidoFlow.Advance(pedido, PedidoEtapa.EnCamino, at, "El chofer va en camino.");
            await avisos.PedidoAsync(pedido, AvisoEvento.EntregaEnCamino, ct, chofer: choferAviso);
        }
        else if (parada.Kind == ParadaKind.Recoleccion && parada.PedidoId is { } recoleccionId
                 && await db.Pedidos.FirstOrDefaultAsync(p => p.Id == recoleccionId && p.Active, ct) is { } recoleccion)
        {
            await avisos.PedidoAsync(recoleccion, AvisoEvento.ChoferEnCamino, ct, chofer: choferAviso);
        }
        await db.SaveChangesAsync(ct);
        await NotifyParadaAsync(parada.Id, parada.RutaDiaId, date, ct);
        return await RutaAsync(date, ct);
    }

    /// <summary>Who goes to the invitado, for the en camino notice: the signed-in chofer's first name and the unidad's plate.</summary>
    private async Task<ChoferAviso?> ChoferAvisoAsync(RutaDia rutaDia, CancellationToken ct)
    {
        var userId = currentUser.Id;
        var name = await db.Operadores.AsNoTracking().Where(o => o.UserId == userId && o.Active).Select(o => o.Name).FirstOrDefaultAsync(ct);
        var plate = rutaDia.UnidadId is { } unidadId
            ? await db.Unidades.AsNoTracking().Where(u => u.Id == unidadId).Select(u => u.Plate).FirstOrDefaultAsync(ct)
            : null;
        return name is null || plate is null ? null : new ChoferAviso(AvisoRules.FirstName(name), plate);
    }

    /// <summary>
    /// "Llegué": the real arrival time (step 4). Farther than Gps.ToleranciaMetros it asks the chofer to confirm,
    /// and once confirmed the office sees it marked.
    /// </summary>
    public async Task<ChoferRutaDto> ArriveAsync(int paradaId, ArriveRequest r, CancellationToken ct)
    {
        var (parada, ordered, orderRequired) = await LoadForFlowAsync(paradaId, ct);
        var date = parada.RutaDia!.Date;
        if (r.LocalId is not null && parada.ArrivedAt is not null)
        {
            return await RutaAsync(date, ct);
        }
        var target = ordered.First(p => p.Id == paradaId);
        ChoferFlow.EnsureCanArrive(target, ordered, orderRequired);

        var phone = r.Lat is { } lat && r.Lng is { } lng ? Geo.CreatePoint(lat, lng) : null;
        var place = await ParadaLocationAsync(paradaId, ct);
        int? distance = phone is not null && place is not null
            ? ChoferFlow.DistanceMeters(new GeoPoint(phone.Y, phone.X), new GeoPoint(place.Y, place.X))
            : null;
        var tolerance = await settings.GetIntegerAsync(SettingKeys.GpsToleranceMeters, ct);
        var inside = ChoferFlow.WithinTolerance(distance, tolerance);
        if (!inside && !r.ConfirmOutsideRadius)
        {
            throw new ConfirmationRequiredException(
                $"Estás a {Distance(distance!.Value)} de {target.Name}; la llegada se registra a menos de {tolerance} m. ¿Registrar de todos modos? Oficina lo verá.");
        }

        await plans.KeepEstimatesAsync(parada.RutaDiaId, parada.Id, ct);
        var at = ActionTime(r.At, date);
        parada.State = ParadaState.EnSitio;
        parada.EnCaminoAt ??= at;
        parada.ArrivedAt = at;
        parada.ArrivedLocation = phone;
        parada.ArrivedDistanceMeters = distance;
        parada.ArrivedOutsideRadius = !inside;
        await db.SaveChangesAsync(ct);
        await NotifyParadaAsync(parada.Id, parada.RutaDiaId, date, ct);
        return await RutaAsync(date, ct);
    }

    /// <summary>
    /// When an action happened: the time the phone recorded (it may sync later, sin señal), never in the future nor
    /// before the day of the visit.
    /// </summary>
    internal DateTimeOffset ActionTime(DateTimeOffset? at, DateOnly date) =>
        ChoferFlow.ActionTime(at, clock.UtcNow, BusinessTime.ToUtc(date, TimeOnly.MinValue));

    /// <summary>
    /// The parada (tracked) and its ruta in the assigned order. The order rule only applies to today's ruta, so an
    /// action that syncs later is not blocked by it.
    /// </summary>
    private async Task<(Parada Parada, IReadOnlyList<FlowParada> Ordered, bool OrderRequired)> LoadForFlowAsync(int paradaId, CancellationToken ct)
    {
        var (parada, ordered) = await OwnParadaAsync(paradaId, ct);
        var orderRequired = parada.RutaDia!.Date == clock.Today && await settings.GetBooleanAsync(SettingKeys.VisitOrderRequired, ct);
        return (parada, ordered, orderRequired);
    }

    /// <summary>
    /// A parada (tracked) of the chofer's ruta on its own day, for closing visits and evidence. Any past day is allowed,
    /// so an action saved without signal is accepted when it syncs later.
    /// </summary>
    internal async Task<(Parada Parada, IReadOnlyList<FlowParada> Ordered)> OwnParadaAsync(int paradaId, CancellationToken ct)
    {
        var parada = await db.Paradas.Include(p => p.RutaDia).FirstOrDefaultAsync(p => p.Id == paradaId && p.Active, ct)
            ?? throw new NotFoundException("La parada no existe.");
        var date = parada.RutaDia!.Date;
        if (date > clock.Today)
        {
            throw new DomainException("Esta parada es de otro día; se cierra el día de la visita.");
        }
        var resolved = await ResolveAsync(date, ct);
        if (resolved.RutaDia?.Id != parada.RutaDiaId)
        {
            throw new DomainException("Esta parada no es de tu ruta.");
        }
        ShiftRules.EnsureOpen(parada.RutaDia.ShiftStartedAt, parada.RutaDia.ShiftEndedAt, date == clock.Today);
        var plan = await plans.PlanAsync(parada.RutaDiaId, ct);
        return (parada, plan.Paradas.Select(p => new FlowParada(p.Id, p.Order, p.Name ?? "", p.State)).ToList());
    }

    internal async Task<NetTopologySuite.Geometries.Point?> ParadaLocationAsync(int paradaId, CancellationToken ct) =>
        await db.Paradas.AsNoTracking().Where(p => p.Id == paradaId)
            .Select(p => p.Address != null && p.Address.Location != null ? p.Address.Location
                : p.Location != null ? p.Location
                : p.Lugar != null ? p.Lugar.Location : null)
            .FirstOrDefaultAsync(ct);

    /// <summary>The chofer's RutaDia today (with its ruta) and their name; RutaDia is null when there is nothing today.</summary>
    internal async Task<(RutaDia? RutaDia, string? OperadorName)> TodayAsync(CancellationToken ct)
    {
        var resolved = await ResolveAsync(clock.Today, ct);
        return (resolved.RutaDia, resolved.Operador?.Name);
    }

    /// <summary>
    /// Tells the office a parada changed. The state is read back from the database because closing a visit can
    /// reschedule it through the agenda.
    /// </summary>
    internal async Task NotifyParadaAsync(int paradaId, int rutaDiaId, DateOnly date, CancellationToken ct)
    {
        var state = await db.Paradas.AsNoTracking().Where(p => p.Id == paradaId).Select(p => p.State).FirstAsync(ct);
        await notifier.ParadaAsync(new ParadaChangedDto(rutaDiaId, date, paradaId, state), ct);
    }

    private async Task<Resolved> ResolveAsync(DateOnly day, CancellationToken ct)
    {
        var userId = currentUser.Id ?? throw new UnauthorizedException("La sesión no es válida.");
        var operador = await db.Operadores.AsNoTracking().FirstOrDefaultAsync(o => o.UserId == userId && o.Active, ct);
        if (operador is null)
        {
            return new Resolved(null, null, null, false, "Tu usuario no está ligado a un operador. Pide a oficina que lo ligue en Usuarios.");
        }

        var rutaDia = await db.RutaDias.AsNoTracking().Include(d => d.Ruta)
            .FirstOrDefaultAsync(d => d.Date == day && d.OperadorId == operador.Id, ct);
        var assigned = rutaDia is not null;
        if (rutaDia is null && operador.UsualRutaId is not null)
        {
            rutaDia = await db.RutaDias.AsNoTracking().Include(d => d.Ruta)
                .FirstOrDefaultAsync(d => d.Date == day && d.RutaId == operador.UsualRutaId, ct);
            if (rutaDia?.OperadorId is not null)
            {
                return new Resolved(operador, null, null, false, "Oficina asignó tu ruta habitual a otro chofer este día.");
            }
        }

        var ruta = rutaDia?.Ruta ?? (operador.UsualRutaId is null ? null
            : await db.Rutas.AsNoTracking().FirstOrDefaultAsync(r => r.Id == operador.UsualRutaId, ct));
        return ruta is null
            ? new Resolved(operador, null, null, false, "No tienes ruta asignada. Pide a oficina que te asigne una ruta habitual.")
            : new Resolved(operador, ruta, rutaDia, assigned, null);
    }

    private static List<FlowParada> Flow(IEnumerable<ChoferParadaDto> paradas) =>
        paradas.Select(p => new FlowParada(p.Id, p.Order, p.InvitadoName ?? "", p.State)).ToList();

    private static string InsertInterior(string address, string interior)
    {
        var comma = address.IndexOf(',');
        return comma < 0 ? $"{address} int. {interior}" : $"{address[..comma]} int. {interior}{address[comma..]}";
    }

    private static string Distance(int meters) => meters >= 1000 ? $"{meters / 1000.0:0.0} km" : $"{meters} m";
}
