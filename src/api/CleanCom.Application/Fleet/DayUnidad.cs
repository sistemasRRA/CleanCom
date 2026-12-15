using CleanCom.Application.Common;
using CleanCom.Domain.Fleet;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Fleet;

/// <summary>
/// The unidad of a ruta on a day (docs/03-reglas-de-negocio.md, Flota): the one the office assigned, else the usual
/// unidad of the day's chofer (<see cref="FleetRules.DayUnidad"/>). Starting the shift fixes it in the day.
/// </summary>
public static class DayUnidad
{
    /// <param name="rutaDiaId">The day itself, which does not count as "another ruta" (null when it does not exist yet).</param>
    public static async Task<(int? UnidadId, bool IsUsual)> ResolveAsync(
        ICleanComDbContext db, int? assigned, int? operadorId, DateOnly date, int? rutaDiaId, CancellationToken ct)
    {
        if (assigned is not null || operadorId is null)
        {
            return (assigned, false);
        }
        var usual = await db.Operadores.AsNoTracking().Where(o => o.Id == operadorId).Select(o => o.UsualUnidadId).FirstOrDefaultAsync(ct);
        if (usual is null)
        {
            return (null, false);
        }
        var inService = await db.Unidades.AsNoTracking().AnyAsync(u => u.Id == usual && u.Active && u.State == UnidadState.Activa, ct);
        var taken = await db.RutaDias.AsNoTracking().AnyAsync(d => d.Date == date && d.UnidadId == usual && d.Id != rutaDiaId, ct);
        var unidadId = FleetRules.DayUnidad(null, usual, inService, taken);
        return (unidadId, unidadId is not null);
    }
}
