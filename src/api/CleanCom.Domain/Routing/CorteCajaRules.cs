using CleanCom.Domain.Common;

namespace CleanCom.Domain.Routing;

/// <summary>A forma de pago of a corte de caja with its three amounts and differences.</summary>
/// <param name="Registered">Recorded by the chofer in the visits (reference payments).</param>
/// <param name="Declared">Declared by the chofer at the end of the shift.</param>
/// <param name="Pos">Official, from the POS; null when not compared.</param>
public readonly record struct CorteLine(int FormaPagoId, decimal Registered, decimal Declared, decimal? Pos)
{
    /// <summary>Declared minus recorded in the visits: negative when money is missing.</summary>
    public decimal VsRegistered => Declared - Registered;

    /// <summary>Declared minus the POS: negative when money is missing; null when there is no POS amount.</summary>
    public decimal? VsPos => Pos is { } pos ? Declared - pos : null;

    public bool HasDifference => VsRegistered != 0 || VsPos is { } d && d != 0;
}

/// <summary>
/// Corte de caja (docs/03-reglas-de-negocio.md, Cobro): what the chofer declares is compared against what they
/// recorded in the visits and against the POS. The office closes it with a folio; with differences it has to write
/// why.
/// </summary>
public static class CorteCajaRules
{
    /// <summary>
    /// The formas de pago of the catalog in their order, with what each source says (a missing amount counts as 0):
    /// every active one, and one turned off only when a source has an amount in it (so nothing recorded is hidden).
    /// </summary>
    /// <param name="formas">The whole catalog, already in order.</param>
    public static IReadOnlyList<CorteLine> Lines(
        IReadOnlyList<(int Id, bool Active)> formas,
        IReadOnlyDictionary<int, decimal> registered,
        IReadOnlyDictionary<int, decimal> declared,
        IReadOnlyDictionary<int, decimal?> pos) =>
        formas
            .Where(f => f.Active || registered.GetValueOrDefault(f.Id) != 0 || declared.GetValueOrDefault(f.Id) != 0 || pos.GetValueOrDefault(f.Id) is not null)
            .Select(f => new CorteLine(f.Id, registered.GetValueOrDefault(f.Id), declared.GetValueOrDefault(f.Id), pos.GetValueOrDefault(f.Id)))
            .ToList();

    /// <summary>"CC-20261126-F": the date and the ruta, unique because there is one corte per ruta and day.</summary>
    public static string Folio(DateOnly date, string rutaCode) => $"CC-{date:yyyyMMdd}-{rutaCode}";

    /// <summary>Throws with the reason, in Spanish, when the office cannot close the corte.</summary>
    public static void EnsureCanClose(bool closed, IReadOnlyList<CorteLine> lines, string? notes)
    {
        if (closed)
        {
            throw new DomainException("Este corte ya está cerrado.");
        }
        if (lines.Any(l => l.HasDifference) && string.IsNullOrWhiteSpace(notes))
        {
            throw new DomainException("Hay diferencias: anota qué pasó antes de cerrar el corte.");
        }
    }

    /// <summary>
    /// Reopening a closed corte (only with the permiso reabrir-cortes) needs a reason, which is kept with who did it.
    /// </summary>
    public static void EnsureCanReopen(bool closed, string? reason)
    {
        if (!closed)
        {
            throw new DomainException("Este corte no está cerrado.");
        }
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Escribe por qué se reabre el corte.");
        }
    }
}
