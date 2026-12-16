using CleanCom.Domain.Legal;
using FluentValidation;

namespace CleanCom.Application.Legal;

public class PublishLegalDocumentValidator : AbstractValidator<PublishLegalDocumentRequest>
{
    public PublishLegalDocumentValidator()
    {
        RuleFor(x => x.Type).IsInEnum().WithName("Documento");
        RuleFor(x => x.Title).NotEmpty().MaximumLength(LegalDocuments.MaxTitle).WithName("Título");
        RuleFor(x => x.Body).NotEmpty().MaximumLength(LegalDocuments.MaxBody).WithName("Texto");
    }
}

public class AcceptLegalValidator : AbstractValidator<AcceptLegalRequest>
{
    public AcceptLegalValidator()
    {
        RuleFor(x => x.DocumentIds).NotEmpty().Must(ids => ids.Count <= 10).WithName("Documentos");
    }
}
