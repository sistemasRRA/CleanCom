namespace CleanCom.Domain.Routing;

/// <summary>
/// What the invitado app shows of the chofer coming to their address (docs/pantallas/apps/invitado.md, Seguimiento).
/// </summary>
public static class InvitadoTracking
{
    /// <summary>The chofer's position is only shown while the invitado's parada is "en camino".</summary>
    public static bool ShowsChofer(ParadaState? visitState) => visitState == ParadaState.EnCamino;

    /// <summary>When the chofer should arrive: the travel minutes from the time of their last position.</summary>
    public static DateTimeOffset EstimatedArrival(DateTimeOffset readingAt, int travelMinutes) => readingAt.AddMinutes(travelMinutes);

    /// <summary>
    /// The same in a straight line, when the routing provider does not answer: the straight line to the address times
    /// Ruta.FactorDistancia at Ruta.VelocidadPromedio, as the ruta plan estimates it.
    /// </summary>
    public static DateTimeOffset EstimatedArrival(GeoPoint chofer, DateTimeOffset readingAt, GeoPoint destination, double speedKmh, double distanceFactor) =>
        EstimatedArrival(readingAt, RoutePlanner.StraightLine(chofer, destination, speedKmh, distanceFactor).Minutes);

    /// <summary>Minutes since midnight in Mexico City, the departure the routing provider takes.</summary>
    public static int MinuteOfDay(DateTimeOffset at)
    {
        var time = Time.BusinessTime.TimeOfDay(at);
        return time.Hour * 60 + time.Minute;
    }

    /// <summary>Only the first name of the chofer goes to the invitado.</summary>
    public static string? FirstName(string? name) =>
        string.IsNullOrWhiteSpace(name) ? null : name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
}
