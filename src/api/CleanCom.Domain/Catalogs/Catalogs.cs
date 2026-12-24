using CleanCom.Domain.Common;
using NetTopologySuite.Geometries;

namespace CleanCom.Domain.Catalogs;

/// <summary>
/// Postal code and neighborhood served by a zona. Starting point to draw the zona polygons.
/// </summary>
public class PostalCodeCoverage : Entity, IActivatable
{
    public string PostalCode { get; set; } = "";
    /// <summary>Colonia.</summary>
    public string Neighborhood { get; set; } = "";
    /// <summary>Alcaldía.</summary>
    public string Borough { get; set; } = "";
    public int ZonaId { get; set; }
    public Zona? Zona { get; set; }
    public bool Active { get; set; } = true;
}

public enum LugarType
{
    Base,
    Bodega,
    Tienda,
}

/// <summary>
/// CleanCom's own place: the base (Leones), bodegas and 7clean tiendas.
/// </summary>
public class Lugar : Entity, IActivatable
{
    public string Name { get; set; } = "";
    public LugarType Type { get; set; }
    public string Address { get; set; } = "";
    /// <summary>Point in SRID 4326 (<c>geography</c> in SQL Server).</summary>
    public Point? Location { get; set; }
    public string? OpeningHours { get; set; }
    public bool Active { get; set; } = true;
}

/// <summary>
/// Editable parada type (Convenio, Insumos, Traspaso).
/// </summary>
public class ParadaType : Entity, IActivatable
{
    public string Name { get; set; } = "";
    /// <summary>Fields the parada must capture, comma separated.</summary>
    public string? RequiredFields { get; set; }
    public bool Active { get; set; } = true;
}

/// <summary>
/// Tintorería, Planchado, Lavandería, Blancos y hogar, Calzado, Sastrería, Piel y especiales. Each one is also a group
/// of the price list (Precios), with its icon and its place.
/// </summary>
public class LineaServicio : Entity, IActivatable
{
    public string Name { get; set; } = "";
    /// <summary>An emoji shown next to the name in Precios, Responder rápido and the invitado app.</summary>
    public string? Icon { get; set; }
    /// <summary>Place in the price list and in the lists of líneas (lower first).</summary>
    public int SortOrder { get; set; }
    /// <summary>Promised processing days; when null, Planta.DiasProceso applies.</summary>
    public int? ProcessingDays { get; set; }
    public bool Active { get; set; } = true;
}

/// <summary>
/// Day off; scheduling skips it. Removing one is a baja lógica.
/// </summary>
public class NonWorkingDay : Entity, IActivatable
{
    public DateOnly Date { get; set; }
    public string Reason { get; set; } = "";
    public bool Active { get; set; } = true;
}

public enum ReasonType
{
    /// <summary>Entrega not done; also traslados, convenios and insumos (VisitClosing.NotDoneReasonType).</summary>
    FailedEntrega,
    PlantaDelay,
    ContactResult,
    /// <summary>"Cómo nos conoció" options for the invitado form.</summary>
    HowFoundUs,
    /// <summary>Recolección not done, a list apart from the entregas one (VisitClosing.NotDoneReasonType).</summary>
    FailedRecoleccion,
}

/// <summary>
/// Catalog of reasons: failed entregas, planta delays and CRM contact results.
/// </summary>
public class Reason : Entity, IActivatable
{
    public ReasonType Type { get; set; }
    public string Text { get; set; } = "";
    public bool Active { get; set; } = true;
    /// <summary>Only for "Cómo nos conoció": the source counts as marketing digital (Clientes y fuentes).</summary>
    public bool IsDigital { get; set; }

    /// <summary>The option of <see cref="HowFoundUsDefaults"/> that starts marked as marketing digital.</summary>
    public const string DigitalDefault = "Marketing digital (Meta / Instagram / Facebook)";

    /// <summary>
    /// Initial "Cómo nos conoció" options, from the client capture of the current system. Inserted once when the
    /// catalog has none of this type; after that they are edited in Operación › Catálogos.
    /// </summary>
    public static readonly string[] HowFoundUsDefaults =
    [
        "Marketing digital (Meta / Instagram / Facebook)",
        "Google (búsqueda o Maps)",
        "Recomendación de otro invitado",
        "Tienda 7clean",
        "Convenio o empresa",
        "Prospección de Logística",
        "WhatsApp directo",
        "Volanteo o evento",
        "Otro",
    ];
}
