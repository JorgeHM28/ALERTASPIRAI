namespace SistemaAlertas.Application.Difusion.Canales;

/// <summary>Sección "Radio" de la configuración: recurso de Azure Speech para generar el audio de las tareas de radio.</summary>
public sealed class OpcionesRadio
{
    public const string Seccion = "Radio";
    /// <summary>Región del recurso de Azure Speech, por ejemplo "eastus" (solo letras y números).</summary>
    public string Region { get; set; } = string.Empty;
    public string Clave { get; set; } = string.Empty;
    /// <summary>Voz neural de Azure. es-BO-SofiaNeural es una voz femenina de Bolivia.</summary>
    public string Voz { get; set; } = "es-BO-SofiaNeural";
    public int TiempoEsperaSegundos { get; set; } = 30;

    public bool Habilitado => !string.IsNullOrWhiteSpace(Region) && Region.All(char.IsAsciiLetterOrDigit)
        && !string.IsNullOrWhiteSpace(Clave);
}

/// <summary>Resultado de pedir el audio: el MP3, o el código HTTP y el motivo del error.</summary>
public sealed record AudioGenerado(byte[]? Mp3, int Estado, string? Error)
{
    public static AudioGenerado Ok(byte[] mp3) => new(mp3, 200, null);
    public static AudioGenerado Falla(int estado, string error) => new(null, estado, error);
}

/// <summary>Genera el MP3 que se emite por radio para una tarea de radio pendiente.</summary>
public interface IAudioRadio
{
    Task<AudioGenerado> GenerarAsync(Guid tareaId, CancellationToken ct = default);
}

/// <summary>Texto completo de una versión del mensaje (nivel en palabras, descripción, instrucciones y zona).</summary>
public interface ITextoVersiones
{
    Task<string?> TextoCompletoAsync(Guid versionId, CancellationToken ct = default);
}

/// <summary>Qué se lee en el audio: el mensaje a la población, sin la indicación para el operador.</summary>
public static class TextoLocucion
{
    /// <param name="textoCompleto">Texto completo de la versión (nivel en palabras, descripción, instrucciones, zona).</param>
    public static string De(string textoCompleto, bool esPrueba) =>
        (esPrueba ? "Simulacro. Esto es un ejercicio, no una alerta real. " : string.Empty) + textoCompleto.Trim();
}
