namespace CleanCom.Application.Access;

/// <param name="UsualUnidadId">The unidad the chofer usually drives: the one of the day when the office assigns none.</param>
public record SaveOperadorRequest(string Name, string? Phone, int? UsualRutaId, bool Active = true, int? UsualUnidadId = null);
