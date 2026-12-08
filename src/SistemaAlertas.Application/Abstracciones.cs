using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using SistemaAlertas.Domain.Avisos;
using SistemaAlertas.Domain.Comun;
using SistemaAlertas.Domain.Comunidades;
using SistemaAlertas.Domain.Difusion;
using SistemaAlertas.Domain.Mensajes;
using SistemaAlertas.Domain.Usuarios;
using SistemaAlertas.Domain.Zonas;

namespace SistemaAlertas.Application.Abstracciones;

public interface IAppDbContext
{
    DbSet<Usuario> Usuarios { get; }
    DbSet<Zona> Zonas { get; }
    DbSet<Comunidad> Comunidades { get; }
    DbSet<Contacto> Contactos { get; }
    DbSet<Aviso> Avisos { get; }
    DbSet<RegistroBitacoraUsuario> BitacoraUsuarios { get; }
    DbSet<HistorialContacto> HistorialContactos { get; }
    DbSet<VersionMensaje> VersionesMensaje { get; }
    DbSet<ListaDestinos> ListasDestinos { get; }
    DbSet<ProtocoloOficial> Protocolos { get; }
    DbSet<CapEmitido> CapsEmitidos { get; }
    DbSet<TrabajoDifusion> TrabajosDifusion { get; }
    DbSet<RegistroEventoAviso> EventosAviso { get; }
    DbSet<HistorialZona> HistorialZonas { get; }
    DbSet<CanalComunidad> CanalesComunidad { get; }
    DbSet<EvidenciaTarea> EvidenciasTarea { get; }
    DbSet<PeriodoIndisponibilidad> PeriodosIndisponibilidad { get; }
    DbSet<LatidoServicio> Latidos { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda y, si falla, deja de seguir los cambios pendientes: así un canal de difusión que falla no arrastra
    /// su error a los canales siguientes, que comparten el mismo contexto.
    /// </summary>
    async Task GuardarODescartarAsync(CancellationToken ct = default)
    {
        try { await SaveChangesAsync(ct); }
        catch { DescartarCambios(); throw; }
    }

    void DescartarCambios();
}

/// <summary>
/// Patrón Adapter (objetivo). La API y el mapa Leaflet hablan GeoJSON (RFC 7946); la base de datos guarda
/// geometrías PostGIS que EF Core entrega como objetos de NetTopologySuite. Esta interfaz es lo único que conocen
/// los controladores: no dependen del serializador concreto ni de sus opciones.
/// </summary>
public interface IConversorGeoJson
{
    /// <summary>Acepta una geometría GeoJSON o un Feature (se usa su geometría).</summary>
    Geometry LeerGeometria(JsonElement json);

    /// <summary>Lee una FeatureCollection: cada Feature con su geometría y sus propiedades como texto.</summary>
    IReadOnlyList<FeatureGeo> LeerColeccion(JsonElement json);

    JsonElement AGeoJson(Geometry geometria);

    /// <summary>Las zonas como FeatureCollection, con sus datos en las propiedades de cada Feature, lista para Leaflet.</summary>
    JsonElement ColeccionDeZonas(IEnumerable<Zona> zonas);
}

/// <summary>Un Feature GeoJSON ya traducido: geometría y propiedades (null si la propiedad no viene o es null).</summary>
public sealed record FeatureGeo(Geometry? Geometria, IReadOnlyDictionary<string, string?> Propiedades)
{
    public string? Propiedad(string nombre) => Propiedades.GetValueOrDefault(nombre);
}

public interface IHasherContrasena
{
    string Hashear(Usuario usuario, string contrasena);
    bool Verificar(Usuario usuario, string contrasena);
}

public interface IGeneradorToken
{
    (string Token, DateTimeOffset Expira) Generar(Usuario usuario);
}

/// <summary>Quién hace la petición. Sin sesión (web pública) no está autenticado y no tiene ningún permiso.</summary>
public interface IUsuarioActual
{
    bool Autenticado { get; }
    bool Tiene(Permiso permiso);
}
