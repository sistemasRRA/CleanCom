using System.Text;
using CleanCom.Application.Common;
using CleanCom.Domain.Kpis;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CleanCom.Application.Kpis;

/// <summary>An indicator that closed a period in rojo, for the responsable's email.</summary>
/// <param name="Ruta">The ruta's code when the goal is the ruta's own; null for the whole company.</param>
public record KpiRedItem(string Key, string Name, KpiUnit Unit, int? RutaId, string? Ruta, decimal? Value, decimal Green);

/// <summary>
/// "Alerta al responsable cuando su indicador cae en rojo" (docs/03-reglas-de-negocio.md, KPIs, Alerta en rojo): after
/// the nightly calculation, each week, month and quarter that just closed is read as the KPIs screen shows it. Every
/// indicator in rojo whose goal has a responsable goes to that person by email, one email per responsable and period,
/// once. The company's goals count, and the goals a ruta has of its own.
/// </summary>
public class KpiRedAlerter(
    ICleanComDbContext db,
    KpiService kpis,
    IRecipientDirectory directory,
    IEmailSender email,
    IOfficeWeb web,
    IBusinessClock clock,
    ILogger<KpiRedAlerter> logger)
{
    /// <summary>Returns how many emails it sent (or recorded, in test mode).</summary>
    public async Task<int> SendClosedAsync(CancellationToken ct)
    {
        var today = clock.Today;
        var goals = await db.KpiGoals.AsNoTracking().Where(g => g.Active && g.ResponsableUserId != null).ToListAsync(ct);
        if (goals.Count == 0) return 0;

        var sent = 0;
        foreach (var (period, range) in KpiAlerts.ClosedPeriods(today))
        {
            var reds = new List<(int UserId, KpiRedItem Item)>();
            var board = await kpis.BoardAsync(period, range.Start, ct);
            foreach (var card in board.Indicadores.Where(c => c.Light == KpiLight.Rojo && c.Goal is { ResponsableUserId: not null, FromRutas: false }))
            {
                reds.Add((card.Goal!.ResponsableUserId!.Value, new KpiRedItem(card.Key, card.Name, card.Unit, null, null, card.Value, card.Goal.Green)));
            }
            // A ruta only for its own goals: a company goal the ruta uses (averages) is already alerted for the company.
            foreach (var ruta in board.Rutas.Where(r => goals.Any(g => g.RutaId == r.Id)))
            {
                var rutaBoard = await kpis.BoardAsync(period, range.Start, ct, ruta.Id);
                foreach (var card in rutaBoard.Indicadores.Where(c => c.Light == KpiLight.Rojo && c.Goal is { ResponsableUserId: not null }))
                {
                    var own = KpiRules.GoalFor(goals, card.Key, ruta.Id, range, today);
                    if (own?.ResponsableUserId is { } userId)
                    {
                        reds.Add((userId, new KpiRedItem(card.Key, card.Name, card.Unit, ruta.Id, ruta.Code, card.Value, card.Goal!.Green)));
                    }
                }
            }
            if (reds.Count == 0) continue;

            var already = (await db.KpiRedAlerts.AsNoTracking()
                    .Where(a => a.Period == period && a.PeriodStart == range.Start)
                    .Select(a => new { a.IndicadorKey, a.RutaId, a.UserId }).ToListAsync(ct))
                .Select(a => (a.IndicadorKey, a.RutaId, a.UserId))
                .ToHashSet();
            var pending = reds.Where(r => !already.Contains((r.Item.Key, r.Item.RutaId, r.UserId))).GroupBy(r => r.UserId).ToList();
            if (pending.Count == 0) continue;

            var people = await directory.UsersAsync(pending.Select(p => p.Key).ToList(), ct);
            var label = KpiRules.Label(period, range);
            var link = web.Link("/kpis");
            foreach (var group in pending)
            {
                // A responsable who left (inactive) is skipped; one without email is recorded so the office can see it.
                if (!people.TryGetValue(group.Key, out var person)) continue;
                var items = group.Select(g => g.Item).ToList();
                var rows = items.Select(i => new KpiRedAlert
                {
                    Period = period,
                    PeriodStart = range.Start,
                    IndicadorKey = i.Key,
                    RutaId = i.RutaId,
                    UserId = group.Key,
                    Email = person.Email ?? "",
                    Value = i.Value,
                    Green = i.Green,
                    EmailDetail = person.Email is null ? "El responsable no tiene correo." : "Enviando…",
                }).ToList();
                db.KpiRedAlerts.AddRange(rows);
                await db.SaveChangesAsync(ct);
                if (person.Email is null)
                {
                    logger.LogWarning("KPIs in red not emailed: user {UserId} has no email", group.Key);
                    continue;
                }

                var result = await email.SendAsync(KpiRedEmails.Message(person.Email, person.Name, label, items, link), ct);
                if (!result.Sent && !email.TestMode)
                {
                    logger.LogWarning("KPIs in red not emailed to user {UserId}: {Detail}", group.Key, result.Detail);
                }
                foreach (var row in rows)
                {
                    row.EmailSent = result.Sent;
                    row.EmailDetail = result.Detail;
                }
                await db.SaveChangesAsync(ct);
                sent++;
            }
        }
        return sent;
    }
}

/// <summary>The email of the indicators in rojo, in Spanish (plain text; the mail server adds the design).</summary>
public static class KpiRedEmails
{
    public static EmailMessage Message(string address, string fullName, string periodLabel, IReadOnlyList<KpiRedItem> items, string? link)
    {
        var firstName = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? fullName;
        var count = items.Count;
        var body = new StringBuilder();
        body.Append($"Hola {firstName}:\n\n");
        body.Append(count == 1
            ? $"Este indicador del que eres responsable cerró en rojo ({periodLabel}):\n\n"
            : $"Estos indicadores de los que eres responsable cerraron en rojo ({periodLabel}):\n\n");
        foreach (var item in items.OrderBy(i => i.Ruta is not null).ThenBy(i => i.Ruta, StringComparer.Ordinal).ThenBy(i => i.Name, StringComparer.Ordinal))
        {
            var who = item.Ruta is null ? "empresa" : $"Ruta {item.Ruta}";
            body.Append($"- {item.Name} ({who}): {KpiAlerts.Format(item.Unit, item.Value)}; meta verde {KpiAlerts.Format(item.Unit, item.Green)}.\n");
        }
        body.Append("\nEl detalle de cada indicador (qué se contó y por ruta) está en la pantalla KPIs.");
        if (link is not null)
        {
            body.Append("\n\n").Append(link);
        }
        body.Append("\n\nEste aviso lo manda el sistema CleanCom al cerrar cada semana, mes y trimestre. El responsable de cada meta se cambia en WhatsApp y metas › Metas.");
        var subject = count == 1
            ? $"KPI en rojo: {items[0].Name} ({periodLabel})"
            : $"{count} KPIs en rojo ({periodLabel})";
        return new EmailMessage([address], subject, body.ToString(), link is null ? null : new EmailAction("Ver KPIs", link));
    }
}
