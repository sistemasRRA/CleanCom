using System.Text;
using CleanCom.Application.Common;
using CleanCom.Domain.Agenda;
using CleanCom.Domain.Fleet;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CleanCom.Application.Fleet;

/// <summary>A falla the chofer reported from the app, for its email.</summary>
/// <param name="Severity">In Spanish and lower case: "alta", "media" or "baja".</param>
/// <param name="At">When the chofer reported it (it may arrive later, from the offline queue).</param>
public record FallaReport(int UnidadId, string Plate, string Vehicle, string? Ruta, string Chofer, string Severity, string Description, DateTimeOffset At, bool HasPhoto);

/// <summary>A date of a unidad whose notice day is today, with its message as the card shows it.</summary>
public record DueFleetNotice(int UnidadId, string Plate, string Vehicle, FleetAlertEvent Event, string Text);

/// <summary>
/// The fleet notices by email (docs/03-reglas-de-negocio.md, Flota, punto 10): with the nightly job, each address of
/// the rules with the Correo channel gets one email with all of today's notices for it, grouped by unidad. What was
/// emailed is saved first (FleetEmailNotice), so a second run the same day sends only what is new.
/// </summary>
public class FleetNoticeEmailer(
    ICleanComDbContext db,
    UnidadService unidades,
    IRecipientDirectory directory,
    IEmailSender email,
    IOfficeWeb web,
    IBusinessClock clock,
    ILogger<FleetNoticeEmailer> logger)
{
    /// <summary>Returns how many emails it sent (or recorded, in test mode).</summary>
    public async Task<int> SendDueTodayAsync(CancellationToken ct)
    {
        var rules = (await db.FleetAlertRules.AsNoTracking().ToListAsync(ct))
            .Where(r => FleetNoticeEmails.Split(r.Channels).Contains("Correo", StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (rules.Count == 0) return 0;
        var due = await unidades.DueTodayAsync(ct);
        if (due.Count == 0) return 0;

        // The addresses of each event, from its rule's "correos o roles".
        var byEvent = new Dictionary<FleetAlertEvent, IReadOnlyList<string>>();
        foreach (var rule in rules)
        {
            byEvent[rule.Event] = await directory.EmailsAsync(FleetNoticeEmails.Split(rule.Recipients).ToList(), ct);
        }

        var today = clock.Today;
        var already = (await db.FleetEmailNotices.AsNoTracking().Where(n => n.Day == today)
                .Select(n => new { n.Email, n.UnidadId, n.Text }).ToListAsync(ct))
            .Select(n => (n.Email.ToLowerInvariant(), n.UnidadId, n.Text))
            .ToHashSet();
        var pending = due
            .SelectMany(n => (byEvent.GetValueOrDefault(n.Event) ?? []).Select(address => (Address: address, Notice: n)))
            .Where(p => !already.Contains((p.Address.ToLowerInvariant(), p.Notice.UnidadId, p.Notice.Text)))
            .GroupBy(p => p.Address, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var link = web.Link("/unidades");
        foreach (var group in pending)
        {
            var notices = group.Select(p => p.Notice).Distinct().ToList();
            var rows = notices.Select(n => new FleetEmailNotice
            {
                Day = today,
                Email = group.Key,
                UnidadId = n.UnidadId,
                Event = n.Event,
                Text = n.Text,
                EmailDetail = "Enviando…",
            }).ToList();
            db.FleetEmailNotices.AddRange(rows);
            await db.SaveChangesAsync(ct);

            var result = await email.SendAsync(FleetNoticeEmails.Message(group.Key, notices, today, link), ct);
            if (!result.Sent && !email.TestMode)
            {
                logger.LogWarning("Fleet notices not emailed to one address: {Detail}", result.Detail);
            }
            foreach (var row in rows)
            {
                row.EmailSent = result.Sent;
                row.EmailDetail = result.Detail;
            }
            await db.SaveChangesAsync(ct);
        }
        return pending.Count;
    }
    /// <summary>
    /// A falla the chofer just reported (docs/03-reglas-de-negocio.md, Flota, punto 11): right away, one email to each
    /// address of the Falla rule, when the rule has the Correo channel. Saved like the daily notices. Returns how many
    /// emails it sent (or recorded, in test mode).
    /// </summary>
    public async Task<int> SendFallaAsync(FallaReport report, CancellationToken ct)
    {
        var rule = await db.FleetAlertRules.AsNoTracking().FirstOrDefaultAsync(r => r.Event == FleetAlertEvent.Falla, ct);
        if (rule is null || !FleetNoticeEmails.Split(rule.Channels).Contains("Correo", StringComparer.OrdinalIgnoreCase)) return 0;
        var addresses = await directory.EmailsAsync(FleetNoticeEmails.Split(rule.Recipients).ToList(), ct);
        var link = web.Link($"/unidades?unidad={report.UnidadId}");
        foreach (var address in addresses)
        {
            var message = FleetNoticeEmails.Falla(address, report, link);
            var row = new FleetEmailNotice
            {
                Day = BusinessTime.Date(report.At),
                Email = address,
                UnidadId = report.UnidadId,
                Event = FleetAlertEvent.Falla,
                Text = message.Subject.Length > 500 ? message.Subject[..499] + "…" : message.Subject,
                EmailDetail = "Enviando…",
            };
            db.FleetEmailNotices.Add(row);
            await db.SaveChangesAsync(ct);
            var result = await email.SendAsync(message, ct);
            if (!result.Sent && !email.TestMode)
            {
                logger.LogWarning("Falla of unidad {UnidadId} not emailed to one address: {Detail}", report.UnidadId, result.Detail);
            }
            row.EmailSent = result.Sent;
            row.EmailDetail = result.Detail;
            await db.SaveChangesAsync(ct);
        }
        return addresses.Count;
    }
}


/// <summary>The email of the fleet notices, in Spanish (plain text; the mail server adds the design).</summary>
public static class FleetNoticeEmails
{
    public static IEnumerable<string> Split(string text) =>
        text.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <param name="link">Unidades in the office web; null while Web__Url is not set.</param>
    public static EmailMessage Message(string address, IReadOnlyList<DueFleetNotice> notices, DateOnly today, string? link)
    {
        var count = notices.Count;
        var subject = $"Avisos de flota: {count} {(count == 1 ? "aviso" : "avisos")} para hoy ({AgendaCalculator.Format(today)})";
        var body = new StringBuilder();
        body.Append(count == 1 ? "Este aviso de las unidades toca hoy:" : "Estos avisos de las unidades tocan hoy:").Append("\n\n");
        foreach (var unidad in notices.GroupBy(n => (n.UnidadId, n.Plate, n.Vehicle)).OrderBy(g => g.Key.Plate, StringComparer.Ordinal))
        {
            body.Append(unidad.Key.Vehicle.Length > 0 ? $"{unidad.Key.Plate} · {unidad.Key.Vehicle}" : unidad.Key.Plate).Append('\n');
            foreach (var notice in unidad)
            {
                body.Append("- ").Append(notice.Text).Append('\n');
            }
            body.Append('\n');
        }
        body.Append("Pasada la fecha, el aviso se repite cada 7 días hasta que se registra el pago, la renovación, la verificación o el servicio en Unidades.");
        if (link is not null)
        {
            body.Append("\n\n").Append(link);
        }
        body.Append("\n\nEste aviso lo manda el sistema CleanCom. Los destinatarios y los días de aviso se cambian en Unidades › Reglas de aviso.");
        return new EmailMessage([address], subject, body.ToString(), link is null ? null : new EmailAction("Abrir Unidades", link));
    }
    /// <summary>"Falla alta en la unidad NY2222B (Ruta K)": who reported it, what, when, and a button to the unidad.</summary>
    public static EmailMessage Falla(string address, FallaReport r, string? link)
    {
        var where = r.Ruta is null ? "" : $" (Ruta {r.Ruta})";
        var local = BusinessTime.ToLocal(r.At);
        var unidad = r.Vehicle.Length > 0 ? $"{r.Plate} · {r.Vehicle}" : r.Plate;
        var body = new StringBuilder();
        body.Append($"{r.Chofer} reportó una falla {r.Severity} en la unidad {unidad}{where}:\n\n");
        body.Append(r.Description).Append("\n\n");
        body.Append($"Día: {AgendaCalculator.Format(DateOnly.FromDateTime(local.DateTime))}\nHora del reporte: {local:H:mm}\n");
        body.Append(r.HasPhoto ? "Con foto: está en la bitácora de la unidad.\n" : "Sin foto.\n");
        body.Append("\nMientras la falla esté abierta, asignar la unidad a una ruta pide confirmar. Se cierra en Unidades al registrar la reparación.");
        if (link is not null)
        {
            body.Append("\n\n").Append(link);
        }
        body.Append("\n\nEste aviso lo manda el sistema CleanCom. Los destinatarios se cambian en Unidades › Reglas de aviso (Falla).");
        return new EmailMessage([address], $"Falla {r.Severity} en la unidad {r.Plate}{where}", body.ToString(),
            link is null ? null : new EmailAction("Ver la unidad", link));
    }
}

