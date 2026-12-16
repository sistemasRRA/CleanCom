using FluentValidation;

namespace CleanCom.Application.Precios;

public class SavePreciosValidator : AbstractValidator<SavePreciosRequest>
{
    public SavePreciosValidator()
    {
        RuleFor(x => x.Groups).NotNull().WithMessage("Falta la lista de precios.");
        RuleFor(x => x.Groups)
            .Must(g => g.Select(x => x.Name.Trim().ToLowerInvariant()).Distinct().Count() == g.Count)
            .When(x => x.Groups is not null && x.Groups.All(g => g.Name is not null))
            .WithMessage("Hay dos grupos con el mismo nombre.");
        RuleFor(x => x.Note).MaximumLength(500).WithName("Nota al final de cada cotización");
        RuleForEach(x => x.Groups).ChildRules(group =>
        {
            group.RuleFor(g => g.Name).NotEmpty().MaximumLength(100).WithName("Nombre del grupo");
            group.RuleFor(g => g.Icon).MaximumLength(16).WithName("Ícono");
            group.RuleFor(g => g.Items).NotNull().WithMessage("Faltan las prendas del grupo.");
            group.RuleForEach(g => g.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.Name).NotEmpty().MaximumLength(150).WithName("Prenda");
                item.RuleFor(i => i.Amount).GreaterThan(0).LessThanOrEqualTo(100_000)
                    .WithMessage(i => $"El precio de {i.Name} debe ser mayor a $0 y hasta $100,000.");
                item.RuleFor(i => i.Unit).IsInEnum().WithName("Unidad");
            });
        });
    }
}
