using System.Data.Common;
using CleanCom.Application.Common;
using CleanCom.Domain.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CleanCom.Infrastructure.Persistence;

/// <summary>
/// Tells the office (hub "operacion", event "rutas") which rutas del día changed on every save that adds, changes or
/// deactivates a <see cref="Parada"/> or changes a <see cref="RutaDia"/>, whoever made it: another user ordering by
/// hand, Optimizar, the agenda, the chofer's app or a job. The screen Rutas reloads that day, so nobody keeps working on
/// an old order. Inside a transaction it waits for the commit (a rollback sends nothing), so the reload reads the new
/// plan. Changes made with ExecuteUpdate or the bulk inserter are not seen; those show on the next reload.
/// A failure to notify is logged and never fails the save.
/// </summary>
public class RutaChangeInterceptor(IServiceProvider services, ILogger<RutaChangeInterceptor> logger) : SaveChangesInterceptor, IDbTransactionInterceptor
{
    /// <summary>Rutas del día changed by saves already done and not yet sent (waiting for the commit).</summary>
    private readonly HashSet<int> pending = [];

    /// <summary>Of the save in progress: the ids known before it and the entries added, whose id comes with the save.</summary>
    private readonly HashSet<int> saving = [];
    private readonly List<EntityEntry> added = [];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capture(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Capture(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (Saved(eventData.Context) is { } context)
        {
            NotifyAsync(context, CancellationToken.None).GetAwaiter().GetResult();
        }
        return result;
    }

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (Saved(eventData.Context) is { } context)
        {
            await NotifyAsync(context, cancellationToken);
        }
        return result;
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => Forget();

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget();
        return Task.CompletedTask;
    }

    public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
    {
        if (eventData.Context is { } context)
        {
            NotifyAsync(context, CancellationToken.None).GetAwaiter().GetResult();
        }
    }

    public async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context)
        {
            await NotifyAsync(context, cancellationToken);
        }
    }

    public void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) => pending.Clear();

    public Task TransactionRolledBackAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        pending.Clear();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Adds to what is being saved, never clears it: the bitácora (<see cref="ChangeLogInterceptor"/>) saves again
    /// inside the save, before this one hears it ended.
    /// </summary>
    private void Capture(DbContext? context)
    {
        if (context is null)
        {
            return;
        }
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }
            switch (entry.Entity)
            {
                case Parada or RutaDia when entry.State == EntityState.Added:
                    added.Add(entry);
                    break;
                case Parada parada:
                    saving.Add(parada.RutaDiaId);
                    // Moved to another ruta: the one it left changes too.
                    if (entry.Property(nameof(Parada.RutaDiaId)).OriginalValue is int before)
                    {
                        saving.Add(before);
                    }
                    break;
                case RutaDia rutaDia:
                    saving.Add(rutaDia.Id);
                    break;
            }
        }
    }

    /// <summary>Keeps what the save changed; returns the context when it can be sent now (no transaction open).</summary>
    private DbContext? Saved(DbContext? context)
    {
        foreach (var entry in added)
        {
            saving.Add(entry.Entity switch { Parada p => p.RutaDiaId, RutaDia d => d.Id, _ => 0 });
        }
        pending.UnionWith(saving.Where(id => id > 0));
        Forget();
        return context is not null && context.Database.CurrentTransaction is null && pending.Count > 0 ? context : null;
    }

    private void Forget()
    {
        saving.Clear();
        added.Clear();
    }

    private async Task NotifyAsync(DbContext context, CancellationToken ct)
    {
        if (pending.Count == 0)
        {
            return;
        }
        var ids = pending.Order().ToList();
        pending.Clear();
        if (services.GetService<IOperacionNotifier>() is not { } notifier)
        {
            return;
        }
        try
        {
            var dates = context.ChangeTracker.Entries<RutaDia>().Where(e => ids.Contains(e.Entity.Id)).ToDictionary(e => e.Entity.Id, e => e.Entity.Date);
            var missing = ids.Where(id => !dates.ContainsKey(id)).ToList();
            if (missing.Count > 0)
            {
                foreach (var d in await context.Set<RutaDia>().AsNoTracking().Where(d => missing.Contains(d.Id)).Select(d => new { d.Id, d.Date }).ToListAsync(ct))
                {
                    dates[d.Id] = d.Date;
                }
            }
            await notifier.RutasAsync(new RutasChangedDto(dates.Values.Distinct().Order().ToList(), ids), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not tell the office that rutas del día {RutaDiaIds} changed", ids);
        }
    }
}
