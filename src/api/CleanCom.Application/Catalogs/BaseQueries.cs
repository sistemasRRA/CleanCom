using CleanCom.Application.Common;
using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;
using CleanCom.Domain.Routing;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Catalogs;

/// <summary>The base: its name (Leones) and where the rutas start and end.</summary>
public record BaseLugar(string Name, GeoPoint Location);

/// <summary>The base of Operación › Tiendas y bodegas (<see cref="BaseRules"/>).</summary>
public static class BaseQueries
{
    public static async Task<BaseLugar> BaseAsync(this ICleanComDbContext db, CancellationToken ct)
    {
        var lugar = await db.Lugares.AsNoTracking()
            .Where(l => l.Type == LugarType.Base && l.Active && l.Location != null)
            .OrderBy(l => l.Id)
            .Select(l => new { l.Name, l.Location })
            .FirstOrDefaultAsync(ct)
            ?? throw new DomainException("No hay una base activa con coordenadas en Operación › Tiendas y bodegas.");
        return new BaseLugar(lugar.Name, new GeoPoint(lugar.Location!.Y, lugar.Location.X));
    }
}
