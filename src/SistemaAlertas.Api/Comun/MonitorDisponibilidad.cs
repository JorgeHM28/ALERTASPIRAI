using SistemaAlertas.Application.Disponibilidad;

namespace SistemaAlertas.Api.Comun;

/// <summary>
/// RNF-01: late cada minuto. Si la base no responde, el siguiente latido que funcione registra el hueco como periodo
/// sin servicio; al arrancar, el hueco desde el último latido (API detenida) también queda registrado.
/// </summary>
public sealed class MonitorDisponibilidad(IServiceScopeFactory scopes, ILogger<MonitorDisponibilidad> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var motivo = "La API estuvo detenida.";
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ServicioDisponibilidad>().LatirAsync(motivo, stoppingToken);
                motivo = "La API no pudo llegar a la base de datos.";
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Monitor de disponibilidad: no se pudo registrar el latido.");
            }
            try { await Task.Delay(Intervalo, stoppingToken); } catch (OperationCanceledException) { break; }
        }
    }
}
