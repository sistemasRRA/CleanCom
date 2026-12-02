using CleanCom.Application.Crm;
using CleanCom.Domain.Time;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CleanCom.Jobs;

/// <summary>
/// Evaluates the CRM status of every invitado for the new day (docs/03-reglas-de-negocio.md, CRM): once when the API
/// starts and every night at <see cref="RunAt"/> Mexico City time, so the first one to open the CRM or the home does not
/// wait for it. The CRM also evaluates on read whatever is stale, so a missed run only makes that first read slower.
/// Moves to Hangfire with the other nightly jobs.
/// </summary>
public class CrmNightlyJob(IServiceScopeFactory scopes, IBusinessClock clock, ILogger<CrmNightlyJob> logger) : BackgroundService
{
    public static readonly TimeOnly RunAt = new(0, 5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RunOnceAsync(stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = BusinessTime.ToUtc(clock.Today.AddDays(1), RunAt) - clock.UtcNow;
            try
            {
                await Task.Delay(wait > TimeSpan.Zero ? wait : TimeSpan.FromMinutes(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            await RunOnceAsync(stoppingToken);
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var evaluated = await scope.ServiceProvider.GetRequiredService<CrmSnapshotService>().RefreshAsync(null, ct);
            logger.LogInformation("CRM status: {Count} invitados evaluated", evaluated);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            // A failure (database down, for example) must not stop the API; the CRM evaluates on read anyway.
            logger.LogError(ex, "CRM status evaluation failed");
        }
    }
}
