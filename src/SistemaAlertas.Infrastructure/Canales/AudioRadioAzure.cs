using System.Collections.Concurrent;
using System.Text;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using SistemaAlertas.Application.Abstracciones;
using SistemaAlertas.Application.Difusion.Canales;
using SistemaAlertas.Application.Mensajes;
using SistemaAlertas.Domain.Difusion;

namespace SistemaAlertas.Infrastructure.Canales;

/// <summary>
/// Patrón Adapter. Adapta la API REST de texto a voz de Azure Speech a <see cref="IAudioRadio"/>: arma el SSML con la voz
/// configurada y devuelve el MP3. Lee solo el mensaje a la población (el texto completo de la versión), no la indicación
/// para el operador que lleva la tarea ("Leer al aire… dos veces"). El MP3 de cada tarea se guarda en memoria: volver a
/// pedirlo no consume otra vez la cuota de Azure.
/// </summary>
public sealed class AudioRadioAzure(HttpClient http, OpcionesRadio opciones, IAppDbContext db, ITextoVersiones textos) : IAudioRadio
{
    private const int MaximoEnMemoria = 100;
    private static readonly ConcurrentDictionary<Guid, byte[]> Generados = new();
    private static readonly XNamespace Ssml = "http://www.w3.org/2001/10/synthesis";

    public async Task<AudioGenerado> GenerarAsync(Guid tareaId, CancellationToken ct = default)
    {
        var tarea = await db.TrabajosDifusion.AsNoTracking().OfType<TareaManual>()
            .FirstOrDefaultAsync(t => t.Id == tareaId && t.Canal == CanalDifusion.Radio, ct);
        if (tarea is null) return AudioGenerado.Falla(404, "No existe esa tarea de radio.");
        if (tarea.Estado != EstadoTrabajo.Pendiente) return AudioGenerado.Falla(409, "La tarea de radio ya está cerrada.");
        if (Generados.TryGetValue(tareaId, out var guardado)) return AudioGenerado.Ok(guardado);
        if (!opciones.Habilitado) return AudioGenerado.Falla(503, "Configura la región y la clave de Azure Speech para generar audio.");

        var completo = await textos.TextoCompletoAsync(tarea.VersionId, ct);
        if (completo is null) return AudioGenerado.Falla(404, "No existe la versión del mensaje de esta tarea.");
        var texto = TextoLocucion.De(completo, tarea.EsPrueba);

        using var solicitud = new HttpRequestMessage(HttpMethod.Post, $"https://{opciones.Region}.tts.speech.microsoft.com/cognitiveservices/v1")
        {
            Content = new StringContent(ArmarSsml(texto), Encoding.UTF8, "application/ssml+xml")
        };
        solicitud.Headers.Add("Ocp-Apim-Subscription-Key", opciones.Clave);
        solicitud.Headers.Add("X-Microsoft-OutputFormat", "audio-24khz-48kbitrate-mono-mp3");
        solicitud.Headers.UserAgent.ParseAdd("SistemaAlertas/1.0");
        try
        {
            using var respuesta = await http.SendAsync(solicitud, ct);
            if (!respuesta.IsSuccessStatusCode)
                return AudioGenerado.Falla(502, $"Azure Speech rechazó la solicitud (HTTP {(int)respuesta.StatusCode}).");
            var mp3 = await respuesta.Content.ReadAsByteArrayAsync(ct);
            if (mp3.Length == 0) return AudioGenerado.Falla(502, "Azure Speech devolvió un audio vacío.");
            if (Generados.Count >= MaximoEnMemoria) Generados.Clear();
            Generados[tareaId] = mp3;
            return AudioGenerado.Ok(mp3);
        }
        catch (HttpRequestException)
        {
            return AudioGenerado.Falla(502, "No se pudo conectar con Azure Speech.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return AudioGenerado.Falla(504, "Azure Speech tardó demasiado en responder.");
        }
    }

    /// <summary>SSML en español de Bolivia. XElement escapa el texto, así que un "&lt;" del mensaje no rompe el XML.</summary>
    private string ArmarSsml(string texto) =>
        new XElement(Ssml + "speak", new XAttribute("version", "1.0"), new XAttribute(XNamespace.Xml + "lang", "es-BO"),
            new XElement(Ssml + "voice", new XAttribute("name", opciones.Voz), texto)).ToString(SaveOptions.DisableFormatting);
}

/// <summary>El texto completo sale de la versión, igual que el que se difunde por WhatsApp y Email.</summary>
public sealed class TextoVersionesEf(IAppDbContext db) : ITextoVersiones
{
    public async Task<string?> TextoCompletoAsync(Guid versionId, CancellationToken ct = default) =>
        await db.VersionesMensaje.AsNoTracking().FirstOrDefaultAsync(v => v.Id == versionId, ct) is { } v
            ? TextosMensaje.De(v).Completo : null;
}
