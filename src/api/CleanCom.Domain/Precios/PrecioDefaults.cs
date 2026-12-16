namespace CleanCom.Domain.Precios;

/// <param name="Aliases">Earlier names of the línea de servicio, so restoring the list renames it instead of adding another.</param>
public record PrecioGroupDefault(string Name, string Icon, IReadOnlyList<string> Aliases, IReadOnlyList<(string Name, decimal Amount, PrecioUnit Unit)> Items);

/// <summary>
/// The original price list: «MKT Lista Precios 2026 AA Simplificada». It is loaded the first time and "Regresar a la
/// lista original" in Precios restores it.
/// </summary>
public static class PrecioDefaults
{
    public const string ListName = "Lista original 2026 AA";

    private const PrecioUnit P = PrecioUnit.Pieza;

    public static IReadOnlyList<PrecioGroupDefault> Groups { get; } =
    [
        new("Tintorería", "🧥", [],
        [
            ("Camisa / blusa", 89, P), ("Playera / polo", 89, P), ("Pantalón / jeans", 89, P), ("Falda", 89, P),
            ("Saco", 89, P), ("Suéter / sudadera", 89, P), ("Chaleco", 89, P), ("Corbata / moño", 89, P),
            ("Bufanda / mascada", 89, P), ("Vestido", 119, P), ("Falda tableada", 129, P),
            ("Abrigo / chamarra / gabardina", 159, P), ("Traje 2 piezas", 199, P), ("Conjunto 2 piezas", 199, P),
        ]),
        new("Planchado", "🧺", ["Planchaduría"],
        [
            ("Camisa / blusa", 59, P), ("Playera / polo", 59, P), ("Pantalón", 59, P), ("Saco", 59, P),
            ("Vestido", 59, P), ("Media docena (6 prendas)", 160, P), ("Docena (12 prendas)", 260, P),
        ]),
        new("Lavandería", "🫧", [],
        [
            ("Lavandería por kilo", 69, PrecioUnit.Kg),
        ]),
        new("Blancos y hogar", "🛏️", [],
        [
            ("Edredón", 235, P), ("Cobertor / colcha", 235, P), ("Cubre colchón", 235, P), ("Cortina", 235, P),
            ("Juego de sábanas", 159, P), ("Cubre cama", 159, P), ("Almohada", 149, P), ("Tapete de baño", 159, P),
            ("Cojín", 89, P), ("Mantel", 89, P),
        ]),
        new("Calzado (7shoes)", "👟", ["Calzado"],
        [
            ("Tenis estándar", 189, P), ("Tenis junior", 169, P), ("Bota tipo Timberland", 249, P),
        ]),
        new("Sastrería", "🧵", [],
        [
            ("Dobladillo", 169, P), ("Medio dobladillo", 109, P), ("Cambio de cierre", 169, P), ("Ajuste de talla", 275, P),
            ("Largo de manga", 275, P), ("Colocar botón", 39, P),
        ]),
        new("Piel y especiales", "✨", [],
        [
            ("Chamarra piel / gamuza", 1199, P), ("Abrigo piel / gamuza", 1299, P), ("Bolso", 459, P),
            ("Tapete / alfombra chica", 459, P), ("Vestido de XV años", 799, P), ("Vestido de novia", 1119, P),
        ]),
    ];
}
