using CleanCom.Domain.Agenda;
using CleanCom.Domain.Avisos;

namespace CleanCom.Domain.Precios;

/// <summary>
/// "¿Llegamos?" of Responder rápido (docs/03-reglas-de-negocio.md, Precios y cotización): the answer to paste in
/// WhatsApp when someone asks whether CleanCom reaches their CP or colonia and when it comes by.
/// </summary>
public static class LlegamosRules
{
    /// <summary>
    /// Example: "¡Sí llegamos a La Otra Banda (CP 01090)! Pasamos miércoles y sábado. La próxima visita es el
    /// miércoles 16 de diciembre, o el sábado 19 de diciembre."
    /// </summary>
    public static string Covered(string place, IReadOnlyList<DayOfWeek> visitDays, DateOnly? next, DateOnly? alternative)
    {
        var text = $"¡Sí llegamos a {place}!";
        if (visitDays.Count > 0)
        {
            text += $" Pasamos {AgendaCalculator.DayList(visitDays)}.";
        }
        if (next is { } date)
        {
            text += $" La próxima visita es el {AvisoRules.Date(date)}";
            text += alternative is { } other ? $", o el {AvisoRules.Date(other)}." : ".";
        }
        return text;
    }

    /// <summary>"Por ahora no llegamos al CP 54690." or "… a Lomas Verdes."</summary>
    public static string NotCovered(string query) =>
        IsPostalCode(query) ? $"Por ahora no llegamos al CP {query.Trim()}." : $"Por ahora no llegamos a {query.Trim()}.";

    public static bool IsPostalCode(string query) => query.Trim() is { Length: 5 } cp && cp.All(char.IsAsciiDigit);

    /// <summary>"La Otra Banda (CP 01090)", or with several colonias "Guadalupe Inn y Florida (CP 01020)".</summary>
    public static string Place(IReadOnlyList<string> colonias, string postalCode)
    {
        var names = colonias.Distinct().ToList();
        var list = names.Count switch
        {
            0 => "",
            1 => names[0],
            <= 3 => $"{string.Join(", ", names[..^1])} y {names[^1]}",
            _ => $"{string.Join(", ", names.Take(2))} y {names.Count - 2} colonias más",
        };
        return list.Length == 0 ? $"el CP {postalCode}" : $"{list} (CP {postalCode})";
    }
}
