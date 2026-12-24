using CleanCom.Domain.Common;

namespace CleanCom.Domain.Catalogs;

/// <summary>
/// Forma de pago of the reference charges, the corte de caja and the promotions (docs/03-reglas-de-negocio.md, Cobro).
/// Edited in Operación › Formas de pago: added, renamed, ordered, turned off. Never deleted; one turned off keeps the
/// payments already recorded with it, and the chofer no longer sees it.
/// </summary>
public class FormaPago : Entity, IActivatable
{
    /// <summary>"Efectivo", "Tarjeta de crédito", "CoDi".</summary>
    public string Name { get; set; } = "";
    /// <summary>Position in the lists, from the lowest.</summary>
    public int SortOrder { get; set; }
    public bool Active { get; set; } = true;

    /// <summary>
    /// The initial catalog (confirmed with CleanCom on Dec 24, 2026). Ids 1, 5 and 6 are the former fixed values
    /// Efectivo, Transferencia and Tarjeta, which the migration converts; Tarjeta starts off.
    /// </summary>
    public static readonly (int Id, string Name, bool Active)[] Defaults =
    [
        (1, "Efectivo", true),
        (2, "Tarjeta de crédito", true),
        (3, "Tarjeta de débito", true),
        (4, "CoDi", true),
        (5, "Transferencia", true),
        (6, "Tarjeta", false),
    ];
}
