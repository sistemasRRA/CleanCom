using CleanCom.Application.Common;
using CleanCom.Domain.People;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Access;

public class OperadorService(ICleanComDbContext db, IValidator<SaveOperadorRequest> validator)
{
    public async Task<IReadOnlyList<OperadorDto>> ListAsync(bool includeInactive, CancellationToken ct) =>
        await db.Operadores.AsNoTracking()
            .Where(o => includeInactive || o.Active)
            .OrderBy(o => o.Name)
            .Select(o => new OperadorDto(o.Id, o.Name, o.Phone, o.UsualRutaId, o.Active, o.UserId, o.UsualUnidadId))
            .ToListAsync(ct);

    public async Task<OperadorDto> SaveAsync(int? id, SaveOperadorRequest r, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(r, ct);
        if (r.UsualRutaId is { } rutaId && !await db.Rutas.AnyAsync(x => x.Id == rutaId, ct))
        {
            throw new NotFoundException($"La ruta {rutaId} no existe.");
        }
        await EnsureUsualUnidadAsync(db, r.UsualUnidadId, id, ct);

        var operador = id is null ? new Operador() : await db.Operadores.FindAsync([id], ct) ?? throw new NotFoundException($"El operador {id} no existe.");
        operador.Name = r.Name.Trim();
        operador.Phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();
        operador.UsualRutaId = r.UsualRutaId;
        operador.UsualUnidadId = r.UsualUnidadId;
        operador.Active = r.Active;
        if (id is null)
        {
            db.Operadores.Add(operador);
        }
        await db.SaveChangesAsync(ct);
        return new OperadorDto(operador.Id, operador.Name, operador.Phone, operador.UsualRutaId, operador.Active, operador.UserId, operador.UsualUnidadId);
    }

    /// <summary>
    /// A usual unidad exists and is active, and is the usual one of a single active chofer: two choferes cannot count on
    /// the same unidad every day.
    /// </summary>
    public static async Task EnsureUsualUnidadAsync(ICleanComDbContext db, int? unidadId, int? operadorId, CancellationToken ct)
    {
        if (unidadId is null)
        {
            return;
        }
        var unidad = await db.Unidades.AsNoTracking().FirstOrDefaultAsync(u => u.Id == unidadId && u.Active, ct)
            ?? throw new NotFoundException($"La unidad {unidadId} no existe o está dada de baja.");
        var other = await db.Operadores.AsNoTracking()
            .Where(o => o.Active && o.UsualUnidadId == unidadId && o.Id != operadorId).Select(o => o.Name).FirstOrDefaultAsync(ct);
        if (other is not null)
        {
            throw new ConflictException($"La unidad {unidad.Plate} ya es la unidad habitual de {other}.");
        }
    }
}
