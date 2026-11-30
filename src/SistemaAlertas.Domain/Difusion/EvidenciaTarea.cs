using SistemaAlertas.Domain.Comun;

namespace SistemaAlertas.Domain.Difusion;

/// <summary>
/// RF-08: evidencia de que se hizo una tarea manual (foto del altavoz, captura de la publicación en redes, audio de la
/// radio, acta en PDF). Se guarda en la base junto a la tarea.
/// </summary>
public class EvidenciaTarea : Entidad
{
    public const int TamanoMaximo = 5 * 1024 * 1024;
    public static readonly IReadOnlySet<string> TiposPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "application/pdf", "audio/mpeg", "audio/mp4", "audio/ogg"
    };

    public Guid TareaId { get; private set; }
    public string NombreArchivo { get; private set; } = null!;
    public string TipoContenido { get; private set; } = null!;
    public byte[] Datos { get; private set; } = null!;
    public int Tamano { get; private set; }
    public Guid SubidoPorId { get; private set; }

    private EvidenciaTarea() { }

    public EvidenciaTarea(Guid tareaId, string nombreArchivo, string tipoContenido, byte[] datos, Guid subidoPorId, DateTimeOffset ahora)
    {
        if (datos is null || datos.Length == 0) throw new ExcepcionDominio("El archivo de evidencia está vacío.");
        if (datos.Length > TamanoMaximo) throw new ExcepcionDominio("La evidencia admite hasta 5 MB.");
        if (!TiposPermitidos.Contains(tipoContenido))
            throw new ExcepcionDominio("La evidencia debe ser una imagen (JPG, PNG, WEBP), un PDF o un audio (MP3, M4A, OGG).");
        // Solo el nombre, sin carpetas (algunos navegadores mandan la ruta completa, con / o \).
        var nombre = (nombreArchivo ?? string.Empty).Split('/', '\\')[^1].Trim();
        TareaId = tareaId;
        NombreArchivo = nombre.Length == 0 ? "evidencia" : nombre.Length > 200 ? nombre[..200] : nombre;
        TipoContenido = tipoContenido.ToLowerInvariant();
        Datos = datos;
        Tamano = datos.Length;
        SubidoPorId = subidoPorId;
        CreadoEn = ahora;
    }
}
