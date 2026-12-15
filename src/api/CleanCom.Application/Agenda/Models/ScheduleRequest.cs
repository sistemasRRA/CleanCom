using CleanCom.Application.Precios;
using CleanCom.Domain.Pedidos;

namespace CleanCom.Application.Agenda;

/// <summary>
/// Schedule a recolección for a saved invitado and address.
/// </summary>
/// <param name="SpecificTime">Only with <see cref="Turno.HoraEspecifica"/>. Office only.</param>
/// <param name="Priority">Office only.</param>
/// <param name="RegisteredAt">Hora de registro. Empty = now; the office may set an earlier one.</param>
/// <param name="Date">Another visit day chosen from the list. Empty = the first one with cupo.</param>
/// <param name="BeneficioIds">Sellos or cupones of the invitado to apply: reserved for this pedido and used when its
/// recolección closes.</param>
/// <param name="Prendas">Optional: garments from the price list (Precios). Each one brings its línea, and without
/// <paramref name="GarmentsApprox"/> their pieces become the prendas aproximadas. They are saved with the pedido at
/// today's price.</param>
public record ScheduleRequest(
    int InvitadoId,
    int AddressId,
    Turno Turno,
    TimeOnly? SpecificTime,
    bool Priority,
    int? GarmentsApprox,
    string? DriverNotes,
    IReadOnlyList<int>? LineaServicioIds,
    DateTimeOffset? RegisteredAt,
    DateOnly? Date,
    IReadOnlyList<int>? BeneficioIds = null,
    IReadOnlyList<CotizarItemRequest>? Prendas = null);
