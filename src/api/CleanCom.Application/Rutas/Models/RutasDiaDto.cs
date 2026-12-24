namespace CleanCom.Application.Rutas;

/// <summary>Answer of <c>GET /rutas/dia</c>: every active ruta on a day.</summary>
/// <param name="Estimate">How times and km are estimated, in Spanish.</param>
/// <param name="BaseName">The base (Leones), the lugar of type Base where every ruta starts and ends.</param>
/// <param name="BaseLat">The base's coordinates, for the map.</param>
public record RutasDiaDto(
    DateOnly Date,
    string Label,
    string? NonWorkingReason,
    string Estimate,
    IReadOnlyList<RutaPlanDto> Rutas,
    string BaseName,
    double BaseLat,
    double BaseLng);
