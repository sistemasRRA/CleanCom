using CleanCom.Application.Common;
using CleanCom.Application.Operations;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CleanCom.Application.Rutas;

/// <param name="Optimized">Rutas of today optimized at Ruta.OptimizacionHora (or later the same day, if the job was not running).</param>
/// <param name="Reordered">Rutas not started yet ordered again because their paradas changed.</param>
/// <param name="Suggested">Rutas on shift with a new suggested order for Logística.</param>
public record AutoOptimizeResult(int Optimized, int Reordered, int Suggested);

/// <summary>
/// The automatic optimization of the rutas (job "optimizar-rutas", every few minutes; docs/03-reglas-de-negocio.md,
/// Rutas y optimización, rule 5), each part with its own switch in Operación:
/// <list type="bullet">
/// <item>Ruta.OptimizacionDiaria: at Ruta.OptimizacionHora, every ruta of today with paradas is optimized once, and the bell says how it went: done,
/// done with alerts to review, or not done (the chofer had started the shift, or it failed).</item>
/// <item>Ruta.OptimizacionAutomatica: a ruta whose shift has not started (today or later) is ordered again when paradas were added or removed by the
/// agenda, the invitado app, the paradas fijas or a cancellation. Changes made in Rutas order it at once.</item>
/// <item>During the shift, paradas added or removed (Ruta.OptimizacionAutomatica), or the chofer late by Ruta.RetrasoSugerenciaMinutos (Ruta.SugerenciaPorRetraso), look for a
/// better order of what is left; it only reaches the ruta when Logística applies it.</item>
/// </list>
/// A ruta that fails is logged and tried again on the next run; it never stops the others.
/// </summary>
public class RutaAutoOptimizer(
    ICleanComDbContext db,
    ISettingService settings,
    IBusinessClock clock,
    RutaDiaService rutas,
    ILogger<RutaAutoOptimizer> logger)
{
    public async Task<AutoOptimizeResult> RunAsync(CancellationToken ct)
    {
        // Three independent switches: the reorder when paradas change, the daily run and the suggestion when late.
        var onChange = await settings.GetBooleanAsync(SettingKeys.RutaAutoOptimize, ct);
        var daily = await settings.GetBooleanAsync(SettingKeys.RutaDailyOptimize, ct);
        var whenLate = await settings.GetBooleanAsync(SettingKeys.RutaLateSuggestion, ct);
        if (!onChange && !daily && !whenLate)
        {
            return new AutoOptimizeResult(0, 0, 0);
        }
        var today = clock.Today;
        var now = BusinessTime.TimeOfDay(clock.UtcNow);
        var runAt = await settings.GetTimeAsync(SettingKeys.RutaAutoOptimizeTime, ct);
        var lateMinutes = await settings.GetIntegerAsync(SettingKeys.RutaSuggestionDelayMinutes, ct);

        var days = await db.RutaDias.AsNoTracking().Include(d => d.Ruta)
            .Where(d => d.Date >= today && d.ShiftEndedAt == null)
            .OrderBy(d => d.Date).ThenBy(d => d.Ruta!.Code)
            .ToListAsync(ct);
        var dayIds = days.Select(d => d.Id).ToList();
        var paradas = (await db.Paradas.AsNoTracking().Where(p => p.Active && dayIds.Contains(p.RutaDiaId))
                .Select(p => new { p.RutaDiaId, p.Id }).ToListAsync(ct))
            .ToLookup(p => p.RutaDiaId, p => p.Id);

        int optimized = 0, reordered = 0, suggested = 0;
        foreach (var d in days)
        {
            var ids = paradas[d.Id].ToList();
            try
            {
                if (daily && AutoOptimizeRules.DailyDue(d, today, now, runAt))
                {
                    optimized += await DailyAsync(d, ids.Count, ct) ? 1 : 0;
                    continue;
                }
                var changed = onChange && AutoOptimizeRules.Stamp(ids) != d.OrderStamp;
                if (AutoOptimizeRules.ReordersByItself(d, today))
                {
                    if (changed && await rutas.ReorderByItselfAsync(d.Id, ct) is not null)
                    {
                        reordered++;
                    }
                }
                else if (AutoOptimizeRules.OnShift(d, today))
                {
                    var found = changed
                        // The first run after the shift started only takes note of the paradas.
                        ? d.OrderStamp is not null && await rutas.SuggestAsync(d.Id, RutaDiaService.SuggestionTrigger.ParadasChanged, null, 0, ct)
                        : whenLate && await rutas.CheckLateAsync(d.Id, lateMinutes, ct);
                    if (changed && d.OrderStamp is null)
                    {
                        await StampAsync(d.Id, ids, ct);
                    }
                    suggested += found ? 1 : 0;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Automatic optimization of ruta del día {RutaDiaId} ({Ruta} {Date}) failed", d.Id, d.Ruta?.Code, d.Date);
                db.ChangeTracker.Clear();
            }
        }
        return new AutoOptimizeResult(optimized, reordered, suggested);
    }

    /// <summary>
    /// The daily optimization of one ruta of today, once: optimizes it if the shift has not started and leaves the result
    /// in the bell. A ruta without paradas is only marked as handled. Returns whether it optimized.
    /// </summary>
    private async Task<bool> DailyAsync(RutaDia d, int paradaCount, CancellationToken ct)
    {
        var code = d.Ruta!.Code;
        RutaPlanDto? plan = null;
        string? failure = null;
        if (paradaCount > 0 && d.ShiftStartedAt is null)
        {
            try
            {
                plan = await rutas.ReorderByItselfAsync(d.Id, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Daily automatic optimization of ruta del día {RutaDiaId} ({Ruta}) failed", d.Id, code);
                db.ChangeTracker.Clear();
                failure = "Ruta " + code + ": no se pudo optimizar automáticamente. Revísala en Rutas y presiona Optimizar.";
            }
        }

        var rutaDia = await db.RutaDias.FirstAsync(x => x.Id == d.Id, ct);
        rutaDia.AutoOptimizedAt = clock.UtcNow;
        if (paradaCount > 0)
        {
            var (kind, text) = DailyNotice(code, rutaDia, plan, failure);
            db.AvisosOficina.Add(new AvisoOficina { Kind = kind, RutaDiaId = d.Id, UnidadId = rutaDia.UnidadId, Text = Truncate(text, 500) });
        }
        await db.SaveChangesAsync(ct);
        return plan is not null;
    }

    /// <summary>The bell's notice of the daily optimization of a ruta, in Spanish.</summary>
    private static (AvisoOficinaKind Kind, string Text) DailyNotice(string code, RutaDia d, RutaPlanDto? plan, string? failure)
    {
        if (failure is not null)
        {
            return (AvisoOficinaKind.RutaPorRevisar, failure);
        }
        if (plan is null)
        {
            var started = d.ShiftStartedAt is { } at ? $" a las {BusinessTime.TimeOfDay(at):H\\:mm}" : "";
            return (AvisoOficinaKind.RutaPorRevisar,
                $"Ruta {code}: no se optimizó automáticamente porque el chofer ya había iniciado el turno{started}. Revisa su orden en Rutas.");
        }
        var summary = $"{plan.Paradas.Count} parada{(plan.Paradas.Count == 1 ? "" : "s")}, sale a las {plan.Departure:H\\:mm} y regresa a las {plan.ReturnAt:H\\:mm}, {plan.Km} km.";
        return plan.Alerts.Count == 0
            ? (AvisoOficinaKind.RutaOptimizada, $"Ruta {code} optimizada automáticamente: {summary}")
            : (AvisoOficinaKind.RutaPorRevisar, $"Ruta {code} optimizada automáticamente, pero hay que revisarla: {string.Join(" ", plan.Alerts)} ({summary})");
    }

    /// <summary>Takes note of the paradas a ruta on shift has, without suggesting.</summary>
    private async Task StampAsync(int rutaDiaId, IEnumerable<int> paradaIds, CancellationToken ct)
    {
        var rutaDia = await db.RutaDias.FirstAsync(x => x.Id == rutaDiaId, ct);
        rutaDia.OrderStamp = AutoOptimizeRules.Stamp(paradaIds);
        await db.SaveChangesAsync(ct);
    }

    private static string Truncate(string text, int max) => text.Length > max ? text[..(max - 1)] + "…" : text;
}
