using System.Net;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using SistemaAlertas.Application.Difusion.Canales;
using SistemaAlertas.Domain.Difusion;
using SistemaAlertas.Infrastructure.Canales;
using SistemaAlertas.Infrastructure.Persistence;

namespace SistemaAlertas.Tests;

/// <summary>Audio de las tareas de radio con Azure Speech (aporte de Jorge, corregido).</summary>
public class AudioRadioTests
{
    private const string TextoCompleto = "ALERTA NARANJA. Crecida del río Piraí en El Torno. Qué hacer: Diríjase a la zona alta.";

    private sealed class AzureFalso(HttpStatusCode estado = HttpStatusCode.OK, byte[]? mp3 = null) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Pedido, string Cuerpo)> Pedidos { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Pedidos.Add((request, await request.Content!.ReadAsStringAsync(ct)));
            return new HttpResponseMessage(estado) { Content = new ByteArrayContent(mp3 ?? [0x49, 0x44, 0x33, 0x04]) };
        }
    }

    private sealed class Textos : ITextoVersiones
    {
        public Task<string?> TextoCompletoAsync(Guid versionId, CancellationToken ct = default) => Task.FromResult<string?>(TextoCompleto);
    }

    private static readonly OpcionesRadio Opciones = new() { Region = "eastus", Clave = "clave-azure" };

    private static (AudioRadioAzure Audio, AzureFalso Azure, TareaManual Tarea, AlertasDbContext Db) Armar(
        OpcionesRadio? opciones = null, AzureFalso? azure = null, bool esPrueba = false, CanalDifusion canal = CanalDifusion.Radio)
    {
        var db = new AlertasDbContext(new DbContextOptionsBuilder<AlertasDbContext>().UseInMemoryDatabase($"radio-{Guid.NewGuid()}").Options);
        // La tarea lleva la indicación para el operador antes del mensaje, como la redacta RedaccionRadio.
        var tarea = new TareaManual(Guid.NewGuid(), Guid.NewGuid(), null, canal, $"Leer al aire en las radios comunitarias, dos veces: {TextoCompleto}",
            esPrueba, DateTimeOffset.UtcNow);
        db.TrabajosDifusion.Add(tarea);
        db.SaveChanges();
        azure ??= new AzureFalso();
        return (new AudioRadioAzure(new HttpClient(azure), opciones ?? Opciones, db, new Textos()), azure, tarea, db);
    }

    [Fact]
    public async Task Lee_solo_el_mensaje_a_la_poblacion_con_la_voz_boliviana()
    {
        var (audio, azure, tarea, _) = Armar();

        var r = await audio.GenerarAsync(tarea.Id);

        Assert.NotNull(r.Mp3);
        var (pedido, cuerpo) = Assert.Single(azure.Pedidos);
        Assert.Equal("https://eastus.tts.speech.microsoft.com/cognitiveservices/v1", pedido.RequestUri!.ToString());
        Assert.Equal("clave-azure", pedido.Headers.GetValues("Ocp-Apim-Subscription-Key").Single());
        Assert.Equal("audio-24khz-48kbitrate-mono-mp3", pedido.Headers.GetValues("X-Microsoft-OutputFormat").Single());
        var ssml = XDocument.Parse(cuerpo);
        XNamespace ns = "http://www.w3.org/2001/10/synthesis";
        var voz = ssml.Root!.Element(ns + "voice")!;
        Assert.Equal("es-BO-SofiaNeural", voz.Attribute("name")!.Value);
        Assert.Equal(TextoCompleto, voz.Value);
        Assert.DoesNotContain("Leer al aire", cuerpo);
    }

    [Fact]
    public async Task Pedir_otra_vez_el_mismo_audio_no_vuelve_a_llamar_a_azure()
    {
        var (audio, azure, tarea, _) = Armar();
        await audio.GenerarAsync(tarea.Id);
        var r = await audio.GenerarAsync(tarea.Id);
        Assert.NotNull(r.Mp3);
        Assert.Single(azure.Pedidos);
    }

    [Fact]
    public async Task Un_simulacro_lo_dice_al_empezar()
    {
        var (audio, azure, tarea, _) = Armar(esPrueba: true);
        await audio.GenerarAsync(tarea.Id);
        Assert.Contains("Simulacro. Esto es un ejercicio", azure.Pedidos.Single().Cuerpo);
    }

    [Fact]
    public async Task Sin_configurar_responde_503_sin_llamar_a_azure()
    {
        var (audio, azure, tarea, _) = Armar(new OpcionesRadio { Region = "east-us!", Clave = "k" });
        var r = await audio.GenerarAsync(tarea.Id);
        Assert.Equal(503, r.Estado);
        Assert.Empty(azure.Pedidos);
    }

    [Fact]
    public async Task Una_tarea_cerrada_o_que_no_es_de_radio_no_genera_audio()
    {
        var (audio, _, tarea, db) = Armar();
        tarea.Confirmar(Guid.NewGuid(), null, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
        Assert.Equal(409, (await audio.GenerarAsync(tarea.Id)).Estado);

        var (audio2, _, altavoz, _) = Armar(canal: CanalDifusion.Altavoz);
        Assert.Equal(404, (await audio2.GenerarAsync(altavoz.Id)).Estado);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task Si_azure_rechaza_responde_502_con_el_codigo(HttpStatusCode estado)
    {
        var (audio, _, tarea, _) = Armar(azure: new AzureFalso(estado));
        var r = await audio.GenerarAsync(tarea.Id);
        Assert.Equal(502, r.Estado);
        Assert.Contains(((int)estado).ToString(System.Globalization.CultureInfo.InvariantCulture), r.Error);
    }

    [Fact]
    public async Task Un_audio_vacio_es_un_error()
    {
        var (audio, _, tarea, _) = Armar(azure: new AzureFalso(mp3: []));
        Assert.Equal(502, (await audio.GenerarAsync(tarea.Id)).Estado);
    }
}
