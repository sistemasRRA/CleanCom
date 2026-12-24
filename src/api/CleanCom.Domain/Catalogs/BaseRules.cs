namespace CleanCom.Domain.Catalogs;

/// <summary>
/// The base is the active <see cref="Lugar"/> of type <see cref="LugarType.Base"/>: every ruta leaves from it and returns
/// to it (docs/03-reglas-de-negocio.md#rutas-y-optimización). There is always exactly one, with coordinates.
/// </summary>
public static class BaseRules
{
    /// <summary>Whether a lugar with these values counts as the base.</summary>
    public static bool IsBase(LugarType type, bool active) => type == LugarType.Base && active;

    /// <summary>
    /// Why a lugar cannot be saved with these values, or null when it can.
    /// </summary>
    /// <param name="name">The lugar's name as it is now (the base's current name when it is the base).</param>
    /// <param name="wasBase">The lugar is the base now (false when creating it).</param>
    /// <param name="willBeBase">The lugar will be the base after saving.</param>
    /// <param name="otherBase">The name of another lugar that is the base, if any.</param>
    public static string? Conflict(string name, bool wasBase, bool willBeBase, string? otherBase)
    {
        if (wasBase && !willBeBase)
        {
            return $"{name} es la base: de ahí salen y ahí regresan las rutas. Para mover la base, cambia su dirección y coordenadas.";
        }

        if (willBeBase && otherBase is not null)
        {
            return $"Ya hay una base activa: {otherBase}. Las rutas salen de una sola base; para moverla, cambia la dirección y coordenadas de {otherBase}.";
        }

        return null;
    }
}
