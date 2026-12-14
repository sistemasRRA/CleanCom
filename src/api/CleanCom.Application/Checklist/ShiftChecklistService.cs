using CleanCom.Application.Common;
using CleanCom.Application.Evidencias;
using CleanCom.Application.Operations;
using CleanCom.Domain.Agenda;
using CleanCom.Domain.Common;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Checklist;

/// <summary>
/// The checklist of the chofer's shift (docs/03-reglas-de-negocio.md, Checklist del turno): the answers that go with
/// "Iniciar turno" and "Cerrar turno", the photos that follow them, and what the office sees in Evidencias y caja and
/// Unidades.
/// </summary>
public class ShiftChecklistService(ICleanComDbContext db, IFileStore files, IBusinessClock clock, ISettingService settings)
{
    public const long MaxPhotoBytes = Chofer.ChoferVisitService.MaxPhotoBytes;

    // ---------------- chofer ----------------

    /// <summary>
    /// Adds (without saving) the answers of a moment of the shift. <paramref name="required"/>: when true (the start),
    /// every active point of that moment must be answered; when false (the end) an empty checklist is accepted and the
    /// job that checks the shifts sends the notice. Throws <see cref="DomainException"/> with what is missing.
    /// </summary>
    public async Task AddAnswersAsync(RutaDia rutaDia, ShiftMoment moment, IReadOnlyList<ChecklistAnswerRequest>? answers, DateTimeOffset filledAt,
        bool required, CancellationToken ct)
    {
        answers ??= [];
        if (answers.Count == 0 && !required)
        {
            return;
        }
        var items = await db.ChecklistItems.AsNoTracking().ToListAsync(ct);
        var needed = ChecklistRules.Required(items, moment, filledAt);
        var inputs = answers.Select(a => new ChecklistAnswerInput(a.ItemId, a.Result, a.Comment)).ToList();
        var error = ChecklistRules.Validate(needed, items.Select(i => i.Id).ToHashSet(), inputs);
        if (error is not null)
        {
            throw new DomainException(error);
        }
        if (await db.ShiftChecklistAnswers.AnyAsync(a => a.RutaDiaId == rutaDia.Id && a.Moment == moment, ct))
        {
            // Saved already (an earlier try reached the server).
            return;
        }
        var byId = items.ToDictionary(i => i.Id);
        foreach (var a in answers)
        {
            var item = byId[a.ItemId];
            db.ShiftChecklistAnswers.Add(new ShiftChecklistAnswer
            {
                RutaDiaId = rutaDia.Id,
                Moment = moment,
                ChecklistItemId = item.Id,
                ItemName = item.Name,
                RequiresPhoto = item.RequiresPhoto,
                Result = a.Result,
                Comment = string.IsNullOrWhiteSpace(a.Comment) ? null : a.Comment.Trim(),
            });
        }
    }

