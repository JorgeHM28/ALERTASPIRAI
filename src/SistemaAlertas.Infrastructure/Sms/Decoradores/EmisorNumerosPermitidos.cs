using SistemaAlertas.Application.Difusion.Sms;

namespace SistemaAlertas.Infrastructure.Sms.Decoradores;

/// <summary>
/// Decorator: mientras se prueba con una SIM real, solo deja salir SMS a los números del equipo (Sms:NumerosPermitidos).
/// Un envío a otro número queda Bloqueado, igual que un simulacro, y no se reintenta. Con la lista vacía no restringe.
/// Solo actúa con un proveedor real: el simulador no envía nada, así que no hace falta.
/// </summary>
public sealed class EmisorNumerosPermitidos(IEmisorSms interno, IEnumerable<string> permitidos) : EmisorSmsDecorador(interno)
{
    private readonly HashSet<string> _permitidos = permitidos.Select(Normalizar).Where(n => n.Length > 0).ToHashSet(StringComparer.Ordinal);

    public override Task<ResultadoEnvioSms> EnviarAsync(MensajeSms mensaje, CancellationToken ct = default)
    {
        if (_permitidos.Count == 0 || !Interno.EnviaReal || _permitidos.Contains(Normalizar(mensaje.Destino)))
            return Interno.EnviarAsync(mensaje, ct);
        return Task.FromResult(new ResultadoEnvioSms(false, null,
            "Número fuera de la lista de prueba (Sms:NumerosPermitidos): no se envía.", false, Bloqueado: true));
    }

    private static string Normalizar(string numero) =>
        new(numero.Where(c => char.IsDigit(c) || c == '+').ToArray());
}
