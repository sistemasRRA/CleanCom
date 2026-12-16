using CleanCom.Domain.Common;
using CleanCom.Domain.Legal;

namespace CleanCom.Tests.Legal;

/// <summary>
/// Documentos legales (docs/03-reglas-de-negocio.md): versions per type, and what an invitado has to accept again.
/// </summary>
public class LegalDocumentsTests
{
    private static LegalDocument Doc(int id, LegalDocumentType type, int version, bool askAgain = false) =>
        new() { Id = id, Type = type, Version = version, Title = "t", Body = "b", AskAgain = askAgain };

    private const LegalDocumentType Aviso = LegalDocumentType.AvisoPrivacidad;
    private const LegalDocumentType Terminos = LegalDocumentType.TerminosCondiciones;

    [Fact]
    public void A_new_invitado_accepts_the_current_version_of_each_document()
    {
        var all = new[] { Doc(1, Aviso, 1), Doc(2, Terminos, 1) };

        Assert.Equal([1, 2], LegalDocuments.Pending(all, []).Select(d => d.Id));
        Assert.Empty(LegalDocuments.Pending(all, [1, 2]));
    }

    [Fact]
    public void A_fixed_typo_does_not_ask_again_but_a_change_that_matters_does()
    {
        // Accepted v1; v2 fixes a typo → nothing pending; v3 changes the purposes → v3 pending.
        var v2 = new[] { Doc(1, Aviso, 1), Doc(2, Aviso, 2) };
        Assert.Empty(LegalDocuments.Pending(v2, [1]));

        var v3 = new[] { Doc(1, Aviso, 1), Doc(2, Aviso, 2), Doc(3, Aviso, 3, askAgain: true) };
        Assert.Equal(3, Assert.Single(LegalDocuments.Pending(v3, [1])).Id);
        Assert.Empty(LegalDocuments.Pending(v3, [1, 3]));
    }

    [Fact]
    public void Who_signs_up_after_a_typo_fix_accepts_the_newest_version()
    {
        var all = new[] { Doc(1, Aviso, 1), Doc(2, Aviso, 2) };

        Assert.Equal(2, Assert.Single(LegalDocuments.Pending(all, [])).Id);
        Assert.Empty(LegalDocuments.Pending(all, [2]));
    }

    [Fact]
    public void Each_document_has_its_path()
    {
        Assert.Equal("aviso-de-privacidad", LegalDocuments.Slug(Aviso));
        Assert.Equal(Terminos, LegalDocuments.FromSlug("terminos-y-condiciones"));
        Assert.Null(LegalDocuments.FromSlug("otro"));
    }

    [Fact]
    public void A_version_needs_title_and_text()
    {
        Assert.Throws<DomainException>(() => LegalDocuments.EnsureCanPublish(" ", "texto"));
        Assert.Throws<DomainException>(() => LegalDocuments.EnsureCanPublish("Aviso", ""));
        LegalDocuments.EnsureCanPublish("Aviso", "texto");
    }

    [Fact]
    public void The_drafts_mark_what_the_legal_area_must_fill_in()
    {
        var drafts = LegalDefaults.Drafts();

        Assert.Equal([Aviso, Terminos], drafts.Select(d => d.Type));
        Assert.All(drafts, d => Assert.Contains("[RAZÓN SOCIAL]", d.Body));
        Assert.All(drafts, d => Assert.StartsWith("# ", d.Body));
    }
}
