using CleanCom.Application.Common;
using CleanCom.Domain.Routing;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Checklist;

/// <summary>
/// Operación › Checklist del chofer: the points the chofer checks, with a photo, when starting and closing the shift
/// (docs/03-reglas-de-negocio.md, Checklist del turno). Never deleted: a point taken out is marked inactive.
/// </summary>
public class ChecklistItemService(ICleanComDbContext db, IValidator<SaveChecklistItemRequest> validator)
{
    public async Task<IReadOnlyList<ChecklistItemDto>> ListAsync(bool activeOnly, CancellationToken ct) =>
        await db.ChecklistItems.AsNoTracking()
            .Where(i => !activeOnly || i.Active)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.Id)
            .Select(i => ToDto(i))
            .ToListAsync(ct);

    public async Task<ChecklistItemDto> SaveAsync(int? id, SaveChecklistItemRequest r, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(r, ct);
        var item = id is null
            ? new ChecklistItem()
            : await db.ChecklistItems.FirstOrDefaultAsync(i => i.Id == id, ct) ?? throw new NotFoundException($"El punto {id} del checklist no existe.");
        var name = r.Name.Trim();
        if (r.Active && await db.ChecklistItems.AnyAsync(i => i.Name == name && i.Active && i.Id != item.Id, ct))
        {
            throw new ConflictException($"Ya existe el punto \"{name}\" en el checklist.");
        }
        item.Name = name;
        item.Hint = string.IsNullOrWhiteSpace(r.Hint) ? null : r.Hint.Trim();
        item.SortOrder = r.SortOrder;
        item.RequiresPhoto = r.RequiresPhoto;
        item.Camera = r.Camera;
        item.AtStart = r.AtStart;
        item.AtEnd = r.AtEnd;
        item.Active = r.Active;
        if (id is null)
        {
            db.ChecklistItems.Add(item);
        }
        await db.SaveChangesAsync(ct);
        return ToDto(item);
    }

    private static ChecklistItemDto ToDto(ChecklistItem i) =>
        new(i.Id, i.Name, i.Hint, i.SortOrder, i.RequiresPhoto, i.Camera, i.AtStart, i.AtEnd, i.Active);
}

public class SaveChecklistItemValidator : AbstractValidator<SaveChecklistItemRequest>
{
    public SaveChecklistItemValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithName("Punto");
        RuleFor(x => x.Hint).MaximumLength(200).WithName("Ayuda");
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 10_000).WithName("Orden");
        RuleFor(x => x.Camera).IsInEnum().WithName("Cámara");
        RuleFor(x => x).Must(x => x.AtStart || x.AtEnd)
            .WithMessage("Marca si el punto se pide al iniciar el turno, al cerrarlo o en los dos.");
    }
}
