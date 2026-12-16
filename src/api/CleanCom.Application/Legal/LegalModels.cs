using CleanCom.Domain.Legal;

namespace CleanCom.Application.Legal;

/// <param name="Slug">Its path: aviso-de-privacidad or terminos-y-condiciones.</param>
/// <param name="Body">Plain text: "# " title, "## " section, "- " bullet, an empty line between paragraphs.</param>
public record LegalDocumentDto(
    int Id, LegalDocumentType Type, string Slug, int Version, string Title, string Body, bool AskAgain, DateTimeOffset PublishedAt);

/// <summary>A new version; the earlier ones stay as they were.</summary>
/// <param name="AskAgain">The invitados accept it again when they open the app (the change matters).</param>
public record PublishLegalDocumentRequest(LegalDocumentType Type, string Title, string Body, bool AskAgain);

/// <param name="DocumentIds">The versions the invitado read and accepted (the current ones).</param>
public record AcceptLegalRequest(IReadOnlyList<int> DocumentIds);
