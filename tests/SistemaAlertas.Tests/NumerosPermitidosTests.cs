using SistemaAlertas.Application.Difusion.Sms;
using SistemaAlertas.Infrastructure.Sms.Decoradores;

namespace SistemaAlertas.Tests;

/// <summary>Con una SIM real, solo salen SMS a los números del equipo (Sms:NumerosPermitidos).</summary>
public class NumerosPermitidosTests
{
    private sealed class Celular(bool real = true) : IEmisorSms
    {
        public List<string> Enviados { get; } = [];
        public string Proveedor => "Celular";
        public bool EnviaReal => real;
        public Task<ResultadoEnvioSms> EnviarAsync(MensajeSms m, CancellationToken ct = default)
        { Enviados.Add(m.Destino); return Task.FromResult(ResultadoEnvioSms.Ok("ok")); }
    }

    [Fact]
    public async Task Un_numero_del_equipo_sale_aunque_venga_con_espacios()
    {
        var p = new Celular();
        var r = await new EmisorNumerosPermitidos(p, ["+591 700 00001"]).EnviarAsync(new MensajeSms("+59170000001", "x"));
        Assert.True(r.Exitoso);
        Assert.Equal(["+59170000001"], p.Enviados);
    }

    [Fact]
    public async Task Un_numero_fuera_de_la_lista_queda_bloqueado_y_no_sale()
    {
        var p = new Celular();
        var r = await new EmisorNumerosPermitidos(p, ["+59170000001"]).EnviarAsync(new MensajeSms("+59170000111", "x"));
        Assert.True(r.Bloqueado);
        Assert.False(r.Recuperable);
        Assert.Contains("fuera de la lista de prueba", r.Error);
        Assert.Empty(p.Enviados);
    }

    [Fact]
    public async Task Con_la_lista_vacia_no_restringe()
    {
        var p = new Celular();
        Assert.True((await new EmisorNumerosPermitidos(p, []).EnviarAsync(new MensajeSms("+59170000111", "x"))).Exitoso);
    }

    [Fact]
    public async Task Con_el_simulador_no_restringe_porque_no_envia_nada_real()
    {
        var p = new Celular(real: false);
        Assert.True((await new EmisorNumerosPermitidos(p, ["+59170000001"]).EnviarAsync(new MensajeSms("+59170000111", "x"))).Exitoso);
    }
}
