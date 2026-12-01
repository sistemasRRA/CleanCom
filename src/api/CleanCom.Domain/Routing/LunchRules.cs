using CleanCom.Domain.Common;

namespace CleanCom.Domain.Routing;

/// <summary>
/// The lunch break of the chofer (docs/03-reglas-de-negocio.md, Comida del chofer): once a day, with the shift open and
/// between visits. Back from lunch, the pending paradas are timed again from that moment.
/// </summary>
public static class LunchRules
{
    /// <summary>Throws, in Spanish, when the chofer cannot go to lunch now.</summary>
    /// <param name="visitInProgress">A parada en camino or en sitio.</param>
    public static void EnsureCanStart(DateTimeOffset? startedAt, bool visitInProgress)
    {
        if (startedAt is not null)
        {
            throw new DomainException("Ya tomaste tu comida hoy.");
        }
        if (visitInProgress)
        {
            throw new DomainException("Termina la visita en curso antes de salir a comer.");
        }
    }

    /// <summary>Throws, in Spanish, when there is no lunch to end.</summary>
    public static void EnsureCanEnd(DateTimeOffset? startedAt, DateTimeOffset? endedAt)
    {
        if (startedAt is null)
        {
            throw new DomainException("No has salido a comer.");
        }
        if (endedAt is not null)
        {
            throw new DomainException("Ya regresaste de comer.");
        }
    }

    /// <summary>The end of a lunch, never before it started (a phone clock behind).</summary>
    public static DateTimeOffset End(DateTimeOffset startedAt, DateTimeOffset at) => at < startedAt ? startedAt : at;

    /// <summary>
    /// The real lunch as the planner uses it, in minutes since midnight: where it goes (after the last parada closed
    /// before it started; null when none was) and when the chofer is back (the real end, or start + Comida.Minutos
    /// while still eating). Example: left to eat at 13:10 with 60 minutes and not back yet → back at 14:10.
    /// </summary>
    public static RealLunch Real(int startMinute, int? endMinute, int lunchMinutes, int? afterParadaId) =>
        new(afterParadaId, startMinute, endMinute ?? startMinute + lunchMinutes);
}

/// <summary>The lunch the chofer really took.</summary>
/// <param name="AfterParadaId">The parada it went after; null when it was before the first one.</param>
/// <param name="Start">Minutes since midnight.</param>
/// <param name="Back">When the chofer is (or will be) back, minutes since midnight.</param>
public record RealLunch(int? AfterParadaId, int Start, int Back);
