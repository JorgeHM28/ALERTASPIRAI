using SistemaAlertas.Application.Difusion;

namespace SistemaAlertas.Tests;

/// <summary>El SMS sale sin tildes ni ñ para caber en el alfabeto básico de SMS (160 caracteres por mensaje).</summary>
public class TextoSmsTests
{
    [Fact]
    public void La_alerta_de_la_prueba_real_queda_sin_tildes_y_en_un_solo_mensaje()
    {
        const string original = "ALERTA NARANJA: Alerta naranja por crecida del río Piraí en El Torno. " +
            "Diríjase a la zona alta o al punto de encuentro de su comunidad. No cruce el río.";

        var sms = TextoSms.ParaSms(original);

        Assert.Equal("ALERTA NARANJA: Alerta naranja por crecida del rio Pirai en El Torno. " +
            "Dirijase a la zona alta o al punto de encuentro de su comunidad. No cruce el rio.", sms);
        Assert.All(sms, c => Assert.InRange(c, ' ', '~'));
        Assert.StartsWith("ALERTA NARANJA", sms); // RF-06: el nivel en palabras
        Assert.Equal(1, TextoSms.Partes(sms));
    }

    [Theory]
    [InlineData("Señal de evacuación", "Senal de evacuacion")]
    [InlineData("¿Qué hacer? ¡Salga ya!", "Que hacer? Salga ya!")]
    [InlineData("Pingüino «zona» – 10°", "Pinguino \"zona\" - 10 grados")]
    [InlineData("AÑO\nNUEVO", "ANO NUEVO")]
    [InlineData("Alerta 🔴 roja", "Alerta roja")]
    public void Reemplaza_lo_que_obligaria_a_usar_ucs2(string original, string esperado) =>
        Assert.Equal(esperado, TextoSms.ParaSms(original));

    [Fact]
    public void Un_texto_largo_no_se_corta_se_envia_en_varias_partes()
    {
        var largo = string.Join(' ', Enumerable.Repeat("Diríjase a la zona alta.", 12));
        var sms = TextoSms.ParaSms(largo);
        Assert.EndsWith("Dirijase a la zona alta.", sms);
        Assert.True(TextoSms.Partes(sms) > 1);
    }

    // ---------- El SMS de una alerta cabe en un solo mensaje ----------

    private const string Instruccion = "Diríjase de inmediato a la zona alta o al punto de encuentro de su comunidad. " +
        "Lleve documentos, agua y medicamentos. No cruce el río ni zonas inundadas.";

    [Fact]
    public void La_alerta_de_la_prueba_del_30_11_cabe_en_un_mensaje_con_nivel_e_instruccion()
    {
        // Es el caso que no llegó: 237 caracteres, partido en 2 SMS.
        var titular = Application.Mensajes.TextosMensaje.SinNivelRepetido("Alerta naranja por crecida del río Piraí en El Torno", "Alerta naranja");
        Assert.Equal("Crecida del río Piraí en El Torno", titular);
        var sms = Application.Mensajes.TextosMensaje.SmsDeUnMensaje("ACTUALIZACIÓN. ALERTA NARANJA: ", titular, Instruccion);
        var final = TextoSms.ParaSms(sms);

        Assert.True(final.Length <= 160, $"{final.Length}: {final}");
        Assert.Equal(1, TextoSms.Partes(final));
        Assert.StartsWith("ACTUALIZACION. ALERTA NARANJA:", final);
        Assert.Equal("ACTUALIZACION. ALERTA NARANJA: Crecida del rio Pirai en El Torno. " +
            "Dirijase de inmediato a la zona alta o al punto de encuentro de su comunidad.", final);
    }

    [Fact]
    public void Si_el_titular_es_largo_se_acorta_el_titular_y_no_la_instruccion()
    {
        var titular = string.Join(' ', Enumerable.Repeat("Crecida extraordinaria del río Piraí", 5));
        var sms = TextoSms.ParaSms(Application.Mensajes.TextosMensaje.SmsDeUnMensaje("ALERTA ROJA: ", titular, Instruccion));
        Assert.True(sms.Length <= 160, sms);
        Assert.StartsWith("ALERTA ROJA: ", sms);
        Assert.Contains("... Dirijase", sms);
        Assert.EndsWith("Dirijase de inmediato a la zona alta o al punto de encuentro de su comunidad.", sms);
    }

    [Fact]
    public void Un_texto_corto_queda_igual_y_una_instruccion_enorme_se_recorta_sin_pasar_de_160()
    {
        Assert.Equal("ALERTA AMARILLA: Crecida en Montero. Esté atento.",
            Application.Mensajes.TextosMensaje.SmsDeUnMensaje("ALERTA AMARILLA: ", "Crecida en Montero", "Esté atento."));
        var enorme = string.Join(' ', Enumerable.Repeat("aleje a niños y animales de la orilla", 10)) + ".";
        var sms = TextoSms.ParaSms(Application.Mensajes.TextosMensaje.SmsDeUnMensaje("ALERTA ROJA: ", "Crecida", enorme));
        Assert.True(sms.Length <= 160, sms);
        Assert.StartsWith("ALERTA ROJA: ", sms);
    }
}
