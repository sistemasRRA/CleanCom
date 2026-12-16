using FluentValidation;

namespace CleanCom.Application.Access;

public class SendCodeValidator : AbstractValidator<SendCodeRequest>
{
    public SendCodeValidator()
    {
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20).WithName("Celular");
    }
}

public class VerifyCodeValidator : AbstractValidator<VerifyCodeRequest>
{
    public VerifyCodeValidator()
    {
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20).WithName("Celular");
        RuleFor(x => x.Code).NotEmpty().MaximumLength(10).WithName("Código");
        RuleFor(x => x.Campaign).MaximumLength(100).WithName("Campaña");
    }
}

public class PinLoginValidator : AbstractValidator<PinLoginRequest>
{
    public PinLoginValidator()
    {
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20).WithName("Celular");
        RuleFor(x => x.Pin).NotEmpty().MaximumLength(10).WithName("PIN");
    }
}

public class SavePinValidator : AbstractValidator<SavePinRequest>
{
    public SavePinValidator()
    {
        RuleFor(x => x.NewPin).NotEmpty().MaximumLength(10).WithName("PIN nuevo");
        RuleFor(x => x.CurrentPin).MaximumLength(10).WithName("PIN actual");
    }
}

public class CheckPinValidator : AbstractValidator<CheckPinRequest>
{
    public CheckPinValidator()
    {
        RuleFor(x => x.Pin).NotEmpty().MaximumLength(10).WithName("PIN");
    }
}
