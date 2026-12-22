using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;
using CleanCom.Domain.People;

namespace CleanCom.Domain.Routing;

/// <summary>
/// A ruta on a given date: one per ruta and date. Created the first time something is scheduled for that day, or when
/// the chofer starts the shift.
/// </summary>
public class RutaDia : Entity
{
    public int RutaId { get; set; }
    public Ruta? Ruta { get; set; }
    public DateOnly Date { get; set; }
    public int? OperadorId { get; set; }
    public Operador? Operador { get; set; }
    /// <summary>The vehicle that does the ruta that day.</summary>
    public int? UnidadId { get; set; }
    public CleanCom.Domain.Fleet.Unidad? Unidad { get; set; }

    /// <summary>Inicio de turno in the chofer app, with the odometer reading.</summary>
    public DateTimeOffset? ShiftStartedAt { get; set; }
    public int? StartKm { get; set; }
    /// <summary>Local id of the app's "iniciar turno"; a resend after losing signal is answered without an error.</summary>
    public string? ShiftStartLocalId { get; set; }
    /// <summary>Fin de turno: back at the base, with the odometer reading and the declared payments (CorteCaja).</summary>
    public DateTimeOffset? ShiftEndedAt { get; set; }
    public int? EndKm { get; set; }
    public string? ShiftEndLocalId { get; set; }
    /// <summary>User of the office who closed the shift for the chofer (permiso cerrar-turnos); null when the chofer did.</summary>
    public int? ShiftEndedBy { get; set; }

    /// <summary>Pausa de comida in the chofer app ("Salir a comer"); see <see cref="LunchRules"/>.</summary>
    public DateTimeOffset? LunchStartedAt { get; set; }
    public string? LunchStartLocalId { get; set; }
    /// <summary>"Regresé de comer"; also set when the chofer leaves to a parada or closes the shift without it.</summary>
    public DateTimeOffset? LunchEndedAt { get; set; }
    public string? LunchEndLocalId { get; set; }

    /// <summary>Optional photos of the dashboard (UnidadDocument FotoTablero) at the start and the end of the shift.</summary>
    public int? StartPhotoId { get; set; }
    public int? EndPhotoId { get; set; }

    /// <summary>
    /// The paradas the order was last calculated with (<see cref="AutoOptimizeRules.Stamp"/>): by Optimizar, by itself or
    /// in a suggestion. When the active paradas no longer match, some were added or removed since, and the job
    /// "optimizar-rutas" orders the ruta again (before the shift) or suggests an order (during it).
    /// </summary>
    public string? OrderStamp { get; set; }
    /// <summary>When the daily automatic optimization (Ruta.OptimizacionHora) handled this ruta day, done or not.</summary>
    public DateTimeOffset? AutoOptimizedAt { get; set; }

    /// <summary>
    /// Order suggested during the shift (ids of the pending paradas, comma separated); only Logística applies it
    /// (docs/03-reglas-de-negocio.md, Rutas, rule 5). Null when there is none.
    /// </summary>
    public string? SuggestedOrder { get; set; }
    public DateTimeOffset? SuggestedAt { get; set; }
    /// <summary>Why it was suggested and what it improves, in Spanish ("Parada nueva: … Regreso 17:40 en lugar de 18:05.").</summary>
    public string? SuggestionText { get; set; }
    /// <summary>The parada whose delay already led to a suggestion check, so each delay is checked once.</summary>
    public int? LateCheckedParadaId { get; set; }

    public List<Parada> Paradas { get; set; } = [];
    public List<Viaje> Viajes { get; set; } = [];
}
