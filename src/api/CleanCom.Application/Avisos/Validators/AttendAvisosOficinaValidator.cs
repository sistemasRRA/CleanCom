using FluentValidation;

namespace CleanCom.Application.Avisos;

public class AttendAvisosOficinaValidator : AbstractValidator<AttendAvisosOficinaRequest>
{
    public AttendAvisosOficinaValidator()
    {
        RuleFor(x => x.Ids).NotEmpty().WithName("Avisos");
        RuleFor(x => x.Ids.Count).LessThanOrEqualTo(100).WithName("Avisos").When(x => x.Ids is not null)
            .WithMessage("Se pueden marcar hasta 100 avisos a la vez.");
    }
}
