using System.Text;
using System.Xml.Linq;
using SistemaAlertas.Domain.Difusion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaAlertas.Api.Comun;
using SistemaAlertas.Application.Abstracciones;
using SistemaAlertas.Application.Difusion;
using SistemaAlertas.Application.Difusion.Sms;

namespace SistemaAlertas.Api.Controllers;

public sealed record SolicitudCierreTarea(string? Observacion);

/// <summary>RF-04: difusión multicanal de una versión aprobada. RF-08: seguimiento de lo enviado.</summary>
[ApiController]
[Route("api/difusion")]
[Authorize(Politicas.Lectura)]
public sealed class DifusionController(IServicioDifusion difusion, ServicioSeguimiento seguimiento, IAppDbContext db,
    IBitacoraEnvios bitacora) : ControllerBase
{
    /// <summary>
    /// Facade: emite el CAP final (validado contra el XSD y archivado), publica en la web, encola los SMS y crea las tareas
    /// manuales, en una sola llamada. Una versión se difunde una sola vez.
    /// </summary>
    [HttpPost("{versionAprobadaId:guid}")]
    [Authorize(Politicas.Aprobacion)]
    public Task<ResultadoDifusion> Difundir(Guid versionAprobadaId, CancellationToken ct) =>
        difusion.DifundirAsync(versionAprobadaId, ct);

    /// <summary>RF-08: versiones difundidas con su avance (SMS y tareas).</summary>
    [HttpGet("seguimiento")]
    public Task<IReadOnlyList<SeguimientoResumen>> Seguimiento(CancellationToken ct) => seguimiento.ListarAsync(ct);

    /// <summary>RF-08: detalle por comunidad y canal. Los teléfonos se ven enmascarados sin permiso de edición.</summary>
    [HttpGet("seguimiento/{versionId:guid}")]
    public async Task<ActionResult<SeguimientoDetalle>> DetalleSeguimiento(Guid versionId, CancellationToken ct) =>
        await seguimiento.DetalleAsync(versionId, ct) is { } d ? d : NotFound();

    /// <summary>XML CAP 1.2 exacto que se emitió para la versión (RF-04).</summary>
    [HttpGet("{versionId:guid}/cap")]
    public async Task<IActionResult> Cap(Guid versionId, CancellationToken ct)
    {
        var cap = await db.CapsEmitidos.AsNoTracking().FirstOrDefaultAsync(c => c.VersionId == versionId, ct);
        return cap is null ? NotFound() : File(Encoding.UTF8.GetBytes(cap.Xml), "application/xml", $"{cap.Identificador}.xml");
    }

    [HttpPost("tareas/{tareaId:guid}/audio")]
    [Authorize(Politicas.Edicion)]
    public async Task<IActionResult> AudioRadio(Guid tareaId, [FromServices] IConfiguration config,
        [FromServices] IHttpClientFactory clientes, CancellationToken ct)
    {
        var tarea = await db.TrabajosDifusion.AsNoTracking().OfType<TareaManual>()
            .FirstOrDefaultAsync(t => t.Id == tareaId && t.Canal == CanalDifusion.Radio, ct);
        if (tarea is null) return NotFound();
        if (tarea.Estado != EstadoTrabajo.Pendiente)
            return Problem(statusCode: 409, detail: "La tarea de radio ya está cerrada.");

        var region = config["Radio:Region"];
        var clave = config["Radio:Clave"];
        if (string.IsNullOrWhiteSpace(region) || !region.All(char.IsAsciiLetterOrDigit) || string.IsNullOrWhiteSpace(clave))
            return Problem(statusCode: 503, detail: "Configura la región y la clave de Azure Speech para generar audio.");

        XNamespace ssml = "http://www.w3.org/2001/10/synthesis";
        var texto = tarea.EsPrueba ? $"Simulacro. {tarea.TextoLegible}" : tarea.TextoLegible;
        var voz = new XElement(ssml + "speak", new XAttribute("version", "1.0"), new XAttribute(XNamespace.Xml + "lang", "es-BO"),
            new XElement(ssml + "voice", new XAttribute("name", "es-BO-SofiaNeural"), texto));
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, $"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1");
        solicitud.Headers.Add("Ocp-Apim-Subscription-Key", clave);
        solicitud.Headers.Add("X-Microsoft-OutputFormat", "audio-24khz-48kbitrate-mono-mp3");
        solicitud.Headers.UserAgent.ParseAdd("SistemaAlertas/1.0");
        solicitud.Content = new StringContent(voz.ToString(), Encoding.UTF8, "application/ssml+xml");
        using var cliente = clientes.CreateClient("Radio");
        try
        {
            using var respuesta = await cliente.SendAsync(solicitud, ct);
            if (!respuesta.IsSuccessStatusCode)
                return Problem(statusCode: 502, detail: $"Azure Speech rechazó la solicitud (HTTP {(int)respuesta.StatusCode}).");
            var audio = await respuesta.Content.ReadAsByteArrayAsync(ct);
            if (audio.Length == 0) return Problem(statusCode: 502, detail: "Azure Speech devolvi? un audio vacío.");
            return File(audio, "audio/mpeg", $"radio-{tareaId}.mp3");
        }
        catch (HttpRequestException) { return Problem(statusCode: 502, detail: "No se pudo conectar con Azure Speech."); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { return Problem(statusCode: 504, detail: "Azure Speech tardó demasiado en responder."); }
    }

    [HttpPost("tareas/{tareaId:guid}/confirmar")]
    [Authorize(Politicas.Edicion)]
    public Task<TareaVista> ConfirmarTarea(Guid tareaId, SolicitudCierreTarea solicitud, CancellationToken ct) =>
        seguimiento.ConfirmarTareaAsync(tareaId, solicitud.Observacion, User.Id(), ct);

    [HttpPost("tareas/{tareaId:guid}/no-realizada")]
    [Authorize(Politicas.Edicion)]
    public Task<TareaVista> TareaNoRealizada(Guid tareaId, SolicitudCierreTarea solicitud, CancellationToken ct) =>
        seguimiento.MarcarNoRealizadaAsync(tareaId, solicitud.Observacion, User.Id(), ct);

    /// <summary>Bitácora de los intentos de envío SMS (RNF-04), con los destinos enmascarados.</summary>
    [HttpGet("bitacora-sms")]
    public IEnumerable<RegistroEnvioSms> BitacoraSms([FromQuery] int cantidad = 100) => bitacora.Recientes(Math.Clamp(cantidad, 1, 1000));
}
