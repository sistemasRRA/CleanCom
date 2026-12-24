using CleanCom.Application.Catalogs;
using CleanCom.Application.Common;
using CleanCom.Application.Fleet;
using CleanCom.Application.Operations;
using CleanCom.Application.ParadasFijas;
using CleanCom.Application.Routing;
using CleanCom.Domain.Agenda;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CleanCom.Application.Rutas;

/// <summary>
/// Planning of the rutas of a day (docs/pantallas/oficina/rutas.md): chofer, order, estimated times, return and alerts.
/// Times and km come from <see cref="RoutePlanner"/> with the travel times of the provider in Routing:TravelTimes; the
/// order of Optimizar, from the optimizer in Routing:Optimizer. If either fails, the straight line and the own
/// optimizer take over and the plan says so.
/// </summary>
public class RutaDiaService(
    ICleanComDbContext db,
    ISettingService settings,
    IBusinessClock clock,
    IValidator<PatchParadaRequest> patchValidator,
    IValidator<AddToRutaRequest> addValidator,
    UnidadService unidades,
    TravelTimeService travel,
    IRouteOptimizer optimizer,
    IOptions<RoutingOptions> routing,
    ICurrentUser currentUser,
    CleanCom.Application.Agenda.IAgendaLock agendaLock,
    ILogger<RutaDiaService> logger)
{
    /// <summary>Alert after Optimizar when the configured optimizer failed and the own one ordered the ruta.</summary>
    public const string OptimizerFallbackAlert = "El motor de rutas no respondió: el orden se calculó con el algoritmo propio.";

    /// <summary>What led to look for a better order during the shift.</summary>
    public enum SuggestionTrigger
    {
        /// <summary>Paradas were added or removed since the order was calculated.</summary>
        ParadasChanged,
        /// <summary>The chofer is late (<see cref="AutoOptimizeRules.LateParada"/>).</summary>
        Late,
    }

    public async Task<RutasDiaDto> DayAsync(DateOnly? date, CancellationToken ct)
    {
        var day = date ?? clock.Today;
        var context = await ContextAsync(day, ct);
        var rutas = await db.Rutas.AsNoTracking().Where(r => r.Active).OrderBy(r => r.Code).ToListAsync(ct);
        var rutaDias = await db.RutaDias.AsNoTracking().Where(d => d.Date == day).ToListAsync(ct);

        var plans = new List<RutaPlanDto>();
        foreach (var ruta in rutas)
        {
            plans.Add(await PlanAsync(ruta, day, rutaDias.FirstOrDefault(d => d.RutaId == ruta.Id), context, ct));
        }
        var nonWorking = await db.NonWorkingDays.AsNoTracking().Where(d => d.Active && d.Date == day).Select(d => d.Reason).FirstOrDefaultAsync(ct);
        return new RutasDiaDto(day, AgendaCalculator.Format(day), nonWorking,
            await travel.DescribeAsync(ct),
            plans,
            context.BaseName,
            context.Base.Base.Lat,
            context.Base.Base.Lng);
    }

    /// <summary>The chofer of a ruta on a day; null goes back to the operador whose usual ruta it is.</summary>
    public async Task<RutaPlanDto> AssignOperadorAsync(int rutaId, DateOnly date, AssignOperadorRequest r, CancellationToken ct)
    {
        var ruta = await db.Rutas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == rutaId && x.Active, ct)
            ?? throw new NotFoundException($"La ruta {rutaId} no existe o está inactiva.");
        if (date < clock.Today)
        {
            throw new DomainException("No se puede cambiar el chofer de un día que ya pasó.");
        }
        if (r.OperadorId is { } operadorId)
        {
            var operador = await db.Operadores.AsNoTracking().FirstOrDefaultAsync(o => o.Id == operadorId && o.Active, ct)
                ?? throw new NotFoundException("El operador no existe o está inactivo.");
            var other = await db.RutaDias.AsNoTracking().Include(d => d.Ruta)
                .FirstOrDefaultAsync(d => d.Date == date && d.OperadorId == operadorId && d.RutaId != rutaId, ct);
            if (other is not null)
            {
                throw new ConflictException($"{operador.Name} ya tiene la ruta {other.Ruta!.Code} el {AgendaCalculator.Format(date)}.");
            }
        }

        var rutaDia = await db.RutaDias.FirstOrDefaultAsync(d => d.RutaId == rutaId && d.Date == date, ct);
        if (rutaDia is null)
        {
            rutaDia = new RutaDia { RutaId = rutaId, Date = date };
            db.RutaDias.Add(rutaDia);
        }
        rutaDia.OperadorId = r.OperadorId;
        await db.SaveChangesAsync(ct);
        return await PlanAsync(ruta, date, rutaDia, await ContextAsync(date, ct), ct);
    }

    /// <summary>
    /// The unidad that does the ruta that day. One out of service, with an open falla or an expired document needs the
    /// office to confirm (docs/pantallas/oficina/unidades.md); a unidad cannot be in two rutas the same day.
    /// </summary>
    public async Task<RutaPlanDto> AssignUnidadAsync(int rutaId, DateOnly date, AssignUnidadRequest r, CancellationToken ct)
    {
        var ruta = await db.Rutas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == rutaId && x.Active, ct)
            ?? throw new NotFoundException($"La ruta {rutaId} no existe o está inactiva.");
        if (date < clock.Today)
        {
            throw new DomainException("No se puede cambiar la unidad de un día que ya pasó.");
        }
        if (r.UnidadId is { } unidadId)
        {
            var issues = await unidades.IssuesAsync(unidadId, ct);
            var other = await db.RutaDias.AsNoTracking().Include(d => d.Ruta).Include(d => d.Unidad)
                .FirstOrDefaultAsync(d => d.Date == date && d.UnidadId == unidadId && d.RutaId != rutaId, ct);
            if (other is not null)
            {
                throw new ConflictException($"La unidad {other.Unidad!.Plate} ya está en la ruta {other.Ruta!.Code} el {AgendaCalculator.Format(date)}.");
            }
            if (issues.Count > 0 && !r.Confirm)
            {
                throw new ConfirmationRequiredException($"{string.Join(" ", issues)} ¿Asignarla de todos modos?");
            }
        }

        var rutaDia = await db.RutaDias.FirstOrDefaultAsync(d => d.RutaId == rutaId && d.Date == date, ct);
        if (rutaDia is null)
        {
            rutaDia = new RutaDia { RutaId = rutaId, Date = date };
            db.RutaDias.Add(rutaDia);
        }
        rutaDia.UnidadId = r.UnidadId;
        await db.SaveChangesAsync(ct);
        return await PlanAsync(ruta, date, rutaDia, await ContextAsync(date, ct), ct);
    }

    /// <summary>
    /// Orders the ruta (POST /rutas/dia/{id}/optimizar): started paradas stay first, pinned ones keep their place,
    /// viajes stay together and in order. During the shift the pending paradas are ordered from where the chofer is now
    /// (<see cref="FromNowAsync"/>), and a suggested order waiting for Logística is no longer needed.
    /// </summary>
    public async Task<RutaPlanDto> OptimizeAsync(int rutaDiaId, CancellationToken ct)
    {
        var rutaDia = await db.RutaDias.Include(d => d.Ruta).FirstOrDefaultAsync(d => d.Id == rutaDiaId, ct)
            ?? throw new NotFoundException($"La ruta del día {rutaDiaId} no existe.");
        var context = await ContextAsync(rutaDia.Date, ct);
        var notices = new List<string>();
        if (AutoOptimizeRules.OnShift(rutaDia, clock.Today))
        {
            var fromNow = await FromNowAsync(rutaDia, context, notices, ct);
            await SetOrderAsync(rutaDia, [.. fromNow.Started, .. fromNow.Suggested], ct);
        }
        else
        {
            await ReorderAsync(rutaDia, context, notices, ct);
        }
        await ClearSuggestionAsync(rutaDia, ct);
        await db.SaveChangesAsync(ct);
        return await PlanAsync(rutaDia.Ruta!, rutaDia.Date, rutaDia, context, ct, notices);
    }

    /// <summary>
    /// Orders the ruta by itself (job "optimizar-rutas"), only while it may change without Logística
    /// (<see cref="AutoOptimizeRules.ReordersByItself"/>). Null when it may not: the chofer started the shift.
    /// </summary>
    public async Task<RutaPlanDto?> ReorderByItselfAsync(int rutaDiaId, CancellationToken ct)
    {
        var rutaDia = await db.RutaDias.Include(d => d.Ruta).FirstAsync(d => d.Id == rutaDiaId, ct);
        if (!AutoOptimizeRules.ReordersByItself(rutaDia, clock.Today))
        {
            return null;
        }
        var context = await ContextAsync(rutaDia.Date, ct);
        var notices = new List<string>();
        await ReorderAsync(rutaDia, context, notices, ct);
        await db.SaveChangesAsync(ct);
        return await PlanAsync(rutaDia.Ruta!, rutaDia.Date, rutaDia, context, ct, notices);
    }

    /// <summary>
    /// After a change by hand in Rutas (a parada added, removed or moved), the rest is ordered again while the ruta may
    /// change by itself and Ruta.OptimizacionAutomatica is on. Saves.
    /// </summary>
    private async Task ReorderAfterChangeAsync(int rutaDiaId, DayContext context, List<string> notices, CancellationToken ct)
    {
        var rutaDia = await db.RutaDias.Include(d => d.Ruta).FirstAsync(d => d.Id == rutaDiaId, ct);
        if (!AutoOptimizeRules.ReordersByItself(rutaDia, clock.Today) || !await settings.GetBooleanAsync(SettingKeys.RutaAutoOptimize, ct))
        {
            return;
        }
        await ReorderAsync(rutaDia, context, notices, ct);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Orders every active parada of the day (planned from the base) and keeps <see cref="RutaDia.OrderStamp"/>. The caller saves.</summary>
    private async Task ReorderAsync(RutaDia rutaDia, DayContext context, List<string> notices, CancellationToken ct)
    {
        var rows = await RowsAsync(rutaDia.Id, ct);
        var planSettings = await PlanSettingsAsync(rutaDia.Ruta!, rutaDia.Date, context, ct);
        var stops = Sorted(rows, context).Select(x => ToStop(x, planSettings, context)).ToList();
        if (stops.Count == 0)
        {
            rutaDia.OrderStamp = AutoOptimizeRules.Stamp([]);
            return;
        }
        var matrix = (await travel.MatrixAsync(RoutePlanner.AllTrips(stops, planSettings), planSettings.Departure, ct)).Matrix;
        await SetOrderAsync(rutaDia, await OrderAsync(stops, planSettings, matrix, notices, ct), ct);
    }

    /// <summary>Saves the order as the paradas' positions and the stamp of the paradas it was calculated with. The caller saves.</summary>
    private async Task SetOrderAsync(RutaDia rutaDia, IReadOnlyList<int> order, CancellationToken ct)
    {
        var paradas = await db.Paradas.Where(p => p.RutaDiaId == rutaDia.Id && p.Active).ToListAsync(ct);
        var position = 1;
        foreach (var id in order)
        {
            if (paradas.FirstOrDefault(p => p.Id == id) is { } parada)
            {
                parada.Position = position++;
            }
        }
        rutaDia.OrderStamp = AutoOptimizeRules.Stamp(paradas.Select(p => p.Id));
    }

    // ---------------- suggested order (during the shift) ----------------

    /// <summary>
    /// Looks for a better order of the pending paradas during the shift (job "optimizar-rutas"): after paradas were
    /// added or removed, or with the chofer late. When it improves the plan it is kept on the ruta day for Logística to
    /// apply or discard, with a notice in the bell; the order of the ruta does not change. Returns whether it suggested.
    /// </summary>
    /// <param name="lateParadaId">With <see cref="SuggestionTrigger.Late"/>: the parada the chofer is late to.</param>
    public async Task<bool> SuggestAsync(int rutaDiaId, SuggestionTrigger trigger, int? lateParadaId, int minutesLate, CancellationToken ct)
    {
        var rutaDia = await db.RutaDias.Include(d => d.Ruta).FirstAsync(d => d.Id == rutaDiaId, ct);
        if (!AutoOptimizeRules.OnShift(rutaDia, clock.Today))
        {
            return false;
        }
        var context = await ContextAsync(rutaDia.Date, ct);
        var rows = await RowsAsync(rutaDia.Id, ct);
        var reason = trigger switch
        {
            SuggestionTrigger.Late when rows.FirstOrDefault(x => x.Id == lateParadaId) is { } late =>
                $"El chofer va {minutesLate} minutos tarde a {late.Name ?? "la siguiente parada"}.",
            SuggestionTrigger.Late => $"El chofer va {minutesLate} minutos tarde.",
            _ when rows.Where(x => x.Position == 0 && x.State == ParadaState.Pendiente).Select(x => x.Name ?? "sin nombre").ToList() is { Count: > 0 } added =>
                $"Parada{(added.Count > 1 ? "s" : "")} nueva{(added.Count > 1 ? "s" : "")}: {string.Join(", ", added)}.",
            _ => "Cambiaron las paradas de la ruta (se quitó o canceló alguna).",
        };
        if (trigger == SuggestionTrigger.Late)
        {
            rutaDia.LateCheckedParadaId = lateParadaId;
        }
        else
        {
            rutaDia.OrderStamp = AutoOptimizeRules.Stamp(rows.Select(x => x.Id));
        }

        var fromNow = await FromNowAsync(rutaDia, context, [], ct);
        if (!fromNow.Improves)
        {
            await db.SaveChangesAsync(ct);
            return false;
        }
        await ClearSuggestionAsync(rutaDia, ct);
        rutaDia.SuggestedOrder = AutoOptimizeRules.Join(fromNow.Suggested);
        rutaDia.SuggestedAt = clock.UtcNow;
        rutaDia.SuggestionText = Truncate($"{reason} {fromNow.Summary}", 500);
        db.AvisosOficina.Add(new AvisoOficina
        {
            Kind = AvisoOficinaKind.OrdenSugerido,
            RutaDiaId = rutaDia.Id,
            UnidadId = rutaDia.UnidadId,
            Text = Truncate($"Ruta {rutaDia.Ruta!.Code}: hay un orden sugerido para lo que falta. {reason} {fromNow.Summary} Logística lo revisa y aplica en Rutas.", 500),
        });
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Checks whether the chofer is late to the next parada by more than <paramref name="minutes"/> and, once per
    /// parada, looks for a better order (<see cref="SuggestAsync"/>). Returns whether it suggested.
    /// </summary>
    public async Task<bool> CheckLateAsync(int rutaDiaId, int minutes, CancellationToken ct)
    {
        var rutaDia = await db.RutaDias.AsNoTracking().FirstAsync(d => d.Id == rutaDiaId, ct);
        var context = await ContextAsync(rutaDia.Date, ct);
        var ordered = Sorted(await RowsAsync(rutaDiaId, ct), context);
        var estimates = await db.Paradas.AsNoTracking().Where(p => p.RutaDiaId == rutaDiaId && p.Active)
            .Select(p => new { p.Id, p.EstimatedArrival }).ToDictionaryAsync(p => p.Id, p => p.EstimatedArrival, ct);
        var late = AutoOptimizeRules.LateParada(
            ordered.Select(x => new LateCheck(x.Id, x.State, estimates.GetValueOrDefault(x.Id), x.ArrivedAt)), clock.UtcNow, minutes);
        if (late is not { } l || l.ParadaId == rutaDia.LateCheckedParadaId)
        {
            return false;
        }
        return await SuggestAsync(rutaDiaId, SuggestionTrigger.Late, l.ParadaId, l.MinutesLate, ct);
    }

    /// <summary>
    /// Logística applies the suggested order (POST /rutas/dia/{id}/orden-sugerido): the started paradas stay first and the
    /// pending ones take the suggested order. It no longer applies when a pending parada is not in it (one was added).
    /// </summary>
    public async Task<RutaPlanDto> ApplySuggestionAsync(int rutaDiaId, CancellationToken ct)
    {
        var rutaDia = await db.RutaDias.Include(d => d.Ruta).FirstOrDefaultAsync(d => d.Id == rutaDiaId, ct)
            ?? throw new NotFoundException($"La ruta del día {rutaDiaId} no existe.");
        if (rutaDia.SuggestedOrder is null)
        {
            throw new DomainException("Esta ruta ya no tiene un orden sugerido.");
        }
        var context = await ContextAsync(rutaDia.Date, ct);
        var ordered = Sorted(await RowsAsync(rutaDiaId, ct), context);
        var pending = ordered.Where(x => x.State == ParadaState.Pendiente).Select(x => x.Id).ToHashSet();
        var suggested = AutoOptimizeRules.Split(rutaDia.SuggestedOrder);
        if (!pending.All(suggested.Contains))
        {
            await ClearSuggestionAsync(rutaDia, ct);
            await db.SaveChangesAsync(ct);
            throw new DomainException("El orden sugerido ya no aplica: cambiaron las paradas de la ruta. Presiona Optimizar para calcular otro.");
        }
        var started = ordered.Where(x => x.State != ParadaState.Pendiente).Select(x => x.Id);
        await SetOrderAsync(rutaDia, [.. started, .. suggested.Where(pending.Contains)], ct);
        await ClearSuggestionAsync(rutaDia, ct);
        await db.SaveChangesAsync(ct);
        return await PlanAsync(rutaDia.Ruta!, rutaDia.Date, rutaDia, context, ct);
    }

    /// <summary>Logística keeps the order the ruta has (DELETE /rutas/dia/{id}/orden-sugerido).</summary>
    public async Task<RutaPlanDto> DiscardSuggestionAsync(int rutaDiaId, CancellationToken ct)
    {
        var rutaDia = await db.RutaDias.Include(d => d.Ruta).FirstOrDefaultAsync(d => d.Id == rutaDiaId, ct)
            ?? throw new NotFoundException($"La ruta del día {rutaDiaId} no existe.");
        await ClearSuggestionAsync(rutaDia, ct);
        await db.SaveChangesAsync(ct);
        return await PlanAsync(rutaDia.Ruta!, rutaDia.Date, rutaDia, await ContextAsync(rutaDia.Date, ct), ct);
    }

    /// <summary>Removes the suggested order and marks its notices as attended. The caller saves.</summary>
    private async Task ClearSuggestionAsync(RutaDia rutaDia, CancellationToken ct)
    {
        rutaDia.SuggestedOrder = null;
        rutaDia.SuggestedAt = null;
        rutaDia.SuggestionText = null;
        var notices = await db.AvisosOficina
            .Where(a => a.RutaDiaId == rutaDia.Id && a.Kind == AvisoOficinaKind.OrdenSugerido && a.AttendedAt == null)
            .ToListAsync(ct);
        foreach (var notice in notices)
        {
            notice.AttendedAt = clock.UtcNow;
            notice.AttendedBy = currentUser.Id;
        }
    }

    /// <param name="Started">The paradas the chofer already started or closed, in their order.</param>
    /// <param name="Current">The pending ones in the order the ruta has.</param>
    /// <param name="Suggested">The pending ones in the best order from now.</param>
    /// <param name="Improves">The suggested order is worth it (<see cref="AutoOptimizeRules.Improves"/>).</param>
    /// <param name="Summary">What changes, in Spanish ("Regreso estimado a las 17:40 en lugar de las 18:05.").</param>
    private sealed record FromNowOrder(IReadOnlyList<int> Started, IReadOnlyList<int> Current, IReadOnlyList<int> Suggested, bool Improves, string Summary);

    /// <summary>
    /// The best order of the pending paradas from where the chofer is now: the last parada started (its visit still
    /// takes its minutes if not closed) or the base, at the current time or after lunch; a lunch already taken is not
    /// planned again. Paradas moved by hand keep their place.
    /// </summary>
    private async Task<FromNowOrder> FromNowAsync(RutaDia rutaDia, DayContext context, List<string> notices, CancellationToken ct)
    {
        var ordered = Sorted(await RowsAsync(rutaDia.Id, ct), context);
        var started = ordered.Where(x => x.State != ParadaState.Pendiente).ToList();
        var pending = ordered.Where(x => x.State == ParadaState.Pendiente).ToList();
        var plan = await PlanSettingsAsync(rutaDia.Ruta!, rutaDia.Date, context, ct);

        var anchor = started.LastOrDefault(x => x.Location is not null);
        var now = Minutes(BusinessTime.TimeOfDay(clock.UtcNow));
        if (anchor is { ClosedAt: null })
        {
            now += ServiceMinutes(anchor.Kind, context);
        }
        var lunchFrom = plan.LunchFrom;
        if (rutaDia.LunchStartedAt is { } lunchStarted)
        {
            lunchFrom = int.MaxValue;
            if (rutaDia.LunchEndedAt is null)
            {
                now = Math.Max(now, Minutes(BusinessTime.TimeOfDay(lunchStarted)) + plan.LunchMinutes);
            }
        }
        var from = plan with { Departure = Math.Max(plan.Departure, now), LunchFrom = lunchFrom, Start = anchor?.Location };

        var startedIds = started.Select(x => x.Id).ToList();
        var currentIds = pending.Select(x => x.Id).ToList();
        if (pending.Count == 0)
        {
            return new FromNowOrder(startedIds, currentIds, currentIds, false, "");
        }
        // Positions count from the first pending one.
        var stops = pending.Select(x => ToStop(x, from, context) with { Position = Math.Max(0, x.Position - started.Count) }).ToList();
        var matrix = (await travel.MatrixAsync(RoutePlanner.AllTrips(stops, from), from.Departure, ct)).Matrix;
        var suggestedIds = await OrderAsync(stops, from, matrix, notices, ct);
        var byId = stops.ToDictionary(x => x.Id);
        var suggestedStops = suggestedIds.Select(id => byId[id]).ToList();

        var current = RoutePlanner.Schedule(stops, from, null, matrix);
        var suggested = RoutePlanner.Schedule(suggestedStops, from, null, matrix);
        var improves = AutoOptimizeRules.Improves(currentIds, RoutePlanner.Cost(stops, current, from), suggestedIds, RoutePlanner.Cost(suggestedStops, suggested, from));

        var summary = new List<string>();
        if (suggested.ReturnAt != current.ReturnAt)
        {
            summary.Add($"Regreso estimado a las {Time(suggested.ReturnAt):HH\\:mm} en lugar de las {Time(current.ReturnAt):HH\\:mm}.");
        }
        var (lateNow, lateSuggested) = (current.Stops.Count(s => s.OutOfWindow), suggested.Stops.Count(s => s.OutOfWindow));
        if (lateNow != lateSuggested)
        {
            summary.Add($"{lateSuggested} parada(s) fuera de su horario en lugar de {lateNow}.");
        }
        else if (RoutePlanner.LateMinutes(suggestedStops, suggested) < RoutePlanner.LateMinutes(stops, current))
        {
            summary.Add($"Llega con menos retraso a las paradas con horario ({RoutePlanner.LateMinutes(suggestedStops, suggested)} minutos en lugar de {RoutePlanner.LateMinutes(stops, current)}).");
        }
        return new FromNowOrder(startedIds, currentIds, suggestedIds, improves, string.Join(" ", summary));
    }

    private static string Truncate(string text, int max) => text.Length > max ? text[..(max - 1)] + "…" : text;

    /// <summary>
    /// The order from the configured optimizer. One that fails, takes longer than Routing:TimeoutSeconds or does not
    /// return every parada once gives way to the own optimizer (and <see cref="OptimizerFallbackAlert"/>). The pasos of a
    /// viaje are put back in order whatever the optimizer did.
    /// </summary>
    private async Task<IReadOnlyList<int>> OrderAsync(IReadOnlyList<PlanStop> stops, PlanSettings plan, TravelMatrix matrix, List<string> notices, CancellationToken ct)
    {
        if (optimizer.Name != RoutingOptions.Own)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(routing.Value.TimeoutSeconds));
                var ids = await optimizer.OptimizeAsync(stops, plan, matrix, timeout.Token);
                if (ids.Order().SequenceEqual(stops.Select(x => x.Id).Order()))
                {
                    var byId = stops.ToDictionary(x => x.Id);
                    return ProvisionalOrder.KeepViajeOrder(ids.Select(id => byId[id]).ToList(), x => x.ViajeId, x => x.ViajeStep)
                        .Select(x => x.Id).ToList();
                }
                logger.LogWarning("Optimizer {Optimizer} did not return every parada once; the own optimizer is used", optimizer.Name);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Optimizer {Optimizer} failed; the own optimizer is used", optimizer.Name);
            }
            notices.Add(OptimizerFallbackAlert);
        }
        return RoutePlanner.Optimize(stops, plan, matrix).Select(x => x.Id).ToList();
    }

    /// <summary>Moves a parada and/or pins it. Moving it by hand pins it; the pasos of a viaje must keep their order.</summary>
    public async Task<RutaPlanDto> PatchParadaAsync(int paradaId, PatchParadaRequest r, CancellationToken ct)
    {
        await patchValidator.ValidateAndThrowAsync(r, ct);
        var parada = await db.Paradas.AsNoTracking().Include(p => p.RutaDia).ThenInclude(d => d!.Ruta)
            .FirstOrDefaultAsync(p => p.Id == paradaId && p.Active, ct)
            ?? throw new NotFoundException($"La parada {paradaId} no existe.");
        var rutaDia = parada.RutaDia!;
        // The move and the order after it go together: one save for the office, never mixed with a booking that day.
        await using var transaction = await agendaLock.AcquireAsync(rutaDia.RutaId, rutaDia.Date, ct);
        var context = await ContextAsync(rutaDia.Date, ct);
        var paradas = await db.Paradas.Where(p => p.RutaDiaId == rutaDia.Id && p.Active).ToListAsync(ct);
        var order = Sorted(await RowsAsync(rutaDia.Id, ct), context).Select(x => x.Id).ToList();

        if (r.Position is { } position)
        {
            order.Remove(parada.Id);
            order.Insert(Math.Clamp(position - 1, 0, order.Count), parada.Id);
            if (parada.ViajeId is { } viajeId)
            {
                var steps = order.Select(id => paradas.First(p => p.Id == id)).Where(p => p.ViajeId == viajeId).Select(p => p.ViajeStep ?? 0).ToList();
                if (!steps.SequenceEqual(steps.Order()))
                {
                    var name = await db.Viajes.Where(v => v.Id == viajeId).Select(v => v.Name).FirstAsync(ct);
                    throw new DomainException($"{name}: el paso {parada.ViajeStep} no puede quedar antes o después de ese lugar; los pasos van en orden.");
                }
            }
        }
        for (var i = 0; i < order.Count; i++)
        {
            paradas.First(p => p.Id == order[i]).Position = i + 1;
        }
        paradas.First(p => p.Id == parada.Id).PositionFixed = r.Fixed ?? true;
        await db.SaveChangesAsync(ct);
        var notices = new List<string>();
        await ReorderAfterChangeAsync(rutaDia.Id, context, notices, ct);
        await transaction.CommitAsync(ct);
        return await PlanAsync(rutaDia.Ruta!, rutaDia.Date, rutaDia, context, ct, notices);
    }

    /// <summary>
    /// "Parada de un día" (<paramref name="viaje"/> false, one paso) or "Viaje de un día" (two or more pasos in order).
    /// It takes cupo like any parada; going over the cupo shows in the alerts.
    /// </summary>
    public async Task<RutaPlanDto> AddAsync(AddToRutaRequest r, bool viaje, CancellationToken ct)
    {
        await addValidator.ValidateAndThrowAsync(r, ct);
        if (viaje && r.Pasos.Count < 2)
        {
            throw new DomainException("Un viaje lleva al menos dos pasos; para un solo lugar agrega una parada de un día.");
        }
        if (!viaje && r.Pasos.Count != 1)
        {
            throw new DomainException("Una parada de un día lleva un solo lugar; para varios agrega un viaje de un día.");
        }
        var ruta = await db.Rutas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == r.RutaId && x.Active, ct)
            ?? throw new NotFoundException($"La ruta {r.RutaId} no existe o está inactiva.");
        if (r.Date < clock.Today)
        {
            throw new DomainException("No se pueden agregar paradas a un día que ya pasó.");
        }
        if (await db.NonWorkingDays.AnyAsync(d => d.Active && d.Date == r.Date, ct))
        {
            throw new DomainException($"El {AgendaCalculator.Format(r.Date)} es día inhábil.");
        }
        var lugarIds = r.Pasos.Where(p => p.LugarId is not null).Select(p => p.LugarId!.Value).Distinct().ToList();
        if (lugarIds.Count > 0 && await db.Lugares.CountAsync(l => lugarIds.Contains(l.Id) && l.Active, ct) != lugarIds.Count)
        {
            throw new DomainException("Algún lugar no existe o está inactivo.");
        }

        // Built like a parada fija that is never saved: same pasos, same viaje, no link to a parada fija.
        var oneDay = new ParadaFija
        {
            Name = r.Name.Trim(),
            Category = r.Category,
            Kind = r.Kind,
            Turno = r.Turno,
            Placement = r.Placement,
            Carried = PasoMapper.Clean(r.Carried),
            DriverNotes = PasoMapper.Clean(r.DriverNotes),
        };
        for (var i = 0; i < r.Pasos.Count; i++)
        {
            var paso = new ParadaFijaPaso();
            PasoMapper.Apply(paso, r.Pasos[i], i + 1, r.Kind, r.Turno);
            oneDay.Pasos.Add(paso);
        }

        // The parada and the order after it go together: one save for the office, never mixed with a booking that day.
        await using var transaction = await agendaLock.AcquireAsync(r.RutaId, r.Date, ct);
        var rutaDia = await db.RutaDias.FirstOrDefaultAsync(d => d.RutaId == r.RutaId && d.Date == r.Date, ct);
        if (rutaDia is null)
        {
            rutaDia = new RutaDia { RutaId = r.RutaId, Date = r.Date };
            db.RutaDias.Add(rutaDia);
        }
        db.Paradas.AddRange(oneDay.BuildParadas(rutaDia));
        await db.SaveChangesAsync(ct);
        var context = await ContextAsync(r.Date, ct);
        var notices = new List<string>();
        await ReorderAfterChangeAsync(rutaDia.Id, context, notices, ct);
        await transaction.CommitAsync(ct);
        return await PlanAsync(ruta, r.Date, rutaDia, context, ct, notices);
    }

    /// <summary>
    /// Takes a parada out of the ruta that day (baja lógica); a paso of a viaje takes out the whole viaje.
    /// A pedido's recolección is cancelled from the agenda, not here.
    /// </summary>
    public async Task<RutaPlanDto> RemoveParadaAsync(int paradaId, CancellationToken ct)
    {
        var parada = await db.Paradas.Include(p => p.RutaDia).ThenInclude(d => d!.Ruta)
            .FirstOrDefaultAsync(p => p.Id == paradaId && p.Active, ct)
            ?? throw new NotFoundException($"La parada {paradaId} no existe.");
        if (parada.PedidoId is not null)
        {
            throw new DomainException("Es la recolección de un pedido: elimínala desde la agenda.");
        }
        var paradas = parada.ViajeId is { } viajeId
            ? await db.Paradas.Include(p => p.Viaje).Where(p => p.ViajeId == viajeId && p.Active).ToListAsync(ct)
            : [parada];
        if (paradas.Any(p => p.State != ParadaState.Pendiente))
        {
            throw new DomainException("El chofer ya la inició; no se puede quitar.");
        }
        // The change and the order after it go together: one save for the office, never mixed with a booking that day.
        await using var transaction = await agendaLock.AcquireAsync(parada.RutaDia!.RutaId, parada.RutaDia.Date, ct);
        foreach (var p in paradas)
        {
            p.Active = false;
            p.Viaje?.Active = false;
        }
        await db.SaveChangesAsync(ct);
        var rutaDia = parada.RutaDia!;
        var context = await ContextAsync(rutaDia.Date, ct);
        var notices = new List<string>();
        await ReorderAfterChangeAsync(rutaDia.Id, context, notices, ct);
        await transaction.CommitAsync(ct);
        return await PlanAsync(rutaDia.Ruta!, rutaDia.Date, rutaDia, context, ct, notices);
    }

    /// <summary>The plan of one ruta day (estimated times), for the chofer app.</summary>
    public async Task<RutaPlanDto> PlanAsync(int rutaDiaId, CancellationToken ct)
    {
        var rutaDia = await db.RutaDias.AsNoTracking().Include(d => d.Ruta).FirstAsync(d => d.Id == rutaDiaId, ct);
        return await PlanAsync(rutaDia.Ruta!, rutaDia.Date, rutaDia, await ContextAsync(rutaDia.Date, ct), ct);
    }

    /// <summary>
    /// Keeps the estimated arrival of the plan as it is now (<see cref="Parada.EstimatedArrival"/>) in the paradas of a
    /// ruta day that have none: all of them when the shift starts, or only <paramref name="paradaId"/> (one added later)
    /// when the chofer leaves for it or arrives. Read before the change it goes with; the caller saves.
    /// </summary>
    public async Task KeepEstimatesAsync(int rutaDiaId, int? paradaId, CancellationToken ct)
    {
        var paradas = await db.Paradas
            .Where(p => p.RutaDiaId == rutaDiaId && p.Active && p.EstimatedArrival == null && (paradaId == null || p.Id == paradaId))
            .ToListAsync(ct);
        if (paradas.Count == 0)
        {
            return;
        }
        var rutaDia = await db.RutaDias.AsNoTracking().Include(d => d.Ruta).FirstAsync(d => d.Id == rutaDiaId, ct);
        var plan = await PlanAsync(rutaDia.Ruta!, rutaDia.Date, rutaDia, await ContextAsync(rutaDia.Date, ct), ct);
        var arrivals = plan.Paradas.ToDictionary(p => p.Id, p => p.Arrival);
        foreach (var parada in paradas)
        {
            if (arrivals.TryGetValue(parada.Id, out var arrival))
            {
                parada.EstimatedArrival = BusinessTime.ToUtc(rutaDia.Date, arrival);
            }
        }
    }

    // ---------------- plan ----------------

    /// <summary>General values for a day, read once.</summary>
    private sealed record DayContext(
        TimeRange Morning,
        TimeRange Afternoon,
        int SpecificWindow,
        int RecoleccionMinutes,
        int EntregaMinutes,
        int TransferMinutes,
        TimeOnly MorningEnd,
        PlanSettings Base,
        string BaseName);

    private async Task<DayContext> ContextAsync(DateOnly date, CancellationToken ct)
    {
        var baseLugar = await db.BaseAsync(ct);
        var morning = await settings.GetTimeRangeAsync(SettingKeys.TurnoMorning, ct);
        var basePlan = new PlanSettings(
            baseLugar.Location,
            Minutes(await settings.GetTimeAsync(SettingKeys.RutaBaseDeparture, ct)),
            0,
            Minutes(await settings.GetTimeAsync(SettingKeys.LunchFrom, ct)),
            await settings.GetIntegerAsync(SettingKeys.LunchMinutes, ct),
            (double)await settings.GetDecimalAsync(SettingKeys.RutaAverageSpeed, ct),
            (double)await settings.GetDecimalAsync(SettingKeys.RutaDistanceFactor, ct),
            await settings.GetIntegerAsync(SettingKeys.UnidadGarmentCapacity, ct),
            (double)await settings.GetDecimalAsync(SettingKeys.RutaLateWeight, ct),
            (double)await settings.GetDecimalAsync(SettingKeys.RutaSlackWeight, ct));
        return new DayContext(
            morning,
            await settings.GetTimeRangeAsync(SettingKeys.TurnoAfternoon, ct),
            await settings.GetIntegerAsync(SettingKeys.ParadaSpecificTimeWindow, ct),
            await settings.GetIntegerAsync(SettingKeys.ParadaRecoleccionMinutes, ct),
            await settings.GetIntegerAsync(SettingKeys.ParadaEntregaMinutes, ct),
            await settings.GetIntegerAsync(SettingKeys.ParadaTransferMinutes, ct),
            morning.End,
            basePlan,
            baseLugar.Name);
    }

    private async Task<PlanSettings> PlanSettingsAsync(Ruta ruta, DateOnly date, DayContext context, CancellationToken ct)
    {
        var maxReturnKey = date.DayOfWeek == DayOfWeek.Saturday ? SettingKeys.RutaMaxReturnTimeSaturday : SettingKeys.RutaMaxReturnTime;
        return context.Base with { MaxReturn = Minutes(await settings.GetTimeAsync(maxReturnKey, ct, ruta.Id)) };
    }

    /// <param name="notices">Alerts of the action that led here (Optimizar with the own optimizer as fallback).</param>
    private async Task<RutaPlanDto> PlanAsync(Ruta ruta, DateOnly date, RutaDia? rutaDia, DayContext context, CancellationToken ct,
        IReadOnlyList<string>? notices = null)
    {
        var plan = await PlanSettingsAsync(ruta, date, context, ct);
        var cupo = await settings.GetIntegerAsync(SettingKeys.RutaCupoParadas, ct, ruta.Id);

        // Chofer: the one assigned for the day, else the operador whose usual ruta this is (if not busy in another ruta).
        int? operadorId = rutaDia?.OperadorId;
        var usual = false;
        if (operadorId is null)
        {
            var busy = await db.RutaDias.AsNoTracking().Where(d => d.Date == date && d.OperadorId != null).Select(d => d.OperadorId!.Value).ToListAsync(ct);
            operadorId = await db.Operadores.AsNoTracking()
                .Where(o => o.Active && o.UsualRutaId == ruta.Id && !busy.Contains(o.Id))
                .OrderBy(o => o.Name).Select(o => (int?)o.Id).FirstOrDefaultAsync(ct);
            usual = operadorId is not null;
        }
        var operadorName = operadorId is null ? null
            : await db.Operadores.AsNoTracking().Where(o => o.Id == operadorId).Select(o => o.Name).FirstOrDefaultAsync(ct);

        // Unidad: the one assigned for the day, else the chofer's usual one. It carries its own capacity; Unidad.CapacidadPrendas otherwise.
        var (unidadId, unidadIsUsual) = await DayUnidad.ResolveAsync(db, rutaDia?.UnidadId, operadorId, date, rutaDia?.Id, ct);
        var unidad = unidadId is null ? null
            : await db.Unidades.AsNoTracking().Where(u => u.Id == unidadId).Select(u => new { u.Id, u.Plate, u.GarmentCapacity }).FirstOrDefaultAsync(ct);
        if (unidad?.GarmentCapacity is { } capacity)
        {
            plan = plan with { Capacity = capacity };
        }

        var rows = rutaDia is null ? [] : await RowsAsync(rutaDia.Id, ct);
        var ordered = Sorted(rows, context);
        var stops = ordered.Select(x => ToStop(x, plan, context)).ToList();
        var times = stops.Count == 0
            ? new TravelResult(TravelMatrix.StraightLine, false)
            : await travel.MatrixAsync(RoutePlanner.Trips(stops, plan), plan.Departure, ct);
        var schedule = RoutePlanner.Schedule(stops, plan, LunchTaken(rutaDia, ordered, plan), times.Matrix);

        var paradas = ordered.Select((x, i) =>
        {
            var s = schedule.Stops[i];
            var (start, end) = Window(x.Turno, x.SpecificTime, x.Before, plan, context);
            return new RutaPlanParadaDto(
                x.Id, s.Order, x.Kind, x.Category, x.State, x.Turno, x.SpecificTime, x.Before, x.Priority,
                x.Name, x.Address, x.ZonaCode, x.Location?.Lat, x.Location?.Lng,
                Time(start), Time(end), Time(s.Arrival), Time(s.Leave), s.WaitMinutes, s.KmFromPrevious,
                s.OutOfWindow, s.NoLocation, s.LunchAfter, x.Placement, x.PositionFixed, x.ViajeId,
                x.ViajeId is { } v ? $"{x.ViajeName} · paso {x.ViajeStep} de {rows.Count(r => r.ViajeId == v)}" : null,
                x.PedidoId, x.ParadaFijaId, x.Garments, x.Activity, x.Notes, x.EnCaminoAt, x.ArrivedAt, x.ArrivedOutsideRadius);
        }).ToList();

        var alerts = new List<string>(notices ?? []);
        if (times.Fallback)
        {
            alerts.Add(TravelTimeService.FallbackAlert);
        }
        else if (times.Unrouted > 0)
        {
            alerts.Add(TravelTimeService.UnroutedAlert);
        }
        if (paradas.Count > 0 && operadorId is null)
        {
            alerts.Add("Sin chofer asignado.");
        }
        if (schedule.Overtime && paradas.Count > 0)
        {
            alerts.Add($"Regreso estimado a Leones a las {Time(schedule.ReturnAt):HH\\:mm}, después de las {Time(plan.MaxReturn):HH\\:mm}: horas extra.");
        }
        alerts.AddRange(paradas.Where(p => p.OutOfWindow).Select(p =>
            $"{p.Order}. {p.Name} queda a las {p.Arrival:HH\\:mm}, fuera de su ventana ({p.WindowStart:HH\\:mm} a {p.WindowEnd:HH\\:mm})."));
        if (schedule.OverCapacity)
        {
            alerts.Add($"Prendas estimadas: {schedule.Garments}, más de las {plan.Capacity} que caben en la unidad.");
        }
        var occupied = rows.Count(x => Parada.TakesCupo(x.Kind));
        if (occupied > cupo)
        {
            alerts.Add($"{occupied} paradas, más que el cupo de {cupo}.");
        }
        var noLocation = paradas.Where(p => p.NoLocation).Select(p => p.Order.ToString()).ToList();
        if (noLocation.Count > 0)
        {
            alerts.Add($"Sin coordenadas, su traslado no se cuenta: parada{(noLocation.Count > 1 ? "s" : "")} {string.Join(", ", noLocation)}.");
        }
        var optimized = rows.Count > 0 && rows.All(x => x.Position > 0);
        var unplaced = rows.Count(x => x.Position == 0);
        if (unplaced > 0 && unplaced < rows.Count)
        {
            alerts.Add($"{unplaced} parada(s) nueva(s) sin acomodar: presiona Optimizar.");
        }

        return new RutaPlanDto(
            ruta.Id, ruta.Code, ruta.Name, ruta.Color, rutaDia?.Id, operadorId, operadorName, usual,
            occupied, cupo, optimized, Time(plan.Departure), schedule.LunchStart is { } l ? Time(l) : null,
            Time(schedule.ReturnAt), Time(plan.MaxReturn), schedule.Km, schedule.Garments, plan.Capacity, alerts, paradas,
            unidad?.Id, unidad?.Plate, unidadIsUsual, Suggestion(rutaDia, rows, paradas));
    }

    /// <summary>
    /// The order suggested during the shift, while it still applies: every pending parada is in it (one added after it
    /// makes it stale; the job looks for another).
    /// </summary>
    private static RutaSuggestionDto? Suggestion(RutaDia? rutaDia, IReadOnlyList<Row> rows, IReadOnlyList<RutaPlanParadaDto> paradas)
    {
        if (rutaDia?.SuggestedOrder is not { } text || rutaDia.SuggestedAt is not { } at)
        {
            return null;
        }
        var suggested = AutoOptimizeRules.Split(text);
        var pending = rows.Where(x => x.State == ParadaState.Pendiente).Select(x => x.Id).ToHashSet();
        if (pending.Count == 0 || !pending.All(suggested.Contains))
        {
            return null;
        }
        var startedCount = rows.Count - pending.Count;
        var current = paradas.ToDictionary(p => p.Id);
        var order = suggested.Where(pending.Contains)
            .Select((id, i) => new RutaSuggestionParadaDto(id, startedCount + i + 1, current[id].Order, current[id].Name))
            .ToList();
        return new RutaSuggestionDto(rutaDia.SuggestionText ?? "", at, order);
    }

    /// <summary>
    /// The lunch the chofer really took (app "Salir a comer"): after the last parada closed before it, and back at the
    /// real return or start + Comida.Minutos. Null while the chofer has not gone to lunch.
    /// </summary>
    private static RealLunch? LunchTaken(RutaDia? rutaDia, IReadOnlyList<Row> ordered, PlanSettings plan)
    {
        if (rutaDia?.LunchStartedAt is not { } started)
        {
            return null;
        }
        var after = ordered.LastOrDefault(x => x.ClosedAt is { } closed && closed <= started);
        return LunchRules.Real(
            Minutes(BusinessTime.TimeOfDay(started)),
            rutaDia.LunchEndedAt is { } ended ? Minutes(BusinessTime.TimeOfDay(ended)) : null,
            plan.LunchMinutes,
            after?.Id);
    }

    private sealed record Row(
        int Id,
        int Position,
        bool PositionFixed,
        ParadaKind Kind,
        ParadaCategory? Category,
        ParadaState State,
        Turno Turno,
        TimeOnly? SpecificTime,
        TimeOnly? Before,
        bool Priority,
        ParadaPlacement Placement,
        int? ViajeId,
        int? ViajeStep,
        string? ViajeName,
        int? PedidoId,
        int? ParadaFijaId,
        string? Name,
        string? Address,
        string? ZonaCode,
        GeoPoint? Location,
        int? Garments,
        string? Activity,
        string? Notes,
        DateTimeOffset? EnCaminoAt,
        DateTimeOffset? ArrivedAt,
        bool ArrivedOutsideRadius,
        DateTimeOffset? ClosedAt);

    private async Task<List<Row>> RowsAsync(int rutaDiaId, CancellationToken ct)
    {
        var raw = await db.Paradas.AsNoTracking()
            .Where(p => p.RutaDiaId == rutaDiaId && p.Active)
            .Select(p => new
            {
                p.Id, p.Position, p.PositionFixed, p.Kind, p.Category, p.State, p.Turno, p.Before, p.Placement, p.ViajeId, p.ViajeStep,
                ViajeName = p.Viaje == null ? null : p.Viaje.Name,
                p.PedidoId, p.ParadaFijaId, p.Title, p.Activity, p.Notes, p.EnCaminoAt, p.ArrivedAt, p.ArrivedOutsideRadius, p.ClosedAt,
                SpecificTime = p.Pedido == null ? null : p.Pedido.SpecificTime,
                Priority = p.Pedido != null && p.Pedido.Priority,
                PedidoGarments = p.Pedido == null ? null : p.Pedido.GarmentsApprox,
                FijaGarments = p.ParadaFija == null ? null : p.ParadaFija.GarmentsApprox,
                InvitadoName = p.Pedido == null ? null : p.Pedido.Invitado!.Name,
                LugarName = p.Lugar == null ? null : p.Lugar.Name,
                Street = p.Address == null ? null : p.Address.Street,
                Exterior = p.Address == null ? null : p.Address.ExteriorNumber,
                Neighborhood = p.Address == null ? null : p.Address.Neighborhood,
                ZonaCode = p.Address == null || p.Address.Zona == null ? null : p.Address.Zona.Code,
                AddressLocation = p.Address == null ? null : p.Address.Location,
                LugarAddress = p.Lugar == null ? null : p.Lugar.Address,
                LugarLocation = p.Lugar == null ? null : p.Lugar.Location,
                ParadaAddress = p.AddressText,
                ParadaLocation = p.Location,
            })
            .ToListAsync(ct);

        return raw.Select(p =>
        {
            var point = p.AddressLocation ?? p.ParadaLocation ?? p.LugarLocation;
            var name = p.InvitadoName ?? p.Title ?? p.LugarName;
            if (p.InvitadoName is null && p.Title is not null && p.LugarName is not null)
            {
                name = $"{p.Title} · {p.LugarName}";
            }
            var address = p.Street is not null
                ? $"{p.Street}{(p.Exterior is null ? "" : $" {p.Exterior}")}{(p.Neighborhood is null ? "" : $", {p.Neighborhood}")}"
                : p.ParadaAddress ?? p.LugarAddress;
            // A viaje's prendas count once, on its first paso.
            var garments = p.PedidoGarments ?? (p.ViajeStep is null or 1 ? p.FijaGarments : null);
            return new Row(p.Id, p.Position, p.PositionFixed, p.Kind, p.Category, p.State, p.Turno, p.SpecificTime, p.Before, p.Priority,
                p.Placement, p.ViajeId, p.ViajeStep, p.ViajeName, p.PedidoId, p.ParadaFijaId, name, address, p.ZonaCode,
                point is null ? null : new GeoPoint(point.Y, point.X), garments, p.Activity, p.Notes, p.EnCaminoAt, p.ArrivedAt, p.ArrivedOutsideRadius, p.ClosedAt);
        }).ToList();
    }

    /// <summary>The same order the chofer sees: positions once optimized, otherwise provisional.</summary>
    private static IReadOnlyList<Row> Sorted(IEnumerable<Row> rows, DayContext context) =>
        ProvisionalOrder.Sort(rows,
            x => new OrderKey(x.Position, x.Placement, x.Turno, x.SpecificTime, x.Priority, x.ViajeId, x.ViajeStep, x.Id),
            context.MorningEnd);

    private static PlanStop ToStop(Row x, PlanSettings plan, DayContext context)
    {
        var (start, end) = Window(x.Turno, x.SpecificTime, x.Before, plan, context);
        return new PlanStop(x.Id, x.Location, ServiceMinutes(x.Kind, context), start, end, x.Placement, x.ViajeId, x.ViajeStep, x.Position,
            x.PositionFixed, x.State != ParadaState.Pendiente, x.Garments ?? 0);
    }

    /// <summary>Minutes of the visit (Parada.MinutosRecoleccion, MinutosEntrega, MinutosTraslado).</summary>
    private static int ServiceMinutes(ParadaKind kind, DayContext context) => kind switch
    {
        ParadaKind.Recoleccion => context.RecoleccionMinutes,
        ParadaKind.Entrega => context.EntregaMinutes,
        ParadaKind.RecoleccionYEntrega => context.RecoleccionMinutes + context.EntregaMinutes,
        ParadaKind.Salida or ParadaKind.Regreso or ParadaKind.Comida => 0,
        _ => context.TransferMinutes,
    };

    /// <summary>docs/03-reglas-de-negocio.md, Rutas, rule 2. A latest time ("Antes: a las 2:00 p.m.") closes it earlier.</summary>
    private static (int Start, int End) Window(Turno turno, TimeOnly? specific, TimeOnly? before, PlanSettings plan, DayContext context)
    {
        var (start, end) = TurnoWindow(turno, specific, plan, context);
        return before is { } b ? (Math.Min(start, Minutes(b)), Math.Min(end, Minutes(b))) : (start, end);
    }

    private static (int Start, int End) TurnoWindow(Turno turno, TimeOnly? specific, PlanSettings plan, DayContext context) => turno switch
    {
        Turno.Manana => (Minutes(context.Morning.Start), Minutes(context.Morning.End)),
        Turno.Tarde => (Minutes(context.Afternoon.Start), Minutes(context.Afternoon.End)),
        Turno.HoraEspecifica when specific is { } t => (Minutes(t) - context.SpecificWindow, Minutes(t) + context.SpecificWindow),
        _ => (plan.Departure, plan.MaxReturn),
    };

    private static int Minutes(TimeOnly t) => t.Hour * 60 + t.Minute;

    private static TimeOnly Time(int minutes) => new(Math.Clamp(minutes, 0, 24 * 60 - 1) / 60, Math.Clamp(minutes, 0, 24 * 60 - 1) % 60);
}
