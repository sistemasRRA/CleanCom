using FluentValidation;

namespace CleanCom.Application.Access;

public class ForgotPasswordValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(256).WithName("Usuario o correo");
    }
}

public class ResetForgottenPasswordValidator : AbstractValidator<ResetForgottenPasswordRequest>
{
    public ResetForgottenPasswordValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(100).WithMessage("La liga no está completa. Ábrela de nuevo desde el correo.");
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.");
    }
}
