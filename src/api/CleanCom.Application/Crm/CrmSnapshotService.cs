using CleanCom.Application.Common;
using CleanCom.Application.Operations;
using CleanCom.Domain.Crm;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Crm;

/// <summary>
/// Keeps the saved CRM status (<see cref="CrmSnapshot"/>) up to date with <see cref="CrmRules"/>. Before the CRM
/// reads, only the stale ones are evaluated again: evaluated on another day, or before a change to the invitado, their
/// pedidos or addresses, the zonas and their visit days, the rutas or the CRM settings (all have their change date).
/// The nightly job evaluates everyone at the start of the day, so the first read of the day does not pay for it.
/// </summary>
public class CrmSnapshotService(ICleanComDbContext db, ISettingService settings, IBusinessClock clock)
{
    private static readonly string[] CrmSettings = [SettingKeys.CrmNewDays, SettingKeys.CrmInactiveDays, SettingKeys.CrmAtRiskFactor];

    // One API process: requests and the nightly job do not evaluate the same invitados at the same time.
    private static readonly SemaphoreSlim Refreshing = new(1, 1);

    /// <summary>Evaluates again the stale snapshots (of everyone, or only of <paramref name="onlyId"/>) and saves them.</summary>
    /// <returns>How many were evaluated.</returns>
    public async Task<int> RefreshAsync(int? onlyId, CancellationToken ct)
    {
        await Refreshing.WaitAsync(ct);
        try
        {
            // Taken before reading: a change saved while evaluating leaves the snapshot stale for the next read.
            var evaluatedAt = clock.UtcNow;
            // One invitado (the ficha): evaluated right away, it is cheap.
            List<int> stale = onlyId is { } id ? [id] : await StaleIdsAsync(evaluatedAt, ct);
            if (stale.Count == 0)
            {
                return 0;
            }

            // Everyone stale (a new day, or a zona or setting changed): read it all at once rather than by ids.
            var everyone = onlyId is null && stale.Count == await db.Invitados.CountAsync(i => i.Active, ct);
            var evaluated = await EvaluateAsync(everyone ? null : stale, evaluatedAt, ct);
            await SaveAsync(evaluated, ct);
            return evaluated.Count;
        }
        finally
        {
            Refreshing.Release();
        }
    }

    /// <summary>
    /// Active invitados whose snapshot is missing or stale, in set-based queries (a per-invitado check against every
    /// table does not scale): (1) the last change to what affects everyone (zonas, their visit days, rutas, CRM
    /// settings) makes stale every snapshot evaluated before it or on another day; (2) the invitados, addresses and
    /// pedidos changed after the oldest snapshot are grouped by invitado and compared with that invitado's snapshot.
    /// </summary>
    private async Task<List<int>> StaleIdsAsync(DateTimeOffset now, CancellationToken ct)
    {
        var today = clock.Today;
        var global = await db.Zonas.Select(z => z.ModifiedAt ?? z.CreatedAt)
            .Concat(db.ZonaVisitDays.Select(v => v.ModifiedAt ?? v.CreatedAt))
            .Concat(db.Rutas.Select(r => r.ModifiedAt ?? r.CreatedAt))
            .Concat(db.Settings.Where(c => CrmSettings.Contains(c.Key) && c.EffectiveFrom <= now).Select(c => c.EffectiveFrom))
            .MaxAsync(t => (DateTimeOffset?)t, ct) ?? DateTimeOffset.MinValue;

        var snapshots = db.CrmSnapshots.AsNoTracking();
        var oldest = snapshots.Min(s => (DateTimeOffset?)s.EvaluatedAt) ?? DateTimeOffset.MinValue;
        // Changes since the oldest snapshot (ModifiedAt is never before CreatedAt, so either column past it counts).
        var changes = db.Invitados.Where(i => i.CreatedAt > oldest || i.ModifiedAt > oldest)
                .Select(i => new { InvitadoId = i.Id, At = i.ModifiedAt ?? i.CreatedAt })
            .Concat(db.Addresses.Where(d => d.CreatedAt > oldest || d.ModifiedAt > oldest)
                .Select(d => new { d.InvitadoId, At = d.ModifiedAt ?? d.CreatedAt }))
            .Concat(db.Pedidos.Where(p => p.CreatedAt > oldest || p.ModifiedAt > oldest)
                .Select(p => new { p.InvitadoId, At = p.ModifiedAt ?? p.CreatedAt }))
            .GroupBy(c => c.InvitadoId)
            .Select(g => new { InvitadoId = g.Key, At = g.Max(c => c.At) });

        var stale = snapshots.Where(s => s.EvaluatedOn != today || s.EvaluatedAt < global).Select(s => s.InvitadoId)
            .Concat(from c in changes
                    join s in snapshots on c.InvitadoId equals s.InvitadoId
                    where c.At > s.EvaluatedAt
                    select s.InvitadoId)
            .Concat(db.Invitados.Where(i => !snapshots.Any(s => s.InvitadoId == i.Id)).Select(i => i.Id));
        return await db.Invitados.AsNoTracking()
            .Where(i => i.Active && stale.Contains(i.Id))
            .Select(i => i.Id)
            .ToListAsync(ct);
    }

