using CleanCom.Application.Fleet;
using CleanCom.Application.Common;
using CleanCom.Domain.Agenda;
using CleanCom.Application.Operations;
using CleanCom.Domain.Common;
using CleanCom.Domain.Fleet;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Chofer;

/// <summary>
/// Inicio and fin de turno and fallas of the unidad in the chofer app (docs/pantallas/apps/chofer.md, Flujo del turno,
/// steps 1 and 7, and Otras funciones). The odometer readings update the unidad's km; the end of the shift leaves the
/// chofer's declaration for the corte de caja. Every action carries the app's local id, so a resend after losing
/// signal is not saved twice.
/// </summary>
public class ChoferShiftService(
    ICleanComDbContext db,
    ISettingService settings,
    IFileStore files,
    ChoferService chofer,
    Rutas.RutaDiaService plans,
    IValidator<StartShiftRequest> startValidator,
    IValidator<EndShiftRequest> endValidator,
    IValidator<ReportFailureRequest> failureValidator,
    Avisos.AvisoService avisos,
    Checklist.ShiftChecklistService checklists,
    SucursalQueries sucursal,
    Fleet.FleetNoticeEmailer fleetEmails,
    IBusinessClock clock)
{
    public const long MaxPhotoBytes = ChoferVisitService.MaxPhotoBytes;

    /// <summary>
    /// Inicio de turno: the odometer reading of the unidad the office assigned to the ruta that day (required). A
    /// reading lower than the unidad's km is rejected; one more than Unidad.KmMaximoPorTurno above it asks to confirm.
    /// </summary>
    public async Task<ChoferRutaDto> StartAsync(StartShiftRequest r, CancellationToken ct)
    {
        await startValidator.ValidateAndThrowAsync(r, ct);
        var day = chofer.ShiftDay(r.At);
        var (rutaDia, operador) = await chofer.ShiftRutaDiaAsync(day, ct);
        if (rutaDia.ShiftStartedAt is { } started)
        {
            if (r.LocalId is not null && r.LocalId == rutaDia.ShiftStartLocalId)
            {
                return await chofer.RutaAsync(day, ct);
            }
            throw new DomainException($"Ya iniciaste tu turno a las {Time(started)}.");
        }

        var unidad = await UnidadForStartAsync(rutaDia, operador.Id, ct);
        var warning = ShiftRules.CheckStart(r.Km, unidad.Km, unidad.Plate, await settings.GetIntegerAsync(SettingKeys.UnidadMaxKmPerShift, ct));
        if (warning is not null && !r.Confirm)
        {
            throw new ConfirmationRequiredException($"{warning} ¿Es correcto el kilometraje de {ShiftRules.Km(r.Km)} km?");
        }

        var at = chofer.ActionTime(r.At, day);
        // No shift without the start checklist (docs/03-reglas-de-negocio.md, Checklist del turno).
        await checklists.AddAnswersAsync(rutaDia, ShiftMoment.Inicio, r.Checklist, at, required: true, ct);
        rutaDia.ShiftStartedAt = at;
        rutaDia.StartKm = r.Km;
        rutaDia.ShiftStartLocalId = r.LocalId;
        // The arrivals promised for the day: "Llegadas a tiempo" compares with these, whatever changes later.
        await plans.KeepEstimatesAsync(rutaDia.Id, null, ct);
        UpdateKm(unidad, r.Km, at);
        await db.SaveChangesAsync(ct);
        return await chofer.RutaAsync(day, ct) with { Message = $"Turno iniciado con la unidad {unidad.Plate}." };
    }

    /// <summary>
    /// Fin de turno: the final odometer reading and what the chofer collected per forma de pago (corte de caja). A long
    /// shift or paradas still open ask to confirm.
    /// </summary>
    public async Task<ChoferRutaDto> EndAsync(EndShiftRequest r, CancellationToken ct)
    {
        await endValidator.ValidateAndThrowAsync(r, ct);
        var day = chofer.ShiftDay(r.At);
        var (rutaDia, operador) = await chofer.ShiftRutaDiaAsync(day, ct);
        if (rutaDia.ShiftEndedAt is { } ended)
        {
            if (r.LocalId is not null && r.LocalId == rutaDia.ShiftEndLocalId)
            {
                return await chofer.RutaAsync(day, ct);
            }
            throw new DomainException($"Ya cerraste tu turno a las {Time(ended)}.");
        }
        if (rutaDia.ShiftStartedAt is null || rutaDia.StartKm is not { } startKm)
        {
            throw new DomainException("Primero inicia tu turno.");
        }

        // What the chofer collected today is left at a sucursal before closing (Entregas en sucursal).
        HandoffRules.EnsureCanEndShift(await sucursal.CollectedNotLeftAsync(rutaDia, ct));

        var open = await ShiftClosing.OpenParadasAsync(db, rutaDia.Id, ct);
        var warnings = ShiftRules.CheckEnd(r.Km, startKm, await settings.GetIntegerAsync(SettingKeys.UnidadMaxKmPerShift, ct), open);
        if (warnings.Count > 0 && !r.Confirm)
        {
            throw new ConfirmationRequiredException($"{string.Join(" ", warnings)} ¿Cerrar el turno?");
        }

        var at = chofer.ActionTime(r.At, day);
        // The app asks for the end checklist; without it the shift still closes and the job sends the notice.
        await checklists.AddAnswersAsync(rutaDia, ShiftMoment.Fin, r.Checklist, at, required: false, ct);
        await ShiftClosing.CloseAsync(db, rutaDia, operador.Id, r.Km, r.Declared, r.Notes, at, null, r.LocalId, ct);
        await db.SaveChangesAsync(ct);
        return await chofer.RutaAsync(day, ct) with { Message = $"Turno cerrado: {ShiftRules.Km(r.Km - startKm)} km recorridos." };
    }

    /// <summary>
    /// A falla of the unidad of the day, with its gravedad and an optional photo (JPG, PNG or WebP). It goes to the
    /// unidad's bitácora as an open falla; the office sees it in Unidades and when assigning the unidad.
    /// </summary>
    public async Task<ChoferRutaDto> ReportFailureAsync(ReportFailureRequest r, Stream? photo, long length, CancellationToken ct)
    {
        await failureValidator.ValidateAndThrowAsync(r, ct);
        var day = chofer.ShiftDay(r.At);
        if (r.LocalId is not null && await db.UnidadEvents.AnyAsync(e => e.LocalId == r.LocalId, ct))
        {
            return await chofer.RutaAsync(day, ct);
        }
        var (rutaDia, operadorName) = await chofer.DayAsync(day, ct);
        var unidad = rutaDia?.UnidadId is { } unidadId
            ? await db.Unidades.FirstOrDefaultAsync(u => u.Id == unidadId && u.Active, ct)
            : null;
        if (unidad is null)
        {
            throw new DomainException("No tienes unidad asignada este día. Inicia tu turno con tu unidad o avisa a oficina.");
        }

        (string Path, string Type)? saved = photo is null ? null : await SavePhotoAsync(photo, length, unidad.Id, ct);

        var falla = new UnidadEvent
        {
            UnidadId = unidad.Id,
            Kind = UnidadEventKind.Falla,
            Date = day,
            Km = unidad.Km > 0 ? unidad.Km : null,
            Description = $"{r.Description.Trim()} (reportó {operadorName})",
            Severity = r.Severity,
            LocalId = r.LocalId,
        };
        db.UnidadEvents.Add(falla);
        await db.SaveChangesAsync(ct);
        if (saved is { } file)
        {
            db.UnidadDocuments.Add(new UnidadDocument
            {
                UnidadId = unidad.Id,
                Kind = UnidadDocumentKind.FotoFalla,
                ValidFrom = day,
                Description = "Foto de la falla",
                EventId = falla.Id,
                FilePath = file.Path,
                ContentType = file.Type,
            });
            await db.SaveChangesAsync(ct);
        }
        // The office sees it right away in the bell (Unidades, Rutas or Panel del día).
        var ruta = rutaDia is null ? null : await db.Rutas.AsNoTracking().Where(x => x.Id == rutaDia.RutaId).Select(x => x.Code).FirstOrDefaultAsync(ct);
        avisos.OficinaFalla(unidad.Id,
            $"Falla {SeverityName(r.Severity)} en la unidad {unidad.Plate}{(ruta is null ? "" : $" (Ruta {ruta})")}, reportó {operadorName}: {r.Description.Trim()}");
        await db.SaveChangesAsync(ct);
        // And by email to the Falla rule's recipients, when it has the Correo channel. Sending never throws.
        await fleetEmails.SendFallaAsync(new Fleet.FallaReport(
            unidad.Id, unidad.Plate, $"{unidad.Brand} {unidad.Model}".Trim(), ruta, operadorName ?? "El chofer", SeverityName(r.Severity),
            r.Description.Trim(), r.At ?? clock.UtcNow, saved is not null), ct);
        return await chofer.RutaAsync(day, ct) with { Message = $"Falla reportada en la unidad {unidad.Plate}; oficina ya la ve." };
    }

    /// <summary>
    /// "Salir a comer" (docs/03-reglas-de-negocio.md, Comida del chofer): once a day, with the shift open and no visit
    /// in progress. Until the chofer is back, the pending paradas count Comida.Minutos from now.
    /// </summary>
    public async Task<ChoferRutaDto> StartLunchAsync(LunchRequest r, CancellationToken ct)
    {
        var day = chofer.ShiftDay(r.At);
        var (rutaDia, _) = await chofer.ShiftRutaDiaAsync(day, ct);
        if (r.LocalId is not null && r.LocalId == rutaDia.LunchStartLocalId)
        {
            return await chofer.RutaAsync(day, ct);
        }
        ShiftRules.EnsureOpen(rutaDia.ShiftStartedAt, rutaDia.ShiftEndedAt, isToday: true);
        var visitInProgress = await db.Paradas.AnyAsync(p => p.RutaDiaId == rutaDia.Id && p.Active
            && (p.State == ParadaState.EnCamino || p.State == ParadaState.EnSitio), ct);
        LunchRules.EnsureCanStart(rutaDia.LunchStartedAt, visitInProgress);

        var at = chofer.ActionTime(r.At, day);
        rutaDia.LunchStartedAt = at;
        rutaDia.LunchStartLocalId = r.LocalId;
        await db.SaveChangesAsync(ct);
        var minutes = await settings.GetIntegerAsync(SettingKeys.LunchMinutes, ct);
        return await chofer.RutaAsync(day, ct) with { Message = $"Buen provecho. Tus horas se calculan con {minutes} minutos de comida." };
    }

    /// <summary>"Regresé de comer": the pending paradas are timed again from now.</summary>
    public async Task<ChoferRutaDto> EndLunchAsync(LunchRequest r, CancellationToken ct)
    {
        var day = chofer.ShiftDay(r.At);
        var (rutaDia, _) = await chofer.ShiftRutaDiaAsync(day, ct);
        if (r.LocalId is not null && r.LocalId == rutaDia.LunchEndLocalId)
        {
            return await chofer.RutaAsync(day, ct);
        }
        LunchRules.EnsureCanEnd(rutaDia.LunchStartedAt, rutaDia.LunchEndedAt);
        rutaDia.LunchEndedAt = LunchRules.End(rutaDia.LunchStartedAt!.Value, chofer.ActionTime(r.At, day));
        rutaDia.LunchEndLocalId = r.LocalId;
        await db.SaveChangesAsync(ct);
        return await chofer.RutaAsync(day, ct) with { Message = "De regreso: tus horas estimadas se calcularon de nuevo." };
    }

    /// <summary>
    /// The optional photo of the dashboard at the start or the end of the shift (JPG, PNG or WebP). It is kept with the
    /// unidad's documents (Unidades) with the reading; one per moment, a resend does not save it twice.
    /// </summary>
    public async Task<ChoferRutaDto> DashboardPhotoAsync(DashboardPhotoRequest r, Stream photo, long length, CancellationToken ct)
    {
        var day = chofer.ShiftDay(r.At);
        var (rutaDia, operador) = await chofer.ShiftRutaDiaAsync(day, ct);
        var start = r.Moment == ShiftMoment.Inicio;
        if ((start ? rutaDia.StartPhotoId : rutaDia.EndPhotoId) is not null)
        {
            return await chofer.RutaAsync(day, ct);
        }
        var km = start ? rutaDia.StartKm : rutaDia.EndKm;
        if (km is null)
        {
            throw new DomainException(start ? "Primero inicia tu turno." : "Primero cierra tu turno.");
        }
        var unidad = rutaDia.UnidadId is { } unidadId ? await db.Unidades.FirstOrDefaultAsync(u => u.Id == unidadId, ct) : null;
        if (unidad is null)
        {
            throw new DomainException("No tienes unidad asignada este día.");
        }
        var (path, type) = await SavePhotoAsync(photo, length, unidad.Id, ct);
        var ruta = await db.Rutas.AsNoTracking().Where(x => x.Id == rutaDia.RutaId).Select(x => x.Code).FirstAsync(ct);
        var document = new UnidadDocument
        {
            UnidadId = unidad.Id,
            Kind = UnidadDocumentKind.FotoTablero,
            ValidFrom = day,
            Description = $"Tablero al {(start ? "iniciar" : "cerrar")} el turno: {ShiftRules.Km(km.Value)} km · Ruta {ruta} · {operador.Name}",
            FilePath = path,
            ContentType = type,
        };
        db.UnidadDocuments.Add(document);
        await db.SaveChangesAsync(ct);
        if (start)
        {
            rutaDia.StartPhotoId = document.Id;
        }
        else
        {
            rutaDia.EndPhotoId = document.Id;
        }
        await db.SaveChangesAsync(ct);
        return await chofer.RutaAsync(day, ct) with { Message = "Foto del tablero guardada." };
    }

    /// <summary>
    /// The photo of one point of the checklist (JPG, PNG or WebP), after "Iniciar turno" or "Cerrar turno" in the same
    /// queue of the app. A resend does not save it twice.
    /// </summary>
    public async Task<ChoferRutaDto> ChecklistPhotoAsync(Checklist.ChecklistPhotoRequest r, Stream photo, long length, CancellationToken ct)
    {
        var day = chofer.ShiftDay(r.At);
        var (rutaDia, _) = await chofer.ShiftRutaDiaAsync(day, ct);
        await checklists.SavePhotoAsync(rutaDia, r, photo, length, ct);
        return await chofer.RutaAsync(day, ct);
    }

    private async Task<(string Path, string Type)> SavePhotoAsync(Stream photo, long length, int unidadId, CancellationToken ct)
    {
        if (length <= 0 || length > MaxPhotoBytes)
        {
            throw new DomainException($"La foto debe pesar menos de {MaxPhotoBytes / 1024 / 1024} MB.");
        }
        using var buffer = new MemoryStream();
        await photo.CopyToAsync(buffer, ct);
        var extension = FileSignatures.Image(buffer.GetBuffer().AsSpan(0, (int)buffer.Length))
            ?? throw new DomainException("La foto debe ser una imagen JPG, PNG o WebP.");
        buffer.Position = 0;
        return (await files.SaveAsync(buffer, $"unidades/{unidadId}", extension, ct), FileSignatures.ContentType(extension));
    }

    private static string SeverityName(FailureSeverity severity) => severity switch
    {
        FailureSeverity.Alta => "alta",
        FailureSeverity.Media => "media",
        _ => "baja",
    };

    /// <summary>
    /// The unidad of the shift: the one the office assigned to the ruta that day (Rutas), else the chofer's usual one,
    /// which is fixed in the day here so the notices, the checklist and the km use the same one.
    /// </summary>
    private async Task<Unidad> UnidadForStartAsync(RutaDia rutaDia, int operadorId, CancellationToken ct)
    {
        var (dayUnidadId, _) = await DayUnidad.ResolveAsync(db, rutaDia.UnidadId, operadorId, rutaDia.Date, rutaDia.Id, ct);
        rutaDia.UnidadId = dayUnidadId;
        var unidad = dayUnidadId is { } assignedId
            ? await db.Unidades.FirstOrDefaultAsync(u => u.Id == assignedId && u.Active, ct)
            : null;
        return unidad ?? throw new DomainException(
            $"Oficina no te ha asignado unidad el {AgendaCalculator.Format(rutaDia.Date)}. Pide a Logística que te la asigne en el Panel del día o que registre tu unidad habitual.");
    }

    private static void UpdateKm(Unidad unidad, int km, DateTimeOffset at) => ShiftClosing.UpdateKm(unidad, km, at);

    private static string Time(DateTimeOffset at) => BusinessTime.TimeOfDay(at).ToString("H:mm");
}
