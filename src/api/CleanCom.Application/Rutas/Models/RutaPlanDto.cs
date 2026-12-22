namespace CleanCom.Application.Rutas;

/// <summary>One ruta on one day: chofer, paradas in order with estimated times, km, return and alerts.</summary>
/// <param name="RutaDiaId">Null while nothing is scheduled for the ruta that day.</param>
/// <param name="OperadorIsUsual">No chofer was assigned for the day: it is the operador whose usual ruta this is.</param>
/// <param name="UnidadIsUsual">No unidad was assigned for the day: it is the chofer's usual one, fixed when the shift starts.</param>
/// <param name="Optimized">Every parada has a position; false when new ones arrived after optimizing.</param>
/// <param name="Alerts">Before saving (docs/03-reglas-de-negocio.md, Rutas, rule 6), in Spanish.</param>
/// <param name="Suggestion">A better order for what is left, found during the shift, waiting for Logística (rule 5).</param>
public record RutaPlanDto(
    int RutaId,
    string Code,
    string Name,
    string Color,
    int? RutaDiaId,
    int? OperadorId,
    string? OperadorName,
    bool OperadorIsUsual,
    int Occupied,
    int Cupo,
    bool Optimized,
    TimeOnly Departure,
    TimeOnly? LunchStart,
    TimeOnly ReturnAt,
    TimeOnly MaxReturn,
    double Km,
    int Garments,
    int Capacity,
    IReadOnlyList<string> Alerts,
    IReadOnlyList<RutaPlanParadaDto> Paradas,
    int? UnidadId = null,
    string? UnidadPlate = null,
    bool UnidadIsUsual = false,
    RutaSuggestionDto? Suggestion = null);

/// <summary>An order suggested during the shift for the pending paradas; Logística applies or discards it.</summary>
/// <param name="Text">Why and what it improves ("Parada nueva: … Regreso estimado a las 17:40 en lugar de las 18:05.").</param>
/// <param name="Paradas">The pending paradas in the suggested order.</param>
public record RutaSuggestionDto(string Text, DateTimeOffset At, IReadOnlyList<RutaSuggestionParadaDto> Paradas);

/// <param name="Order">Its place in the ruta with the suggested order.</param>
/// <param name="CurrentOrder">Its place now.</param>
public record RutaSuggestionParadaDto(int Id, int Order, int CurrentOrder, string? Name);
