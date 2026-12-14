using CleanCom.Application.Common;
using CleanCom.Application.Evidencias;
using CleanCom.Application.Operations;
using CleanCom.Domain.Agenda;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Routing;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CleanCom.Application.Checklist;

/// <summary>
/// Checks today's shifts (job "revisar-turnos", every few minutes): once the departure from the base plus
/// Checklist.ToleranciaMinutos has passed, a shift not started or with photos of the start checklist missing gets a
/// notice; once the ruta's return time plus the tolerance has passed, a shift not closed or without its end checklist
/// gets one. The notice goes by email to Checklist.CorreosAviso and to the office bell, once per shift and moment
/// (docs/03-reglas-de-negocio.md, Checklist del turno).
/// </summary>
public class ShiftChecklistMonitor(
    ICleanComDbContext db,
    IBusinessClock clock,
    ISettingService settings,
    ShiftChecklistService checklists,
    IEmailSender email,
    ILogger<ShiftChecklistMonitor> logger)
{
    /// <summary>Sends the notices that are due now. Returns how many went out.</summary>
    public async Task<int> CheckAsync(CancellationToken ct)
    {
        var today = clock.Today;
        var now = clock.UtcNow;
        var rutaDias = await checklists.ExpectedShifts(db.RutaDias.Where(d => d.Date == today)).ToListAsync(ct);
        if (rutaDias.Count == 0)
        {
            return 0;
        }
        var ids = rutaDias.Select(d => d.Id).ToList();
        var sent = (await db.ShiftChecklistAlerts.AsNoTracking().Where(a => ids.Contains(a.RutaDiaId))
                .Select(a => new { a.RutaDiaId, a.Moment }).ToListAsync(ct))
            .Select(a => (a.RutaDiaId, a.Moment)).ToHashSet();
        var choferes = await ChoferNames.ForAsync(db, rutaDias.Select(d => (d.RutaId, d.OperadorId)), ct);
        var recipients = ChecklistRules.Recipients(await settings.GetAsync(SettingKeys.ChecklistAlertEmails, null, ct))
            .Where(ChecklistRules.IsEmail).ToList();

        var count = 0;
        foreach (var d in rutaDias.OrderBy(d => d.Ruta!.Code))
        {
            var (startDue, endDue) = await checklists.DeadlinesAsync(d, ct);
            foreach (var (moment, due) in new[] { (ShiftMoment.Inicio, startDue), (ShiftMoment.Fin, endDue) })
            {
                if (now < due || sent.Contains((d.Id, moment)))
                {
                    continue;
                }
                var answers = await checklists.AnswersAsync(d.Id, moment, ct);
                var missing = ShiftChecklistService.Missing(d, moment, answers);
                if (missing is null)
                {
                    continue;
                }
                await NotifyAsync(d, moment, missing, choferes(d.RutaId, d.OperadorId), recipients, ct);
                count++;
            }
        }
        return count;
    }

    private async Task NotifyAsync(RutaDia d, ShiftMoment moment, string missing, string? chofer, IReadOnlyList<string> recipients, CancellationToken ct)
    {
        var plate = d.UnidadId is { } unidadId
            ? await db.Unidades.AsNoTracking().Where(u => u.Id == unidadId).Select(u => u.Plate).FirstOrDefaultAsync(ct)
            : null;
        var who = chofer ?? "Sin chofer asignado";
        var label = AgendaCalculator.Format(d.Date);
        var line = $"Ruta {d.Ruta!.Code} · {who}{(plate is null ? "" : $" · unidad {plate}")}: {missing}.";
        var subject = $"Checklist de {(moment == ShiftMoment.Inicio ? "inicio" : "cierre")} de turno: Ruta {d.Ruta.Code}, {who} ({label})";
        var body = $"""
            {line}

            Día: {label}
            Hora del aviso: {BusinessTime.TimeOfDay(clock.UtcNow):H:mm}

            El chofer debe hacer el checklist de {(moment == ShiftMoment.Inicio ? "inicio" : "cierre")} de turno con sus fotos en la app CleanCom Chofer.
            Revísalo en la web de oficina: Evidencias y caja › Checklist.

            Este aviso lo manda el sistema CleanCom. Los destinatarios se cambian en Operación › Configuración (Checklist.CorreosAviso).
            """;

        // Saved before sending (unique per shift and moment): a run that fails halfway never emails twice.
        var alert = new ShiftChecklistAlert
        {
            RutaDiaId = d.Id,
            Moment = moment,
            Detail = missing,
            Recipients = Truncate(string.Join(", ", recipients), 1000),
            EmailDetail = "Enviando…",
        };
        db.ShiftChecklistAlerts.Add(alert);
        var text = $"Checklist de {(moment == ShiftMoment.Inicio ? "inicio" : "cierre")}: {line}";
        db.AvisosOficina.Add(new AvisoOficina { Kind = AvisoOficinaKind.ChecklistTurno, UnidadId = d.UnidadId, Text = Truncate(text, 500) });
        await db.SaveChangesAsync(ct);

        var result = recipients.Count == 0
            ? new EmailSendResult(false, "No hay correos válidos en Checklist.CorreosAviso.")
            : await email.SendAsync(new EmailMessage(recipients, subject, body), ct);
        if (!result.Sent)
        {
            logger.LogWarning("Checklist notice of ruta del día {RutaDiaId} ({Moment}) not emailed: {Detail}", d.Id, moment, result.Detail);
        }
        alert.EmailSent = result.Sent;
        alert.EmailDetail = result.Detail is null ? null : Truncate(result.Detail, 500);
        await db.SaveChangesAsync(ct);
    }

    private static string Truncate(string text, int max) => text.Length > max ? text[..(max - 1)] + "…" : text;
}
