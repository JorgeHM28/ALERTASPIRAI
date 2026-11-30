using SistemaAlertas.Application.Difusion;
using SistemaAlertas.Domain.Cap;
using SistemaAlertas.Domain.Mensajes;

namespace SistemaAlertas.Application.Mensajes;

/// <summary>
/// RF-06: cómo se lee una versión fuera de la web. El nivel va siempre en palabras ("ALERTA NARANJA"),
/// porque el SMS, la radio y el altavoz no tienen color.
/// </summary>
public static class TextosMensaje
{
    /// <summary>
    /// Un SMS sin tildes admite 160 caracteres. Más largo se parte en varios mensajes, y en la prueba real el chip
    /// rechazó o perdió los SMS partidos: por eso el SMS de una alerta nunca pasa de un mensaje.
    /// </summary>
    public const int LargoMaximoSms = TextoSms.LargoUnMensaje;

    /// <summary>Texto corto (SMS, altavoz) y texto completo para lectura (radio, web).</summary>
    public static (string Sms, string Completo) De(VersionMensaje v)
    {
        var c = v.Contenido;
        var titular = c.Titular ?? c.Evento;
        var prefijo = v.Tipo switch
        {
            TipoMensajeCap.Update => "ACTUALIZACIÓN. ",
            TipoMensajeCap.Cancel => "AVISO CANCELADO. ",
            _ => string.Empty
        };
        var nivel = v.Tipo == TipoMensajeCap.Cancel ? string.Empty : c.Nivel.Texto.ToUpperInvariant() + ": ";
        var sms = SmsDeUnMensaje(prefijo + nivel, SinNivelRepetido(titular, c.Nivel.Texto), c.Instruccion);

        var partes = new List<string?>
        {
            $"{prefijo}{c.Nivel.Texto}. {titular}.",
            c.Descripcion,
            string.IsNullOrWhiteSpace(c.Instruccion) ? null : "Qué hacer: " + c.Instruccion,
            string.IsNullOrWhiteSpace(c.DescripcionArea) ? null : "Zona: " + c.DescripcionArea,
            c.Expira is { } e ? $"Vigente hasta: {e.ToOffset(TimeSpan.FromHours(-4)):dd/MM/yyyy HH:mm} (hora de Bolivia)." : null
        };
        return (sms, string.Join("\n\n", partes.Where(p => !string.IsNullOrWhiteSpace(p))));
    }

    /// <summary>
    /// Arma el SMS para que quepa en un solo mensaje (160 caracteres, contados ya sin tildes). Prioridad: el nivel en
    /// palabras, después la primera instrucción y después el titular. Se agregan más instrucciones mientras quepan;
    /// si no alcanza, se acorta el titular y, en último caso, la instrucción, siempre en un límite de palabra.
    /// </summary>
    public static string SmsDeUnMensaje(string cabecera, string titular, string? instruccion)
    {
        static int Largo(string t) => TextoSms.ParaSms(t).Length;
        var frases = (instruccion ?? string.Empty)
            .Split(". ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(f => f.TrimEnd('.') + ".").ToList();
        titular = titular.Trim().TrimEnd('.');

        string Armar(string tit, IEnumerable<string> fr) =>
            $"{cabecera}{tit}{(tit.EndsWith("...", StringComparison.Ordinal) ? " " : ". ")}{string.Join(' ', fr)}".Trim();

        // 1. Titular completo y todas las frases que quepan, en orden.
        var usadas = new List<string>();
        foreach (var f in frases)
        {
            if (Largo(Armar(titular, usadas.Append(f))) > LargoMaximoSms) break;
            usadas.Add(f);
        }
        if (usadas.Count > 0 || frases.Count == 0)
        {
            var texto = Armar(titular, usadas);
            return Largo(texto) <= LargoMaximoSms ? texto : Recortar(texto, LargoMaximoSms);
        }

        // 2. No entra ni la primera instrucción: se acorta el titular para dejarle lugar.
        var primera = frases[0];
        var espacio = LargoMaximoSms - Largo($"{cabecera}. {primera}");
        if (espacio >= 15) return Armar(Recortar(titular, espacio), [primera]);

        // 3. La instrucción sola ya es muy larga: va la cabecera y la instrucción recortada.
        return Recortar($"{cabecera}{primera}", LargoMaximoSms);
    }

    /// <summary>
    /// "ALERTA NARANJA: Alerta naranja por crecida…" repite el nivel. En el SMS se quita del titular ("Crecida…"),
    /// porque cada carácter cuenta.
    /// </summary>
    public static string SinNivelRepetido(string titular, string nivel)
    {
        var t = titular.Trim();
        if (!t.StartsWith(nivel, StringComparison.OrdinalIgnoreCase)) return t;
        t = t[nivel.Length..].TrimStart(' ', ':', ',', '-', '.');
        if (t.StartsWith("por ", StringComparison.OrdinalIgnoreCase)) t = t[4..];
        return t.Length == 0 ? titular.Trim() : char.ToUpperInvariant(t[0]) + t[1..];
    }

    /// <summary>Corta en un límite de palabra y agrega "...", sin pasar del largo (contado sin tildes).</summary>
    private static string Recortar(string texto, int maximo)
    {
        if (TextoSms.ParaSms(texto).Length <= maximo) return texto;
        var palabras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        while (palabras.Count > 1 && TextoSms.ParaSms(string.Join(' ', palabras) + "...").Length > maximo)
            palabras.RemoveAt(palabras.Count - 1);
        var corto = string.Join(' ', palabras).TrimEnd(',', ';', ':', '.') + "...";
        return TextoSms.ParaSms(corto).Length <= maximo ? corto : TextoSms.ParaSms(corto)[..maximo];
    }
}
