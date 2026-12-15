using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;

namespace CleanCom.Domain.People;

/// <summary>
/// Chofer on the payroll. May or may not have a user to sign in to the app.
/// </summary>
public class Operador : Entity, IActivatable
{
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public int? UsualRutaId { get; set; }
    public Ruta? UsualRuta { get; set; }
    /// <summary>The unidad this chofer usually drives: the one of the day when the office assigns none (FleetRules.DayUnidad).</summary>
    public CleanCom.Domain.Fleet.Unidad? UsualUnidad { get; set; }
    public int? UsualUnidadId { get; set; }
    public bool Active { get; set; } = true;
    public int? UserId { get; set; }
}
