using CleanCom.Application.Common;
using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Catalogs;

/// <summary>
/// Operación › Formas de pago (docs/03-reglas-de-negocio.md, Cobro): the formas de pago of the reference charges, the
/// corte de caja and the promotions. Never deleted: one taken out is marked inactive and keeps what was recorded.
/// </summary>
public class FormaPagoService(ICleanComDbContext db, IValidator<SaveFormaPagoRequest> validator)
{
    /// <summary>In their order; with <paramref name="activeOnly"/>, only the ones that can be used now.</summary>
    public async Task<IReadOnlyList<FormaPagoDto>> ListAsync(bool activeOnly, CancellationToken ct) =>
        await db.FormasPago.AsNoTracking()
            .Where(f => !activeOnly || f.Active)
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Id)
            .Select(f => new FormaPagoDto(f.Id, f.Name, f.SortOrder, f.Active))
            .ToListAsync(ct);

    public async Task<FormaPagoDto> SaveAsync(int? id, SaveFormaPagoRequest r, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(r, ct);
        var forma = id is null
            ? new FormaPago()
            : await db.FormasPago.FirstOrDefaultAsync(f => f.Id == id, ct) ?? throw new NotFoundException($"La forma de pago {id} no existe.");
        var name = r.Name.Trim();
        if (r.Active && await db.FormasPago.AnyAsync(f => f.Name == name && f.Active && f.Id != forma.Id, ct))
        {
            throw new ConflictException($"Ya existe la forma de pago \"{name}\".");
        }
        forma.Name = name;
        forma.SortOrder = r.SortOrder;
        forma.Active = r.Active;
        if (id is null)
        {
            db.FormasPago.Add(forma);
        }
        await db.SaveChangesAsync(ct);
        return new FormaPagoDto(forma.Id, forma.Name, forma.SortOrder, forma.Active);
    }

    /// <summary>The names by id, of every forma (also the inactive ones, for what was already recorded).</summary>
    public static async Task<Dictionary<int, string>> NamesAsync(ICleanComDbContext db, CancellationToken ct) =>
        await db.FormasPago.AsNoTracking().ToDictionaryAsync(f => f.Id, f => f.Name, ct);

    /// <summary>Throws unless every id is an active forma de pago (new payments and declarations).</summary>
    public static async Task EnsureActiveAsync(ICleanComDbContext db, IEnumerable<int> ids, CancellationToken ct)
    {
        var wanted = ids.Distinct().ToList();
        if (wanted.Count == 0)
        {
            return;
        }
        var active = await db.FormasPago.CountAsync(f => wanted.Contains(f.Id) && f.Active, ct);
        if (active != wanted.Count)
        {
            throw new DomainException("La forma de pago no existe o ya no se usa (Operación › Formas de pago).");
        }
    }
}

public class SaveFormaPagoValidator : AbstractValidator<SaveFormaPagoRequest>
{
    public SaveFormaPagoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50).WithName("Nombre");
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 10_000).WithName("Orden");
    }
}
