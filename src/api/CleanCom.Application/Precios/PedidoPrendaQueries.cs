using CleanCom.Application.Common;
using CleanCom.Domain.Precios;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Precios;

/// <summary>The prendas of pedidos (Pedidos, the chofer's ruta and the invitado's seguimiento).</summary>
public static class PedidoPrendaQueries
{
    /// <summary>By pedido; a pedido without prendas is not in the dictionary.</summary>
    public static async Task<Dictionary<int, PedidoPrendasDto>> ByPedidoAsync(ICleanComDbContext db, IReadOnlyCollection<int> pedidoIds, CancellationToken ct)
    {
        if (pedidoIds.Count == 0)
        {
            return [];
        }
        var rows = await db.PedidoPrendas.AsNoTracking()
            .Where(p => pedidoIds.Contains(p.PedidoId) && p.Active)
            .OrderBy(p => p.Id)
            .Select(p => new { p.Id, p.PedidoId, p.Name, LineaName = p.LineaServicio!.Name, p.Quantity, p.Unit, p.Amount, p.ReceivedQuantity })
            .ToListAsync(ct);
        return rows.GroupBy(r => r.PedidoId).ToDictionary(g => g.Key, g =>
        {
            var items = g.Select(r => new PedidoPrendaDto(r.Name, r.LineaName, r.Quantity, r.Unit, r.Amount,
                Math.Round(r.Amount * r.Quantity, 2, MidpointRounding.AwayFromZero),
                PedidoPrendaRules.Describe(r.Name, r.Quantity, r.Unit), r.Id, r.ReceivedQuantity,
                PrendaChecklist.LineDifference(r.Unit, r.Quantity, r.ReceivedQuantity))).ToList();
            return new PedidoPrendasDto(items, items.Sum(i => i.Total), items.Sum(i => ChargeRules.LineTotal(i.Quantity, i.Received, i.Amount)));
        });
    }

    public static async Task<PedidoPrendasDto?> ForPedidoAsync(ICleanComDbContext db, int pedidoId, CancellationToken ct) =>
        (await ByPedidoAsync(db, [pedidoId], ct)).GetValueOrDefault(pedidoId);
}