    /// <summary>
    /// The photo of one point, after the shift action (in the same queue of the app, so it can arrive later without
    /// signal). A resend is not saved twice; a second photo of the same point replaces the first one.
    /// </summary>
    public async Task SavePhotoAsync(RutaDia rutaDia, ChecklistPhotoRequest r, Stream photo, long length, CancellationToken ct)
    {
        var answer = await db.ShiftChecklistAnswers
            .FirstOrDefaultAsync(a => a.RutaDiaId == rutaDia.Id && a.Moment == r.Moment && a.ChecklistItemId == r.ItemId, ct)
            ?? throw new DomainException(r.Moment == ShiftMoment.Inicio
                ? "Primero inicia tu turno con el checklist."
                : "Primero cierra tu turno con el checklist.");
        if (r.LocalId is not null && answer.PhotoLocalId == r.LocalId)
        {
            return;
        }
        if (length <= 0 || length > MaxPhotoBytes)
        {
            throw new DomainException($"La foto debe pesar menos de {MaxPhotoBytes / 1024 / 1024} MB.");
        }
        using var buffer = new MemoryStream();
        await photo.CopyToAsync(buffer, ct);
        var extension = FileSignatures.Image(buffer.GetBuffer().AsSpan(0, (int)buffer.Length))
            ?? throw new DomainException("La foto debe ser una imagen JPG, PNG o WebP.");
        buffer.Position = 0;
        answer.PhotoPath = await files.SaveAsync(buffer, $"checklist/{rutaDia.Id}", extension, ct);
        answer.PhotoContentType = FileSignatures.ContentType(extension);
        answer.PhotoAt = r.At is { } at && at <= clock.UtcNow ? at : clock.UtcNow;
        answer.PhotoLocalId = r.LocalId;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>The answers of a shift, for the chofer app (what was sent and which photos arrived).</summary>
    public async Task<IReadOnlyList<ChecklistAnswerDto>> AnswersAsync(int rutaDiaId, ShiftMoment moment, CancellationToken ct) =>
        (await AnswersAsync([rutaDiaId], ct)).Where(a => a.Moment == moment).Select(a => a.Dto).ToList();

    // ---------------- office ----------------

    /// <summary>The checklists of every ruta that works that day (today when empty).</summary>
    public async Task<ShiftChecklistsDto> DayAsync(DateOnly? date, CancellationToken ct)
    {
        var day = date ?? clock.Today;
        var rutaDias = await ExpectedShifts(db.RutaDias.Where(d => d.Date == day)).ToListAsync(ct);
        var list = await BuildAsync(rutaDias, ct);
        return new ShiftChecklistsDto(day, AgendaCalculator.Format(day), list,
            list.Count(c => c.Start is { Due: true, Missing: not null } || c.End is { Due: true, Missing: not null }));
    }

    /// <summary>The checklists of a unidad's last shifts (Unidades), newest first.</summary>
    public async Task<IReadOnlyList<ShiftChecklistDto>> ForUnidadAsync(int unidadId, int days, CancellationToken ct)
    {
        var since = clock.Today.AddDays(-Math.Clamp(days, 1, 92));
        var rutaDias = await ExpectedShifts(db.RutaDias.Where(d => d.UnidadId == unidadId && d.Date >= since && d.Date <= clock.Today))
            .ToListAsync(ct);
        return (await BuildAsync(rutaDias, ct)).OrderByDescending(c => c.Date).ThenBy(c => c.RutaCode).ToList();
    }

    /// <summary>The photo of an answer.</summary>
    public async Task<(Stream Content, string ContentType)> OpenPhotoAsync(int answerId, CancellationToken ct)
    {
        var answer = await db.ShiftChecklistAnswers.AsNoTracking().FirstOrDefaultAsync(a => a.Id == answerId, ct);
        if (answer?.PhotoPath is not { } path)
        {
            throw new NotFoundException("La foto del checklist no existe.");
        }
        var stream = files.OpenRead(path) ?? throw new NotFoundException("El archivo de la foto no está en el servidor.");
        return (stream, answer.PhotoContentType ?? "image/jpeg");
    }

    /// <summary>
    /// The rutas del día where a shift is expected: an active ruta with paradas that day, or whose shift was started.
    /// </summary>
    internal IQueryable<RutaDia> ExpectedShifts(IQueryable<RutaDia> query) =>
        query.AsNoTracking().Include(d => d.Ruta)
            .Where(d => d.Ruta!.Active)
            .Where(d => d.ShiftStartedAt != null || db.Paradas.Any(p => p.RutaDiaId == d.Id && p.Active));

    /// <summary>When each moment of a shift is due: the departure from the base or the ruta's return time, plus the tolerance.</summary>
    internal async Task<(DateTimeOffset Start, DateTimeOffset End)> DeadlinesAsync(RutaDia rutaDia, CancellationToken ct)
    {
        var tolerance = await settings.GetIntegerAsync(SettingKeys.ChecklistToleranceMinutes, ct);
        var departure = await settings.GetTimeAsync(SettingKeys.RutaBaseDeparture, ct);
        var returnKey = rutaDia.Date.DayOfWeek == DayOfWeek.Saturday ? SettingKeys.RutaMaxReturnTimeSaturday : SettingKeys.RutaMaxReturnTime;
        var back = await settings.GetTimeAsync(returnKey, ct, rutaDia.RutaId);
        return (Deadline(rutaDia.Date, departure, tolerance), Deadline(rutaDia.Date, back, tolerance));
    }

    /// <summary>
    /// The deadline as an instant. A reference late in the day plus the tolerance never goes past the end of that day
    /// (23:59), so the check stays on the day of the shift.
    /// </summary>
    private static DateTimeOffset Deadline(DateOnly date, TimeOnly reference, int tolerance)
    {
        var minutes = Math.Min(reference.Hour * 60 + reference.Minute + tolerance, 23 * 60 + 59);
        return BusinessTime.ToUtc(date, new TimeOnly(minutes / 60, minutes % 60));
    }

    /// <summary>What is missing of one moment of a ruta del día, given its answers (null when complete).</summary>
    internal static string? Missing(RutaDia d, ShiftMoment moment, IEnumerable<ChecklistAnswerDto> answers) =>
        ChecklistRules.Missing(
            moment,
            moment == ShiftMoment.Inicio ? d.ShiftStartedAt != null : d.ShiftEndedAt != null,
            moment == ShiftMoment.Fin && d.ShiftEndedBy != null,
            answers.Select(a => new ChecklistAnswerState(a.ItemId, a.ItemName, !a.RequiresPhoto || a.PhotoId != null)).ToList());

    private async Task<List<ShiftChecklistDto>> BuildAsync(List<RutaDia> rutaDias, CancellationToken ct)
    {
        var ids = rutaDias.Select(d => d.Id).ToList();
        var answers = await AnswersAsync(ids, ct);
        var alerts = await db.ShiftChecklistAlerts.AsNoTracking().Where(a => ids.Contains(a.RutaDiaId)).ToListAsync(ct);
        var choferes = await ChoferNames.ForAsync(db, rutaDias.Select(d => (d.RutaId, d.OperadorId)), ct);
        var unidadIds = rutaDias.Select(d => d.UnidadId).OfType<int>().Distinct().ToList();
        var plates = await db.Unidades.AsNoTracking().Where(u => unidadIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Plate, ct);
        var now = clock.UtcNow;

        var list = new List<ShiftChecklistDto>();
        foreach (var d in rutaDias.OrderBy(d => d.Date).ThenBy(d => d.Ruta!.Code))
        {
            var (startDue, endDue) = await DeadlinesAsync(d, ct);
            ShiftChecklistMomentDto Moment(ShiftMoment moment, DateTimeOffset due)
            {
                var own = answers.Where(a => a.RutaDiaId == d.Id && a.Moment == moment).Select(a => a.Dto).ToList();
                var alert = alerts.FirstOrDefault(a => a.RutaDiaId == d.Id && a.Moment == moment);
                return new ShiftChecklistMomentDto(
                    moment,
                    moment == ShiftMoment.Inicio ? d.ShiftStartedAt != null : d.ShiftEndedAt != null,
                    now >= due,
                    moment == ShiftMoment.Inicio ? d.ShiftStartedAt : d.ShiftEndedAt,
                    Missing(d, moment, own),
                    own.Count(a => a.Result == ChecklistResult.ConProblemas),
                    own,
                    alert?.CreatedAt,
                    alert is null ? null : AlertText(alert));
            }
            list.Add(new ShiftChecklistDto(
                d.Id, d.Date, AgendaCalculator.Format(d.Date), d.Ruta!.Code, d.Ruta.Color,
                choferes(d.RutaId, d.OperadorId),
                d.UnidadId, d.UnidadId is { } u ? plates.GetValueOrDefault(u) : null,
                Moment(ShiftMoment.Inicio, startDue), Moment(ShiftMoment.Fin, endDue)));
        }
        return list;
    }

    private static string AlertText(ShiftChecklistAlert a) =>
        $"{char.ToUpperInvariant(a.Detail[0])}{a.Detail[1..]}. " + (a.EmailSent ? $"Correo enviado a {a.Recipients}." : $"Correo no enviado: {a.EmailDetail}");

    private async Task<List<(int RutaDiaId, ShiftMoment Moment, ChecklistAnswerDto Dto)>> AnswersAsync(IReadOnlyCollection<int> rutaDiaIds, CancellationToken ct)
    {
        var rows = await db.ShiftChecklistAnswers.AsNoTracking()
            .Where(a => rutaDiaIds.Contains(a.RutaDiaId))
            .Join(db.ChecklistItems, a => a.ChecklistItemId, i => i.Id, (a, i) => new { Answer = a, i.SortOrder })
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Answer.ChecklistItemId)
            .ToListAsync(ct);
        return rows.Select(x => (x.Answer.RutaDiaId, x.Answer.Moment, new ChecklistAnswerDto(
                x.Answer.ChecklistItemId, x.Answer.ItemName, x.Answer.Result, x.Answer.Comment, x.Answer.RequiresPhoto,
                x.Answer.PhotoPath is null ? null : x.Answer.Id, x.Answer.PhotoAt)))
            .ToList();
    }
}
