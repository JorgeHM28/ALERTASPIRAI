using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaAlertas.Api.Comun;
using SistemaAlertas.Application.Disponibilidad;

namespace SistemaAlertas.Api.Controllers;

/// <summary>RNF-01: disponibilidad medida y periodos sin servicio.</summary>
[ApiController]
[Route("api/disponibilidad")]
[Authorize(Politicas.Lectura)]
public sealed class DisponibilidadController(ServicioDisponibilidad servicio) : ControllerBase
{
    [HttpGet]
    public Task<InformeDisponibilidad> Informe([FromQuery] int dias = 30, CancellationToken ct = default) => servicio.InformeAsync(dias, ct);
}
