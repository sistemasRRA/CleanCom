using CleanCom.Application.Checklist;
using CleanCom.Application.Crm;
using CleanCom.Application.Fleet;
using CleanCom.Application.Kpis;
using CleanCom.Application.ParadasFijas;
using CleanCom.Application.Rutas;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace CleanCom.Jobs;

// The nightly jobs run in Hangfire (stored in SQL Server, schema "hangfire"): a failure is retried and every run, with
// its error, is seen in Usuarios › Procesos and in the dashboard. Hangfire creates each job in its own scope.
// DisableConcurrentExecution: the run on start and the nightly one never overlap (the API may also restart mid-run).

/// <summary>
/// Evaluates the CRM status of every invitado for the new day (docs/03-reglas-de-negocio.md, CRM), so the first one to
/// open the CRM or the home does not wait for it. The CRM also evaluates on read whatever is stale, so a missed run only
/// makes that first read slower.
/// </summary>
[AutomaticRetry(Attempts = 3)]
[DisableConcurrentExecution(timeoutInSeconds: 600)]
public class CrmStatusJob(CrmSnapshotService crm, ILogger<CrmStatusJob> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var evaluated = await crm.RefreshAsync(null, ct);
        logger.LogInformation("CRM status: {Count} invitados evaluated", evaluated);
    }
}

/// <summary>Generates the paradas fijas for the days ahead (Fijas.DiasAnticipacion). Idempotent: a second run creates nothing.</summary>
[AutomaticRetry(Attempts = 3)]
[DisableConcurrentExecution(timeoutInSeconds: 600)]
public class ParadasFijasJob(ParadaFijaService fijas, ILogger<ParadasFijasJob> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var result = await fijas.GenerateAheadAsync(ct);
        logger.LogInformation("Paradas fijas: {Message}", result.Message);
    }
}

/// <summary>
/// The fleet notices whose day is today (verificación, seguro, tarjeta, recurring payments, service) go to the office
/// bell and by email to the rules' recipients (docs/03-reglas-de-negocio.md, Flota). A second run the same day adds
/// nothing.
/// </summary>
[AutomaticRetry(Attempts = 3)]
[DisableConcurrentExecution(timeoutInSeconds: 600)]
public class AvisosFlotaJob(UnidadService unidades, FleetNoticeEmailer emailer, ILogger<AvisosFlotaJob> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var added = await unidades.NotifyDueTodayAsync(ct);
        var emails = await emailer.SendDueTodayAsync(ct);
        logger.LogInformation("Fleet notices: {Count} added to the office bell, {Emails} email(s)", added, emails);
    }
}

/// <summary>
/// Calculates and saves the KPIs of the open week, month and quarter (and the ones before), after the day's operations
/// closed. The KPIs screen calculates whatever is missing, so a missed run only makes it slower. Then the indicators that closed
/// a week, month or quarter in rojo are emailed to their goal's responsable (KpiRedAlerter), once.
/// </summary>
[AutomaticRetry(Attempts = 3)]
[DisableConcurrentExecution(timeoutInSeconds: 1800)]
public class KpisJob(KpiService kpis, KpiRedAlerter alerts, ILogger<KpisJob> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var periods = await kpis.RecalculateOpenAsync(ct);
        // With the closed periods just calculated: the indicators in rojo go to their responsables.
        var emails = await alerts.SendClosedAsync(ct);
        logger.LogInformation("KPIs: {Periods} periods calculated, {Emails} red alert email(s)", periods, emails);
    }
}

/// <summary>
/// Checks today's shifts every few minutes: a missing or incomplete checklist of the start or the end of the shift is
/// notified by email (Checklist.CorreosAviso) and in the office bell, once per shift and moment
/// (docs/03-reglas-de-negocio.md, Checklist del turno).
/// </summary>
[AutomaticRetry(Attempts = 0)]
[DisableConcurrentExecution(timeoutInSeconds: 60)]
public class ShiftChecklistJob(ShiftChecklistMonitor monitor, ILogger<ShiftChecklistJob> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var sent = await monitor.CheckAsync(ct);
        if (sent > 0)
        {
            logger.LogInformation("Shift checklist: {Count} notices sent", sent);
        }
    }
}

/// <summary>
/// The weekly fleet summary by email (docs/03-reglas-de-negocio.md, Flota, punto 12): every 15 minutes it checks whether
/// its day and hour came (Flota.ResumenDia, Flota.ResumenHora); it goes once that day per address.
/// </summary>
[AutomaticRetry(Attempts = 0)]
[DisableConcurrentExecution(timeoutInSeconds: 600)]
public class FleetSummaryJob(FleetNoticeEmailer emailer, ILogger<FleetSummaryJob> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var sent = await emailer.SendWeeklySummaryAsync(ct);
        if (sent > 0)
        {
            logger.LogInformation("Weekly fleet summary: {Count} email(s)", sent);
        }
    }
}

/// <summary>
/// The automatic optimization of the rutas (docs/03-reglas-de-negocio.md, Rutas y optimización, rule 5): orders again the
/// rutas not started whose paradas changed, optimizes today's at Ruta.OptimizacionHora with a notice in the bell, and
/// during the shift suggests a better order to Logística (RutaAutoOptimizer).
/// </summary>
[AutomaticRetry(Attempts = 0)]
[DisableConcurrentExecution(timeoutInSeconds: 120)]
public class RutaAutoOptimizeJob(RutaAutoOptimizer optimizer, ILogger<RutaAutoOptimizeJob> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var result = await optimizer.RunAsync(ct);
        if (result.Optimized + result.Reordered + result.Suggested > 0)
        {
            logger.LogInformation("Rutas: {Optimized} optimized at the daily time, {Reordered} ordered again, {Suggested} suggested order(s)",
                result.Optimized, result.Reordered, result.Suggested);
        }
    }
}
