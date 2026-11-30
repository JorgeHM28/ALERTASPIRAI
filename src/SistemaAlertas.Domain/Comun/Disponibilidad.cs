namespace SistemaAlertas.Domain.Comun;

/// <summary>
/// RNF-01: un periodo en que el sistema no estuvo disponible (la API estaba detenida o no llegaba a la base de datos).
/// Lo registra el monitor de disponibilidad a partir de su latido.
/// </summary>
public class PeriodoIndisponibilidad : Entidad
{
    public DateTimeOffset Inicio { get; private set; }
    public DateTimeOffset Fin { get; private set; }
    public string Motivo { get; private set; } = null!;

    public TimeSpan Duracion => Fin - Inicio;

    private PeriodoIndisponibilidad() { }

    public PeriodoIndisponibilidad(DateTimeOffset inicio, DateTimeOffset fin, string motivo)
    {
        if (fin <= inicio) throw new ExcepcionDominio("Un periodo sin servicio termina después de empezar.");
        Inicio = inicio;
        Fin = fin;
        Motivo = motivo.Length > 300 ? motivo[..300] : motivo;
        CreadoEn = fin;
    }
}

/// <summary>Último momento en que el monitor confirmó que el sistema funcionaba (una sola fila).</summary>
public class LatidoServicio
{
    public const int IdUnico = 1;
    public int Id { get; private set; } = IdUnico;
    public DateTimeOffset UltimoLatido { get; private set; }
    /// <summary>Desde cuándo se mide la disponibilidad (primer latido).</summary>
    public DateTimeOffset MedidoDesde { get; private set; }

    private LatidoServicio() { }

    public LatidoServicio(DateTimeOffset ahora)
    {
        UltimoLatido = ahora;
        MedidoDesde = ahora;
    }

    public void Latir(DateTimeOffset ahora) => UltimoLatido = ahora;
}
