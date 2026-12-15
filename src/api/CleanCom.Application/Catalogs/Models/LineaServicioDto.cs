namespace CleanCom.Application.Catalogs;

public record LineaServicioDto(int Id, string Name, int? ProcessingDays, bool Active, string? Icon = null);
