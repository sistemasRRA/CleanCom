namespace CleanCom.Application.Catalogs;

/// <summary>A forma de pago of the catalog (Operación › Formas de pago).</summary>
public record FormaPagoDto(int Id, string Name, int SortOrder, bool Active);

/// <summary>Adds or changes a forma de pago. Turned off, the chofer no longer sees it; what was recorded keeps it.</summary>
public record SaveFormaPagoRequest(string Name, int SortOrder, bool Active = true);
