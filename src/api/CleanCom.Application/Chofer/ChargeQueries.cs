using CleanCom.Application.Common;
using CleanCom.Domain.Routing;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Chofer;

/// <summary>What was paid ahead (cobro anticipado): payments the chofer registered at the recolección of each pedido.</summary>
public static class ChargeQueries
{
    /// <summary>By pedido; a pedido paid nothing at its recolección is not in the dictionary.</summary>
    public static async Task<Dictionary<int, decimal>> PaidAtRecoleccionAsync(ICleanComDbContext db, IReadOnlyCollection<int> pedidoIds, CancellationToken ct)
    {
        if (pedidoIds.Count == 0)
        {
            return [];
        }
        return await db.ReferencePayments.AsNoTracking()
            .Where(c => c.Active)
            .Join(db.Paradas.Where(p => p.Active && p.Kind == ParadaKind.Recoleccion && p.State == ParadaState.Realizada
                    && p.PedidoId != null && pedidoIds.Contains(p.PedidoId.Value)),
                c => c.ParadaId, p => p.Id, (c, p) => new { PedidoId = p.PedidoId!.Value, c.Amount })
            .GroupBy(x => x.PedidoId)
            .Select(g => new { g.Key, Sum = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
    }
}