    /// <summary>Evaluates with <see cref="CrmRules"/> the given invitados (null: every active one), without saving.</summary>
    public async Task<IReadOnlyList<CrmSnapshot>> EvaluateAsync(IReadOnlyCollection<int>? ids, DateTimeOffset evaluatedAt, CancellationToken ct)
    {
        var today = clock.Today;
        var thresholds = new CrmThresholds(
            await settings.GetIntegerAsync(SettingKeys.CrmNewDays, ct),
            await settings.GetIntegerAsync(SettingKeys.CrmInactiveDays, ct),
            await settings.GetDecimalAsync(SettingKeys.CrmAtRiskFactor, ct));

        var invitados = db.Invitados.AsNoTracking().Where(i => i.Active);
        var pedidos = db.Pedidos.AsNoTracking().Where(p => p.Active && p.Etapa != PedidoEtapa.Cancelado);
        if (ids is not null)
        {
            // One parameter: EF sends the ids as JSON, whatever their number.
            invitados = invitados.Where(i => ids.Contains(i.Id));
            pedidos = pedidos.Where(p => ids.Contains(p.InvitadoId));
        }

        var people = await invitados
            .Select(i => new
            {
                i.Id,
                i.FixedFrequencyDays,
                // First active address with a zona: the one the CRM uses for the visit days.
                Address = i.Addresses.Where(d => d.Active).OrderBy(d => d.ZonaId == null).ThenBy(d => d.Id)
                    .Select(d => new { d.Neighborhood, d.ZonaId })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);
        var zonas = await db.Zonas.AsNoTracking().Include(z => z.Ruta).Include(z => z.VisitDays)
            .Include(z => z.ZonaNucleo!).ThenInclude(n => n.VisitDays)
            .ToDictionaryAsync(z => z.Id, ct);
        var byInvitado = (await pedidos.Select(p => new { p.InvitadoId, p.RecoleccionDate }).ToListAsync(ct))
            .ToLookup(s => s.InvitadoId, s => s.RecoleccionDate);

        return people.Select(p =>
        {
            var zona = p.Address?.ZonaId is { } zonaId && zonas.TryGetValue(zonaId, out var z) ? z : null;
            IReadOnlyCollection<DayOfWeek> visitDays = zona?.EffectiveVisitDays() ?? [];
            var dates = byInvitado[p.Id].ToList();
            var e = CrmRules.Evaluate(dates, today, CrmRules.NextVisitDay(today.AddDays(1), visitDays), thresholds, p.FixedFrequencyDays);
            return new CrmSnapshot
            {
                InvitadoId = p.Id,
                Status = e.Status,
                Why = e.Why.Length > 500 ? e.Why[..500] : e.Why,
                ServiceCount = e.ServiceCount,
                FrequencyDays = e.FrequencyDays,
                LastService = e.LastService,
                LeTocaDate = e.LeTocaDate,
                SuggestedVisit = e.LeTocaDate is { } leToca
                    ? CrmRules.NextVisitDay(leToca > today ? leToca : today.AddDays(1), visitDays)
                    : null,
                NextRecoleccion = dates.Where(d => d > today).Order().Cast<DateOnly?>().FirstOrDefault(),
                RutaId = zona?.RutaId,
                RutaCode = zona?.Ruta?.Code,
                ZonaCode = zona?.Code,
                Neighborhood = p.Address?.Neighborhood,
                VisitDays = CrmSnapshot.Mask(visitDays),
                EvaluatedOn = today,
                EvaluatedAt = evaluatedAt,
            };
        }).ToList();
    }

    /// <summary>Saved in blocks, so each transaction is short and the CRM can be read meanwhile.</summary>
    private const int SaveBlock = 500;

    private async Task SaveAsync(IReadOnlyList<CrmSnapshot> evaluated, CancellationToken ct)
    {
        foreach (var block in evaluated.Chunk(SaveBlock))
        {
            var ids = block.Select(s => s.InvitadoId).ToList();
            var saved = await db.CrmSnapshots.Where(s => ids.Contains(s.InvitadoId)).ToDictionaryAsync(s => s.InvitadoId, ct);
            foreach (var s in block)
            {
                if (saved.TryGetValue(s.InvitadoId, out var row))
                {
                    row.CopyFrom(s);
                }
                else
                {
                    db.CrmSnapshots.Add(s);
                }
            }
            await db.SaveChangesAsync(ct);
        }
    }
}
