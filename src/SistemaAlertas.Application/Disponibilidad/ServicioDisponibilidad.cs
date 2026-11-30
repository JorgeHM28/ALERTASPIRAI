using Microsoft.EntityFrameworkCore;
using SistemaAlertas.Application.Abstracciones;
using SistemaAlertas.Domain.Comun;

namespace SistemaAlertas.Application.Disponibilidad;

public sealed record PeriodoVista(DateTimeOffset Inicio, DateTimeOffset Fin, double Minutos, string Motivo);

/// <param name="Porcentaje">Tiempo disponible sobre el tiempo medido, de 0 a 100.</param>
public sealed record InformeDisponibilidad(DateTimeOffset Desde, DateTimeOffset Hasta, double HorasMedidas, double MinutosSinServicio,
    double Porcentaje, IReadOnlyList<PeriodoVista> Periodos);

/// <summary>
/// RNF-01: mide la disponibilidad. Un monitor "late" cada minuto (guarda la hora en la base). Si al arrancar el último
/// latido es viejo, el hueco se registra como periodo sin servicio (la API estaba detenida); si la base no responde
/// mientras la API corre, el periodo se registra cuando vuelve.
/// </summary>
public sealed class ServicioDisponibilidad(IAppDbContext db, TimeProvider reloj)
{
    /// <summary>Un hueco mayor que esto entre dos latidos cuenta como periodo sin servicio.</summary>
    public static readonly TimeSpan Tolerancia = TimeSpan.FromMinutes(3);

    /// <summary>Registra un latido. Si el anterior es de hace más de la tolerancia, guarda el hueco como periodo sin servicio.</summary>
    public async Task LatirAsync(string motivoSiHayHueco, CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        var latido = await db.Latidos.FirstOrDefaultAsync(l => l.Id == LatidoServicio.IdUnico, ct);
        if (latido is null)
        {
            db.Latidos.Add(new LatidoServicio(ahora));
        }
        else
        {
            if (ahora - latido.UltimoLatido > Tolerancia)
                db.PeriodosIndisponibilidad.Add(new PeriodoIndisponibilidad(latido.UltimoLatido, ahora, motivoSiHayHueco));
            latido.Latir(ahora);
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<InformeDisponibilidad> InformeAsync(int dias, CancellationToken ct = default)
    {
        var hasta = reloj.GetUtcNow();
        var latido = await db.Latidos.AsNoTracking().FirstOrDefaultAsync(l => l.Id == LatidoServicio.IdUnico, ct);
        var desde = hasta.AddDays(-Math.Clamp(dias, 1, 365));
        if (latido is not null && latido.MedidoDesde > desde) desde = latido.MedidoDesde;
        var periodos = await db.PeriodosIndisponibilidad.AsNoTracking().Where(p => p.Fin > desde).OrderByDescending(p => p.Inicio).ToListAsync(ct);
        var medido = hasta - desde;
        var caido = TimeSpan.FromTicks(periodos.Sum(p => ((p.Fin > hasta ? hasta : p.Fin) - (p.Inicio < desde ? desde : p.Inicio)).Ticks));
        var porcentaje = medido <= TimeSpan.Zero ? 100 : Math.Round(100 * (1 - caido / medido), 3);
        return new InformeDisponibilidad(desde, hasta, Math.Round(medido.TotalHours, 2), Math.Round(caido.TotalMinutes, 1),
            Math.Clamp(porcentaje, 0, 100),
            periodos.Select(p => new PeriodoVista(p.Inicio, p.Fin, Math.Round(p.Duracion.TotalMinutes, 1), p.Motivo)).ToList());
    }
}
