using NetTopologySuite.Geometries;
using SistemaAlertas.Domain.Comun;

namespace SistemaAlertas.Domain.Zonas;

/// <summary>
/// RF-09: cómo era una zona antes de un cambio. Cada vez que se edita, se reimporta o se borra una zona, su estado
/// anterior (polígono, nivel y documento de origen) queda aquí, con quién y cuándo lo cambió. No tiene clave foránea:
/// la historia se conserva aunque la zona se borre.
/// </summary>
public class HistorialZona : Entidad
{
    public Guid ZonaId { get; private set; }
    public int Version { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string? Descripcion { get; private set; }
    public NivelRiesgo NivelRiesgo { get; private set; }
    public Geometry Area { get; private set; } = null!;
    public string? FuenteInstitucional { get; private set; }
    public string? ReferenciaDocumento { get; private set; }
    public DateOnly? FechaDocumento { get; private set; }
    /// <summary>Desde cuándo valía esta forma de la zona (cuando se creó o se cambió por última vez).</summary>
    public DateTimeOffset VigenteDesde { get; private set; }
    /// <summary>Cuándo dejó de valer.</summary>
    public DateTimeOffset VigenteHasta { get; private set; }
    public string Motivo { get; private set; } = null!;
    public Guid? CambiadoPorId { get; private set; }

    private HistorialZona() { }

    public HistorialZona(Zona zona, int version, DateTimeOffset vigenteDesde, DateTimeOffset ahora, string motivo, Guid? usuarioId)
    {
        ZonaId = zona.Id;
        Version = version;
        Nombre = zona.Nombre;
        Descripcion = zona.Descripcion;
        NivelRiesgo = zona.NivelRiesgo;
        Area = zona.Area.Copy();
        Area.SRID = Zona.Srid;
        FuenteInstitucional = zona.FuenteInstitucional;
        ReferenciaDocumento = zona.ReferenciaDocumento;
        FechaDocumento = zona.FechaDocumento;
        VigenteDesde = vigenteDesde;
        VigenteHasta = ahora;
        Motivo = motivo;
        CambiadoPorId = usuarioId;
        CreadoEn = ahora;
    }
}
