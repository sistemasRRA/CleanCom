using CleanCom.Application.Agenda;
using CleanCom.Application.Common;
using CleanCom.Application.Operations;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Common;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Precios;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Precios;

/// <summary>One place found: a CP with its colonias in one zona, or a place out of coverage.</summary>
/// <param name="VisitDays">"miércoles y sábado".</param>
/// <param name="NextLabel">"miércoles 16 de diciembre".</param>
/// <param name="OtherDays">The next visit days with cupo after it.</param>
/// <param name="Text">The answer to paste in WhatsApp.</param>
public record LlegamosResultDto(
    bool Covered,
    string? PostalCode,
    IReadOnlyList<string> Colonias,
    string? Borough,
    int? ZonaId,
    string? ZonaCode,
    string? RutaCode,
    string? RutaColor,
    string? VisitDays,
    DateOnly? NextDate,
    string? NextLabel,
    IReadOnlyList<string> OtherDays,
    string Text);

/// <summary>Answer of <c>GET /responder/llegamos</c>.</summary>
/// <param name="Note">How the date is reached (the same-day cutoff, días inhábiles and cupo).</param>
public record LlegamosDto(string Query, IReadOnlyList<LlegamosResultDto> Results, string Note);

/// <summary>
/// "¿Llegamos?" of Responder rápido: whether CleanCom reaches a CP or colonia (the coverage of Operación) and when it
/// comes by. The date is the agenda's own (<see cref="AgendaService.AvailabilityAsync"/>), never calculated here.
/// </summary>
public class LlegamosService(ICleanComDbContext db, AgendaService agenda, ISettingService settings)
{
    private const int MaxResults = 6;

    public async Task<LlegamosDto> FindAsync(string? query, CancellationToken ct)
    {
        var q = query?.Trim() ?? "";
        if (q.Length < 3)
        {
            throw new DomainException("Escribe un código postal de 5 dígitos o al menos 3 letras de la colonia.");
        }
        var byCode = LlegamosRules.IsPostalCode(q);
        var rows = await db.Coverage.AsNoTracking()
            .Where(c => c.Active && c.Zona!.Active && (byCode ? c.PostalCode == q : c.Neighborhood.Contains(q)))
            .OrderBy(c => c.PostalCode).ThenBy(c => c.Neighborhood)
            .Select(c => new { c.PostalCode, c.Neighborhood, c.Borough, c.ZonaId })
            .Take(60)
            .ToListAsync(ct);
        var corte = await settings.GetTimeAsync(SettingKeys.AgendaCorteSameDay, ct);
        var note = $"Después de las {corte:HH\\:mm} ya no entra el mismo día. La fecha toma en cuenta días inhábiles y el cupo de la ruta.";
        if (rows.Count == 0)
        {
            return new LlegamosDto(q, [new LlegamosResultDto(false, byCode ? q : null, [], null, null, null, null, null, null, null, null, [], LlegamosRules.NotCovered(q))], note);
        }

        var zonaIds = rows.Select(r => r.ZonaId).Distinct().ToList();
        var zonas = await db.Zonas.AsNoTracking()
            .Include(z => z.Ruta).Include(z => z.VisitDays).Include(z => z.ZonaNucleo).ThenInclude(n => n!.VisitDays)
            .Where(z => zonaIds.Contains(z.Id)).ToDictionaryAsync(z => z.Id, ct);
        var availability = new Dictionary<int, AvailabilityDto>();
        var results = new List<LlegamosResultDto>();
        foreach (var place in rows.GroupBy(r => new { r.PostalCode, r.ZonaId }).Take(MaxResults))
        {
            var zona = zonas[place.Key.ZonaId];
            if (!availability.TryGetValue(zona.Id, out var a))
            {
                a = await agenda.AvailabilityAsync(new AvailabilityRequest(null, null, null, null, null, zona.Id), ct);
                availability[zona.Id] = a;
            }
            var days = zona.EffectiveVisitDays();
            var others = a.Days.Where(d => d.Available && d.Date != a.Date).Select(d => d.Date).Take(2).ToList();
            var colonias = place.Select(r => r.Neighborhood).Distinct().ToList();
            var text = LlegamosRules.Covered(LlegamosRules.Place(colonias, place.Key.PostalCode), days, a.Date, others.Count > 0 ? others[0] : null);
            results.Add(new LlegamosResultDto(
                true, place.Key.PostalCode, colonias, place.First().Borough, zona.Id, zona.Code, zona.Ruta?.Code, zona.Ruta?.Color,
                days.Count > 0 ? Domain.Agenda.AgendaCalculator.DayList(days) : null,
                a.Date, a.Date is { } next ? AvisoRules.Date(next) : null, others.Select(AvisoRules.Date).ToList(), text));
        }
        return new LlegamosDto(q, results, note);
    }
}
