using static CleanCom.Domain.Operations.SettingKeys;
using T = CleanCom.Domain.Operations.SettingValueType;

namespace CleanCom.Domain.Operations;

/// <param name="PerRuta">Can be overridden per ruta (marked (R) in the business rules).</param>
/// <param name="Description">Shown on the Operación screen, so it is written in Spanish.</param>
/// <param name="Optional">Text that may be left empty.</param>
/// <param name="Retired">No longer used: hidden in Operación and cannot be changed. It stays in the list so the seeded
/// rows keep their ids (see <see cref="SettingCatalog.SeededCount"/>).</param>
public record SettingDefinition(string Key, SettingValueType Type, string InitialValue, string Description, bool PerRuta = false, bool Optional = false, bool Retired = false);

/// <summary>
/// Valid keys with their type and initial value, as listed in docs/03-reglas-de-negocio.md.
/// </summary>
public static class SettingCatalog
{
    public static IReadOnlyList<SettingDefinition> Definitions { get; } =
    [
        new(AgendaCorteSameDay, T.Time, "13:00", "Después de esta hora ya no entra el mismo día"),
        new(AgendaCorteDayChange, T.Time, "12:00", "Cambio de día desde la app del invitado"),
        new(AgendaCorteCancellation, T.Time, "13:00", "Cancelación desde la app del invitado, hasta esta hora del día anterior a la recolección"),
        new(RutaBaseDeparture, T.Time, "09:00", "Salida de la base"),
        new(RutaMaxReturnTime, T.Time, "18:00", "Fin de ruta y alerta de horas extra", PerRuta: true),
        new(RutaMaxReturnTimeSaturday, T.Time, "14:00", "Fin de ruta en sábado", PerRuta: true),
        new(TurnoMorning, T.TimeRange, "09:00-13:00", "Turno de la mañana"),
        new(TurnoAfternoon, T.TimeRange, "13:00-18:00", "Turno de la tarde"),
        new(LunchMinutes, T.Integer, "60", "Duración de la comida dentro de la ruta"),
        new(LunchFrom, T.Time, "13:00", "Hora a partir de la cual se toma la comida"),
        new(RutaRecoleccionGoal, T.Integer, "10", "Meta de recolecciones por ruta al día", PerRuta: true),
        new(RutaCupoParadas, T.Integer, "14", "Paradas máximas por ruta al día; las fijas cuentan", PerRuta: true),
        new(UnidadGarmentCapacity, T.Integer, "140", "Prendas que caben en la unidad; aviso en planeación"),
        new(PlantaProcessingDays, T.Integer, "3", "Días de proceso cuando la línea de servicio no tiene los suyos"),
        new(ParadaRecoleccionMinutes, T.Integer, "15", "Minutos por recolección para horas estimadas"),
        new(ParadaEntregaMinutes, T.Integer, "10", "Minutos por entrega para horas estimadas"),
        new(ParadaTransferMinutes, T.Integer, "12", "Minutos por traslado o insumos"),
        new(GpsToleranceMeters, T.Integer, "300", "Distancia máxima para validar llegada y evidencia"),
        new(VisitPhotoRequired, T.Boolean, "true", "Foto obligatoria en cada visita"),
        new(VisitOrderRequired, T.Boolean, "true", "El chofer registra las paradas en el orden asignado"),
        new(FixedDaysAhead, T.Integer, "7", "Días hacia adelante que se generan las paradas fijas"),
        new(CrmNewDays, T.Integer, "45", "Días desde el primer servicio para considerar nuevo al invitado"),
        new(CrmInactiveDays, T.Integer, "120", "Días sin servicio para inactivo; también define recuperado y perdido"),
        new(CrmAtRiskFactor, T.Decimal, "2", "Veces su frecuencia sin pedir para estar en riesgo"),
        new(BaseAddress, T.Text, "Calz. de los Leones 165, Los Alpes, Álvaro Obregón, 01710", "Ya no se usa: la base es el lugar tipo Base de Operación › Tiendas y bodegas", Retired: true),
        new(BaseLocation, T.Coordinate, "19.3608092,-99.1968494", "Ya no se usa: la base es el lugar tipo Base de Operación › Tiendas y bodegas", Retired: true),
        // New keys go last: the seed gives each of the first SeededCount definitions the id of its position.
        new(CrmNoAnswerDays, T.Integer, "1", "Días para volver a llamar si no contestó"),
        new(CrmCallLaterDays, T.Integer, "3", "Días para volver a llamar si pidió que le llamaran después"),
        new(CrmNotNowDays, T.Integer, "21", "Días para volver a llamar si dijo que no por ahora"),
        new(RutaAverageSpeed, T.Decimal, "18", "Velocidad promedio en km/h para estimar traslados en línea recta (motor LineaRecta o cuando el motor de rutas no responde)"),
        new(RutaDistanceFactor, T.Decimal, "1.4", "Distancia en calle respecto a la línea recta, para estimar traslados en línea recta (motor LineaRecta o cuando el motor de rutas no responde)"),
        new(ParadaSpecificTimeWindow, T.Integer, "30", "Minutos antes y después de una hora específica que forman su ventana"),
        new(GpsHistorySeconds, T.Integer, "120", "Cada cuántos segundos se guarda la ubicación del chofer en el historial del recorrido"),
        new(GpsHistoryMeters, T.Integer, "100", "Metros que debe moverse el chofer para guardar su ubicación antes de tiempo"),
        new(UnidadServiceEveryKm, T.Integer, "10000", "Kilómetros entre servicios de una unidad, si la unidad no tiene los suyos"),
        new(UnidadServiceEveryMonths, T.Integer, "6", "Meses entre servicios de una unidad, si la unidad no tiene los suyos"),
        new(ParadaArrivalToleranceMinutes, T.Integer, "15", "Minutos antes o después de la hora estimada para contar una llegada a tiempo y avisar atraso"),
        new(GpsNoSignalMinutes, T.Integer, "10", "Minutos sin ubicación del chofer en ruta para avisar \"sin GPS\" en el Panel del día"),
        new(AccessCodeMinutes, T.Integer, "10", "Minutos que vale el código de acceso de la app del invitado"),
        new(AccessCodeAttempts, T.Integer, "5", "Intentos para escribir bien el código de acceso"),
        new(AccessCodeResendSeconds, T.Integer, "60", "Segundos de espera para pedir otro código de acceso"),
        new(AccessCodesPerHour, T.Integer, "5", "Códigos de acceso que se pueden pedir por hora para un mismo celular"),
        new(PromocionesSellosGoal, T.Integer, "40", "Meta de canje de los sellos, en porcentaje"),
        new(PromocionesCuponeraGoal, T.Integer, "30", "Meta de canje de la cuponera de bienvenida, en porcentaje"),
        new(PromocionesSelloCap, T.Integer, "30", "Porcentaje máximo de los sellos otorgados que puede tener un solo sello antes de avisar"),
        new(UnidadMaxKmPerShift, T.Integer, "400", "Kilómetros en un turno a partir de los cuales la app del chofer pide confirmar el kilometraje"),
        new(AppInvitadoInvitation, T.Text, "Hola {nombre}, ya puedes pedir tu recolección y seguir a tu chofer desde la app de CleanCom. Búscala como CleanCom en App Store o Google Play.", "Mensaje de WhatsApp para invitar a un invitado a la app; {nombre} es su primer nombre. Agrega el link de descarga cuando la app esté publicada"),
        // From here on, no seeded row (see SeededCount).
        new(RutaLateWeight, T.Decimal, "10", "Al optimizar una ruta, cuántos minutos de manejo vale cada minuto que se llegaría tarde a una parada. Solo con el optimizador propio"),
        new(RutaSlackWeight, T.Decimal, "0.2", "Al optimizar una ruta, cuánto pesa cada minuto que le sobra a una parada antes de que cierre su horario: entre más alto, antes va la que cierra primero, aunque quede más lejos. Solo con el optimizador propio"),
        new(RutaTrafficFactor, T.Decimal, "1", "Multiplica los minutos de los motores de rutas que calculan con calles libres (GraphHopper): 1.5 significa que el tráfico alarga 50% los traslados. Se calibra con las llegadas reales"),
        new(ChecklistToleranceMinutes, T.Integer, "20", "Minutos después de la salida de la base (o del regreso de la ruta) para hacer el checklist del turno y subir sus fotos; pasado ese tiempo, si falta algo, se manda el correo de aviso"),
        new(ChecklistAlertEmails, T.EmailList, "hola@cleancom.mx, marketing@7clean.mx, administracion@7clean.mx, luismiguel@ruizripol.mx", "Correos que reciben el aviso cuando un chofer no hizo su checklist de inicio o de cierre de turno, o le faltan fotos. Separados por coma"),
        new(SucursalPhotoRequired, T.Boolean, "true", "Foto obligatoria cuando el chofer entrega un pedido en una sucursal o lo recibe de una sucursal"),
        new(CotizacionNote, T.Text, "", "Nota al final de cada cotización de Responder rápido y de la app del invitado, por ejemplo: Recolección y entrega sin costo en tu zona. Puede quedar vacía", Optional: true),
        new(PinAttempts, T.Integer, "5", "Intentos para escribir bien el PIN de la app del invitado; al agotarlos el PIN se bloquea y entra con un código para crear uno nuevo"),
        new(InvitadoSessionDays, T.Integer, "90", "Días que la app del invitado mantiene la sesión abierta sin usarse; cada vez que la usa vuelven a contar"),
        new(PasswordResetMinutes, T.Integer, "60", "Minutos que vale la liga para restablecer la contraseña de oficina que llega por correo"),
        new(PasswordResetsPerHour, T.Integer, "3", "Ligas para restablecer la contraseña que se pueden pedir por hora para un mismo usuario; las demás no se mandan"),
        new(EmailFooterSlogan, T.Text, "Recolección y entrega de tu ropa, impecable y a tiempo.", "Lema del banner al final de los correos del sistema. Puede quedar vacío", Optional: true),
        new(EmailFooterDescription, T.Text, "Tintorería a domicilio · Ciudad de México (CDMX)", "Línea bajo el logo en el pie de los correos del sistema. Puede quedar vacía", Optional: true),
        new(EmailFooterWhatsApp, T.Text, "56 1001 9101", "WhatsApp de CleanCom en el pie de los correos del sistema (10 dígitos). Puede quedar vacío", Optional: true),
        new(EmailFooterEmail, T.Text, "hola@cleancom.mx", "Correo de contacto en el pie de los correos del sistema. Puede quedar vacío", Optional: true),
        new(FleetSummaryWeekday, T.Integer, "1", "Día de la semana del resumen semanal de flota por correo: 1 lunes, 2 martes, 3 miércoles, 4 jueves, 5 viernes, 6 sábado, 7 domingo; 0 lo apaga"),
        new(FleetSummaryTime, T.Time, "07:00", "Hora a partir de la cual sale el resumen semanal de flota ese día"),
        new(FleetSummaryDays, T.Integer, "30", "Días hacia adelante que cubre el resumen semanal de flota (además de lo ya vencido)"),
        new(RutaAutoOptimize, T.Boolean, "true", "Reacomodo automático cuando cambian las paradas: antes de que el chofer inicie el turno, cada parada nueva, cancelada o movida a mano reacomoda sola la ruta; con el turno iniciado solo se sugiere un nuevo orden que Logística aplica"),
        new(RutaDailyOptimize, T.Boolean, "true", "Optimización diaria: a la hora de Ruta.OptimizacionHora se optimizan solas las rutas del día que el chofer aún no inicia, con aviso en la campana"),
        new(RutaAutoOptimizeTime, T.Time, "07:00", "Hora de la optimización diaria de las rutas del día. El resultado llega a la campana"),
        new(RutaLateSuggestion, T.Boolean, "true", "Con el turno iniciado, si el chofer va tarde más de Ruta.RetrasoSugerenciaMinutos, se sugiere a Logística un nuevo orden de lo que falta. La ruta no cambia hasta que Logística lo aplica"),
        new(RutaSuggestionDelayMinutes, T.Integer, "15", "Minutos de retraso del chofer contra su hora estimada a partir de los cuales se sugiere a Logística un nuevo orden de la ruta"),
    ];

    /// <summary>
    /// The first definitions, seeded as rows with the id of their position. Keys added later have no seeded row: until
    /// the office changes them in Operación, their value is <see cref="SettingDefinition.InitialValue"/>. A seeded row
    /// would take an id that a change saved in Operación may already have (each change is a new row).
    /// </summary>
    public const int SeededCount = 47;

    /// <summary>Since when the initial values apply (the same date as the seeded rows).</summary>
    public static readonly DateTimeOffset InitialEffectiveFrom = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly Dictionary<string, SettingDefinition> ByKey =
        Definitions.ToDictionary(d => d.Key, StringComparer.Ordinal);

    public static SettingDefinition? Find(string key) => ByKey.GetValueOrDefault(key);
}
