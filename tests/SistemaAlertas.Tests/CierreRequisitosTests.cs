using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using SistemaAlertas.Application.Abstracciones;
using SistemaAlertas.Application.Difusion;
using SistemaAlertas.Application.Disponibilidad;
using SistemaAlertas.Domain.Comun;
using SistemaAlertas.Domain.Comunidades;
using SistemaAlertas.Domain.Difusion;
using SistemaAlertas.Domain.Usuarios;
using SistemaAlertas.Domain.Zonas;
using SistemaAlertas.Infrastructure.Persistence;

namespace SistemaAlertas.Tests;

/// <summary>Cierre de requisitos: historial de zonas (RF-09), canales de la comunidad (RF-12), evidencias (RF-08) y disponibilidad (RNF-01).</summary>
public class CierreRequisitosTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly GeometryFactory Geo = new(new PrecisionModel(), 4326);

    private sealed class Reloj(DateTimeOffset ahora) : TimeProvider
    {
        public DateTimeOffset Ahora { get; set; } = ahora;
        public override DateTimeOffset GetUtcNow() => Ahora;
    }

    private static AlertasDbContext Contexto() =>
        new(new DbContextOptionsBuilder<AlertasDbContext>().UseInMemoryDatabase($"cierre-{Guid.NewGuid()}").Options);

    // ---------- RF-09 ----------

    [Fact]
    public void El_historial_guarda_la_forma_anterior_de_la_zona_aunque_despues_cambie()
    {
        var area = Geo.CreatePolygon([new(-63.3, -17.9), new(-63.2, -17.9), new(-63.2, -17.8), new(-63.3, -17.9)]);
        var zona = new Zona("El Torno", "Original", NivelRiesgo.Alto, area, new OrigenInstitucional("GeoBolivia", "ADM3", new DateOnly(2015, 1, 1)));

        var antes = new HistorialZona(zona, 1, T0.AddDays(-10), T0, "Edición", Guid.NewGuid());
        var nueva = Geo.CreatePolygon([new(-63.5, -18.0), new(-63.1, -18.0), new(-63.1, -17.7), new(-63.5, -18.0)]);
        zona.Actualizar("El Torno", "Corregida", NivelRiesgo.MuyAlto, nueva, null);

        Assert.Equal(1, antes.Version);
        Assert.Equal(NivelRiesgo.Alto, antes.NivelRiesgo);
        Assert.Equal("Original", antes.Descripcion);
        Assert.True(antes.Area.EqualsExact(area));
        Assert.False(antes.Area.EqualsExact(zona.Area));
        Assert.Equal("GeoBolivia", antes.FuenteInstitucional);
        Assert.Equal(T0.AddDays(-10), antes.VigenteDesde);
        Assert.Equal(T0, antes.VigenteHasta);
    }

    // ---------- RF-12 ----------

    [Fact]
    public void Un_canal_de_la_comunidad_necesita_responsable()
    {
        var c = new CanalComunidad(Guid.NewGuid(), TipoCanalComunidad.Altavoz, " Altavoz de la plaza ", " Juana Pérez ", " 71234567 ", true);
        Assert.Equal("Juana Pérez", c.Responsable);
        Assert.Equal("Altavoz de la plaza", c.Descripcion);
        Assert.True(c.Acordado);
        Assert.Throws<ExcepcionDominio>(() => new CanalComunidad(Guid.NewGuid(), TipoCanalComunidad.Radio, null, " ", null, false));
    }

    // ---------- RF-08 ----------

    [Fact]
    public void Una_evidencia_acepta_imagenes_pdf_y_audio_hasta_5_mb()
    {
        var e = new EvidenciaTarea(Guid.NewGuid(), "C:\\\\fotos\\\\altavoz.jpg", "image/jpeg", [1, 2, 3], Guid.NewGuid(), T0);
        Assert.Equal("altavoz.jpg", e.NombreArchivo);
        Assert.Equal(3, e.Tamano);
        Assert.Throws<ExcepcionDominio>(() => new EvidenciaTarea(Guid.NewGuid(), "a.exe", "application/x-msdownload", [1], Guid.NewGuid(), T0));
        Assert.Throws<ExcepcionDominio>(() => new EvidenciaTarea(Guid.NewGuid(), "a.jpg", "image/jpeg", [], Guid.NewGuid(), T0));
        Assert.Throws<ExcepcionDominio>(() => new EvidenciaTarea(Guid.NewGuid(), "a.pdf", "application/pdf",
            new byte[EvidenciaTarea.TamanoMaximo + 1], Guid.NewGuid(), T0));
    }

    private sealed class UsuarioFalso : IUsuarioActual
    {
        public bool Autenticado => true;
        public bool Tiene(Permiso permiso) => true;
    }

    [Fact]
    public async Task Se_sube_evidencia_a_una_tarea_y_no_a_una_cancelada()
    {
        await using var db = Contexto();
        var tarea = new TareaManual(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), CanalDifusion.Altavoz, "Anunciar", false, T0);
        var cancelada = new TareaManual(Guid.NewGuid(), Guid.NewGuid(), null, CanalDifusion.Radio, "Leer", false, T0);
        cancelada.Cancelar("Reemplazada", T0);
        db.TrabajosDifusion.AddRange(tarea, cancelada);
        await db.SaveChangesAsync();
        var servicio = new ServicioSeguimiento(db, new UsuarioFalso(), new Reloj(T0));

        var vista = await servicio.AgregarEvidenciaAsync(tarea.Id, "foto.png", "image/png", [9, 9], Guid.NewGuid(), default);

        Assert.Equal("foto.png", vista.NombreArchivo);
        Assert.Equal([9, 9], (await servicio.ObtenerEvidenciaAsync(vista.Id, default))!.Datos);
        await Assert.ThrowsAsync<ExcepcionDominio>(() =>
            servicio.AgregarEvidenciaAsync(cancelada.Id, "foto.png", "image/png", [9], Guid.NewGuid(), default));
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            servicio.AgregarEvidenciaAsync(Guid.NewGuid(), "foto.png", "image/png", [9], Guid.NewGuid(), default));
    }

    // ---------- RNF-01 ----------

    [Fact]
    public async Task Un_hueco_entre_latidos_queda_como_periodo_sin_servicio_y_baja_la_disponibilidad()
    {
        await using var db = Contexto();
        var reloj = new Reloj(T0);
        var servicio = new ServicioDisponibilidad(db, reloj);

        await servicio.LatirAsync("API detenida");              // primer latido: empieza la medición
        reloj.Ahora = T0.AddMinutes(1); await servicio.LatirAsync("API detenida");
        reloj.Ahora = T0.AddMinutes(2); await servicio.LatirAsync("API detenida");
        reloj.Ahora = T0.AddMinutes(62); await servicio.LatirAsync("API detenida"); // 60 min sin latido
        reloj.Ahora = T0.AddHours(10);
        // Mientras corre, los latidos son seguidos: sin hueco nuevo.
        for (var m = 63; m <= 600; m++) { reloj.Ahora = T0.AddMinutes(m); await servicio.LatirAsync("x"); }

        var informe = await servicio.InformeAsync(30);

        var periodo = Assert.Single(informe.Periodos);
        Assert.Equal(60, periodo.Minutos);
        Assert.Equal("API detenida", periodo.Motivo);
        Assert.Equal(10, informe.HorasMedidas);
        Assert.Equal(90, informe.Porcentaje); // 1 hora sin servicio de 10 medidas
    }

    [Fact]
    public async Task Sin_cortes_la_disponibilidad_es_100()
    {
        await using var db = Contexto();
        var reloj = new Reloj(T0);
        var servicio = new ServicioDisponibilidad(db, reloj);
        await servicio.LatirAsync("x");
        reloj.Ahora = T0.AddMinutes(1); await servicio.LatirAsync("x");
        var informe = await servicio.InformeAsync(30);
        Assert.Empty(informe.Periodos);
        Assert.Equal(100, informe.Porcentaje);
    }

    [Fact]
    public void Un_periodo_sin_servicio_termina_despues_de_empezar() =>
        Assert.Throws<ExcepcionDominio>(() => new PeriodoIndisponibilidad(T0, T0, "x"));
}
