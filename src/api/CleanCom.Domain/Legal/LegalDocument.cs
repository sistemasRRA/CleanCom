using CleanCom.Domain.Common;

namespace CleanCom.Domain.Legal;

public enum LegalDocumentType
{
    AvisoPrivacidad,
    TerminosCondiciones,
}

/// <summary>
/// One published version of the aviso de privacidad or the términos y condiciones (docs/03-reglas-de-negocio.md,
/// Documentos legales). A version is never edited: a change is published as a new version. The body is plain text with
/// a few marks: "# " title, "## " section, "- " bullet and an empty line between paragraphs.
/// </summary>
public class LegalDocument : Entity
{
    public LegalDocumentType Type { get; set; }
    /// <summary>1, 2, 3… per type.</summary>
    public int Version { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    /// <summary>
    /// The invitados accept it again: the change matters (new purposes, data or conditions). A fixed typo does not ask
    /// again. The first version is always accepted.
    /// </summary>
    public bool AskAgain { get; set; }
}

/// <summary>An invitado accepted a version: when, and from where (App).</summary>
public class LegalAcceptance : Entity
{
    public int InvitadoId { get; set; }
    public int LegalDocumentId { get; set; }
    public LegalDocument? LegalDocument { get; set; }
    public DateTimeOffset AcceptedAt { get; set; }
}

public static class LegalDocuments
{
    public const int MaxTitle = 150;
    public const int MaxBody = 100_000;

    /// <summary>The path of each document in the API and in the public web pages.</summary>
    public static string Slug(LegalDocumentType type) => type switch
    {
        LegalDocumentType.AvisoPrivacidad => "aviso-de-privacidad",
        _ => "terminos-y-condiciones",
    };

    public static LegalDocumentType? FromSlug(string? slug) =>
        Enum.GetValues<LegalDocumentType>().Cast<LegalDocumentType?>().FirstOrDefault(t => Slug(t!.Value) == slug);

    public static string Name(LegalDocumentType type) => type switch
    {
        LegalDocumentType.AvisoPrivacidad => "Aviso de privacidad",
        _ => "Términos y condiciones",
    };

    /// <summary>The newest version of each type.</summary>
    public static IReadOnlyList<LegalDocument> Current(IEnumerable<LegalDocument> all) =>
        all.GroupBy(d => d.Type).Select(g => g.MaxBy(d => d.Version)!).OrderBy(d => d.Type).ToList();

    /// <summary>
    /// The documents the invitado must accept now: for each type, the current version when the invitado has not
    /// accepted it nor any version after the last one that asks again. Example: accepted v1; v2 fixes a typo (does not ask
    /// again) → nothing pending; v3 changes the purposes (asks again) → v3 pending.
    /// </summary>
    public static IReadOnlyList<LegalDocument> Pending(IEnumerable<LegalDocument> all, IEnumerable<int> acceptedDocumentIds)
    {
        var documents = all.ToList();
        var accepted = acceptedDocumentIds.ToHashSet();
        var pending = new List<LegalDocument>();
        foreach (var group in documents.GroupBy(d => d.Type).OrderBy(g => g.Key))
        {
            var current = group.MaxBy(d => d.Version)!;
            var mustAcceptFrom = group.Where(d => d.AskAgain || d.Version == 1).Select(d => d.Version).DefaultIfEmpty(1).Max();
            if (!group.Any(d => d.Version >= mustAcceptFrom && accepted.Contains(d.Id)))
            {
                pending.Add(current);
            }
        }
        return pending;
    }

    /// <summary>Throws, in Spanish, when a version cannot be published: no title or no text, or too long.</summary>
    public static void EnsureCanPublish(string? title, string? body)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > MaxTitle)
        {
            throw new DomainException($"Escribe el título (hasta {MaxTitle} caracteres).");
        }
        if (string.IsNullOrWhiteSpace(body) || body.Length > MaxBody)
        {
            throw new DomainException("Escribe el texto del documento.");
        }
    }
}
