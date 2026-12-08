using CleanCom.Api.Common;
using CleanCom.Application.Common;
using CleanCom.Jobs;
using Hangfire;
using Hangfire.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

/// <summary>A nightly job and how its last run went. Times in UTC.</summary>
/// <param name="LastState">Hangfire state of the last run: Succeeded, Failed, Processing, Enqueued, Scheduled (waiting to retry), Deleted.</param>
/// <param name="LastStateLabel">The state in Spanish, for the screen.</param>
public sealed record ProcesoDto(
    string Id,
    string Name,
    string Description,
    string Schedule,
    DateTimeOffset? LastRun,
    string? LastState,
    string? LastStateLabel,
    DateTimeOffset? NextRun);

/// <summary>The link that opens the dashboard: relative to the API's address, valid for one minute.</summary>
public sealed record ProcesosPanelDto(string Path);

/// <summary>
/// Usuarios › Procesos: the nightly jobs that run in Hangfire (CRM status, paradas fijas, fleet notices, KPIs). SuperUser and
/// Administración only, like the dashboard.
/// </summary>
[ApiController]
[Route("procesos")]
[Tags("Procesos")]
[Authorize(Policies.Administrators)]
public class ProcesosController(JobStorage storage, IRecurringJobManager recurring, ProcesosAccess access) : ControllerBase
{
    [HttpGet]
    public IReadOnlyList<ProcesoDto> List()
    {
        using var connection = storage.GetConnection();
        var saved = connection.GetRecurringJobs([.. RecurringJobs.All.Select(j => j.Id)]).ToDictionary(j => j.Id);
        return [.. RecurringJobs.All.Select(j =>
        {
            var job = saved.GetValueOrDefault(j.Id);
            var state = job?.LastJobState;
            return new ProcesoDto(
                j.Id,
                j.Name,
                j.Description,
                j.Schedule,
                Utc(job?.LastExecution),
                state,
                state is null ? null : StateLabel(state),
                Utc(job?.NextExecution));
        })];
    }

    /// <summary>Runs the job now, besides its night (for example after fixing what made it fail).</summary>
    [HttpPost("{id}/ejecutar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Run(string id)
    {
        if (RecurringJobs.Find(id) is null)
        {
            throw new NotFoundException("No existe ese proceso.");
        }
        using (var connection = storage.GetConnection())
        {
            // Not registered yet: the API registers the jobs when it starts, where jobs run (Jobs:Run).
            if (connection.GetRecurringJobs([id]).All(j => j.Removed))
            {
                throw new ConflictException("El proceso todavía no está programado. Revisa que el API corra los procesos.");
            }
        }
        recurring.Trigger(id);
        return NoContent();
    }

    /// <summary>A one-minute link to open the Hangfire dashboard in a new tab (see BackgroundJobs.MapProcesosDashboard).</summary>
    [HttpPost("panel")]
    public ProcesosPanelDto Panel()
    {
        var userId = User.GetUserId() ?? throw new UnauthorizedException("Inicia sesión.");
        return new ProcesosPanelDto($"{ProcesosAccess.DashboardPath}/acceso?ticket={Uri.EscapeDataString(access.Ticket(userId))}");
    }

    private static DateTimeOffset? Utc(DateTime? value) =>
        value is { } v ? new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)) : null;

    private static string StateLabel(string state) => state switch
    {
        "Succeeded" => "Terminó bien",
        "Failed" => "Falló",
        "Processing" => "Corriendo",
        "Enqueued" => "En espera",
        "Scheduled" => "Por reintentar",
        "Deleted" => "Cancelado",
        "Awaiting" => "En espera",
        _ => state,
    };
}
