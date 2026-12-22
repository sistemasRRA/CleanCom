using System.Security.Cryptography;
using System.Text;

namespace CleanCom.Domain.Routing;

/// <summary>What <see cref="AutoOptimizeRules.LateParada"/> needs to know about a parada, in the order of the ruta.</summary>
public readonly record struct LateCheck(int Id, ParadaState State, DateTimeOffset? EstimatedArrival, DateTimeOffset? ArrivedAt);

/// <summary>
/// When a ruta is ordered without anyone pressing Optimizar (docs/03-reglas-de-negocio.md, Rutas y optimización, rule 5):
/// before the shift starts, each parada added, removed or moved by hand orders it again, and every ruta of the day is
/// optimized at Ruta.OptimizacionHora; once the shift started, the order only changes when Logística applies a
/// suggestion (a parada added or removed, or the chofer late by Ruta.RetrasoSugerenciaMinutos).
/// </summary>
public static class AutoOptimizeRules
{
    /// <summary>
    /// A short fingerprint of the active paradas of a ruta day (their ids, in any order). It changes when one is added
    /// or removed, not when one is moved or the chofer works on it.
    /// </summary>
    public static string Stamp(IEnumerable<int> paradaIds)
    {
        var text = string.Join(',', paradaIds.Order());
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)), 0, 16);
    }

    /// <summary>The order may change by itself: the day has not passed and the chofer has not started the shift.</summary>
    public static bool ReordersByItself(RutaDia d, DateOnly today) =>
        d.Date >= today && d.ShiftStartedAt is null && d.ShiftEndedAt is null;

    /// <summary>The chofer is on the ruta today: the order only changes by a suggestion that Logística applies.</summary>
    public static bool OnShift(RutaDia d, DateOnly today) =>
        d.Date == today && d.ShiftStartedAt is not null && d.ShiftEndedAt is null;

    /// <summary>The daily automatic optimization of <paramref name="d"/> is due: its time came today and it was not done yet.</summary>
    public static bool DailyDue(RutaDia d, DateOnly today, TimeOnly now, TimeOnly runAt) =>
        d.Date == today && d.AutoOptimizedAt is null && now >= runAt;

    /// <summary>
    /// The next parada the chofer has not reached, when it is late by more than <paramref name="minutes"/> against the
    /// estimated arrival kept at the start of the shift; null when the chofer is on time (or there is nothing to compare).
    /// </summary>
    /// <param name="ordered">The paradas in the order of the ruta.</param>
    public static (int ParadaId, int MinutesLate)? LateParada(IEnumerable<LateCheck> ordered, DateTimeOffset now, int minutes)
    {
        var next = ordered.FirstOrDefault(p => p.ArrivedAt is null && p.State is ParadaState.Pendiente or ParadaState.EnCamino);
        if (next.EstimatedArrival is not { } estimated)
        {
            return null;
        }
        var late = (int)Math.Floor((now - estimated).TotalMinutes);
        return late > minutes ? (next.Id, late) : null;
    }

    /// <summary>
    /// The suggested order is worth showing: it costs less (<see cref="RoutePlanner.Cost"/>) by at least a minute, and it
    /// is not the order the ruta already has.
    /// </summary>
    public static bool Improves(IReadOnlyList<int> current, double currentCost, IReadOnlyList<int> suggested, double suggestedCost) =>
        !current.SequenceEqual(suggested) && currentCost - suggestedCost >= 1;

    /// <summary>Ids kept as text in <see cref="RutaDia.SuggestedOrder"/>.</summary>
    public static string Join(IEnumerable<int> ids) => string.Join(',', ids);

    public static IReadOnlyList<int> Split(string? ids) =>
        string.IsNullOrWhiteSpace(ids) ? [] : ids.Split(',').Select(int.Parse).ToList();
}
