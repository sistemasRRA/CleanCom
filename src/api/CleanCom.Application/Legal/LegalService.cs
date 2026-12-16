using CleanCom.Application.Common;
using CleanCom.Application.Invitados;
using CleanCom.Domain.Common;
using CleanCom.Domain.Legal;
using CleanCom.Domain.Time;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Legal;

/// <summary>
/// Aviso de privacidad and términos y condiciones (docs/03-reglas-de-negocio.md, Documentos legales): anyone reads the
/// current version, the office publishes new ones and the invitado app records which versions each invitado accepted.
/// </summary>
public class LegalService(
    ICleanComDbContext db,
    MeService me,
    IBusinessClock clock,
    IValidator<PublishLegalDocumentRequest> publishValidator,
    IValidator<AcceptLegalRequest> acceptValidator)
{
    /// <summary>The current version of one document, for the public pages and the app (no session needed).</summary>
    public async Task<LegalDocumentDto> GetCurrentAsync(string slug, CancellationToken ct)
    {
        var type = LegalDocuments.FromSlug(slug) ?? throw new NotFoundException("Ese documento no existe.");
        var current = await db.LegalDocuments.AsNoTracking().Where(d => d.Type == type)
            .OrderByDescending(d => d.Version).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException($"Todavía no hay {LegalDocuments.Name(type).ToLowerInvariant()} publicado.");
        return ToDto(current);
    }

    /// <summary>Every version, newest first (Operación › Documentos legales).</summary>
    public async Task<IReadOnlyList<LegalDocumentDto>> ListAsync(CancellationToken ct) =>
        (await db.LegalDocuments.AsNoTracking().OrderBy(d => d.Type).ThenByDescending(d => d.Version).ToListAsync(ct))
        .Select(ToDto).ToList();

    public async Task<LegalDocumentDto> PublishAsync(PublishLegalDocumentRequest r, CancellationToken ct)
    {
        await publishValidator.ValidateAndThrowAsync(r, ct);
        LegalDocuments.EnsureCanPublish(r.Title, r.Body);
        var last = await db.LegalDocuments.Where(d => d.Type == r.Type).MaxAsync(d => (int?)d.Version, ct) ?? 0;
        var document = new LegalDocument
        {
            Type = r.Type,
            Version = last + 1,
            Title = r.Title.Trim(),
            Body = r.Body.Trim(),
            AskAgain = r.AskAgain,
        };
        db.LegalDocuments.Add(document);
        await db.SaveChangesAsync(ct);
        return ToDto(document);
    }

    /// <summary>What the signed-in invitado must accept before using the app (empty when nothing).</summary>
    public async Task<IReadOnlyList<LegalDocumentDto>> PendingAsync(CancellationToken ct)
    {
        var invitadoId = await me.OwnIdAsync(ct);
        return (await PendingForAsync(invitadoId, ct)).Select(ToDto).ToList();
    }

    /// <summary>Records the acceptance of the versions the invitado read; only current versions are accepted.</summary>
    public async Task<IReadOnlyList<LegalDocumentDto>> AcceptAsync(AcceptLegalRequest r, CancellationToken ct)
    {
        await acceptValidator.ValidateAndThrowAsync(r, ct);
        var invitadoId = await me.OwnIdAsync(ct);
        var current = LegalDocuments.Current(await db.LegalDocuments.AsNoTracking().ToListAsync(ct));
        var ids = r.DocumentIds.Distinct().ToList();
        if (ids.Any(id => current.All(d => d.Id != id)))
        {
            throw new DomainException("Ese documento ya cambió. Vuelve a abrirlo para leer la versión actual.");
        }
        var already = await db.LegalAcceptances.Where(a => a.InvitadoId == invitadoId && ids.Contains(a.LegalDocumentId))
            .Select(a => a.LegalDocumentId).ToListAsync(ct);
        var now = clock.UtcNow;
        foreach (var id in ids.Except(already))
        {
            db.LegalAcceptances.Add(new LegalAcceptance { InvitadoId = invitadoId, LegalDocumentId = id, AcceptedAt = now });
        }
        await db.SaveChangesAsync(ct);
        return (await PendingForAsync(invitadoId, ct)).Select(ToDto).ToList();
    }

    private async Task<IReadOnlyList<LegalDocument>> PendingForAsync(int invitadoId, CancellationToken ct)
    {
        var all = await db.LegalDocuments.AsNoTracking().ToListAsync(ct);
        var accepted = await db.LegalAcceptances.AsNoTracking().Where(a => a.InvitadoId == invitadoId)
            .Select(a => a.LegalDocumentId).ToListAsync(ct);
        return LegalDocuments.Pending(all, accepted);
    }

    /// <summary>The drafts of <see cref="LegalDefaults"/>, for each type that has no version yet (on startup).</summary>
    public static async Task<int> LoadDefaultsAsync(ICleanComDbContext db, CancellationToken ct)
    {
        var existing = await db.LegalDocuments.Select(d => d.Type).Distinct().ToListAsync(ct);
        var missing = LegalDefaults.Drafts().Where(d => !existing.Contains(d.Type)).ToList();
        if (missing.Count > 0)
        {
            db.LegalDocuments.AddRange(missing);
            await db.SaveChangesAsync(ct);
        }
        return missing.Count;
    }

    private static LegalDocumentDto ToDto(LegalDocument d) =>
        new(d.Id, d.Type, LegalDocuments.Slug(d.Type), d.Version, d.Title, d.Body, d.AskAgain, d.CreatedAt);
}
