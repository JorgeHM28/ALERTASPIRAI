using SistemaAlertas.Domain.Comun;

namespace SistemaAlertas.Domain.Comunidades;

/// <summary>Canales que una comunidad tiene para recibir avisos sin teléfono: los ejecuta una persona.</summary>
public enum TipoCanalComunidad { Altavoz, Radio, RedesSociales }

/// <summary>
/// RF-12: un canal con el que cuenta la comunidad (relación "Dispone" del diagrama ER), con su responsable, cómo
/// ubicarlo y si el uso está acordado. Sirve para saber a quién llamar cuando hay una tarea de altavoz o radio.
/// </summary>
public class CanalComunidad : Entidad
{
    public Guid ComunidadId { get; private set; }
    public TipoCanalComunidad Tipo { get; private set; }
    public string? Descripcion { get; private set; }
    public string Responsable { get; private set; } = null!;
    public string? ContactoResponsable { get; private set; }
    /// <summary>El uso del canal está acordado con la comunidad (por ejemplo, en un acta).</summary>
    public bool Acordado { get; private set; }

    private CanalComunidad() { }

    public CanalComunidad(Guid comunidadId, TipoCanalComunidad tipo, string? descripcion, string responsable, string? contactoResponsable,
        bool acordado)
    {
        if (string.IsNullOrWhiteSpace(responsable)) throw new ExcepcionDominio("Indica quién es el responsable del canal.");
        if (responsable.Trim().Length > 150) throw new ExcepcionDominio("El nombre del responsable admite hasta 150 caracteres.");
        if (descripcion?.Trim().Length > 300) throw new ExcepcionDominio("La descripción del canal admite hasta 300 caracteres.");
        if (contactoResponsable?.Trim().Length > 100) throw new ExcepcionDominio("El contacto del responsable admite hasta 100 caracteres.");
        ComunidadId = comunidadId;
        Tipo = tipo;
        Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
        Responsable = responsable.Trim();
        ContactoResponsable = string.IsNullOrWhiteSpace(contactoResponsable) ? null : contactoResponsable.Trim();
        Acordado = acordado;
    }
}
