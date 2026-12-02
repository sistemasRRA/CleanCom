namespace CleanCom.Application.Inicio;

/// <summary>
/// Answer of <c>GET /inicio</c>: the office home's "Tu día" (docs/pantallas/oficina/inicio.md). Each block is null when
/// the user's role cannot see the screen it comes from, so the home only shows what the user can open.
/// </summary>
/// <param name="NonWorkingReason">Reason when today is a día inhábil; null otherwise.</param>
/// <param name="Operacion">Today's rutas (Panel del día or Rutas).</param>
/// <param name="Cupo">Occupancy of today and the next days (Agendar).</param>
/// <param name="AvisosSinAtender">Notices of the bell not attended yet, the same ones the bell counts.</param>
/// <param name="LlamarHoy">Invitados in "Llamar hoy" of the CRM.</param>
/// <param name="UnidadesConPendientes">Unidades with something to act on (Unidades).</param>
/// <param name="PedidosEnPlanta">Pedidos en planta or listos (Pedidos or Tickets en planta).</param>
public record InicioDto(
    DateOnly Today,
    string TodayLabel,
    string? NonWorkingReason,
    InicioOperacionDto? Operacion,
    IReadOnlyList<InicioCupoDto>? Cupo,
    int? AvisosSinAtender,
    int? LlamarHoy,
    int? UnidadesConPendientes,
    int? PedidosEnPlanta);

/// <summary>Today's visits of all the rutas, as the Panel del día counts them.</summary>
/// <param name="Paradas">Visits of the day (leaving, coming back and lunch are not).</param>
/// <param name="Closed">Visits realizadas or no realizadas.</param>
/// <param name="RutasWithAlerts">Rutas with an atraso, horas extra, no GPS, no unidad or another alert of the plan.</param>
/// <param name="Pending">Items of the Panel's pending tray (past paradas open, listos without entrega, long in planta).</param>
public record InicioOperacionDto(
    int Rutas,
    int Paradas,
    int Closed,
    int Recolecciones,
    int RecoleccionesPlanned,
    int Entregas,
    int EntregasPlanned,
    int RutasWithAlerts,
    int Pending);

/// <summary>A day's paradas that take cupo (fixed ones included) against the cupo of all the rutas.</summary>
/// <param name="NonWorking">Reason when the day is a día inhábil; null otherwise.</param>
public record InicioCupoDto(DateOnly Date, string Label, string? NonWorking, int Occupied, int Cupo);
