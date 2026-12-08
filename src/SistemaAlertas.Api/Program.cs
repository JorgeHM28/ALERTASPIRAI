using Microsoft.OpenApi;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SistemaAlertas.Api.Comun;
using SistemaAlertas.Application;
using SistemaAlertas.Application.Abstracciones;
using SistemaAlertas.Application.Avisos;
using SistemaAlertas.Application.Difusion.Canales;
using SistemaAlertas.Application.Mensajes;
using SistemaAlertas.Application.Usuarios;
using SistemaAlertas.Infrastructure;
using SistemaAlertas.Infrastructure.Persistence;
using SistemaAlertas.Infrastructure.Seguridad;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi(options => { options.AddDocumentTransformer((document, _, _) =>
{
    // Sin "servers" fijos: Swagger prueba los endpoints en la misma dirección y puerto desde donde se abrió
    // (Docker en 5080, Visual Studio en 7163/5057, otra IP...), y no siempre en el puerto de la API principal.
    document.Servers = [];
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
    };
    return Task.CompletedTask;
});
options.AddOperationTransformer((operation, context, _) =>
{
    var metadata = context.Description.ActionDescriptor.EndpointMetadata;
    if (metadata.OfType<Microsoft.AspNetCore.Authorization.IAuthorizeData>().Any()
        && !metadata.OfType<Microsoft.AspNetCore.Authorization.IAllowAnonymous>().Any())
    {
        operation.Security = [new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
        }];
    }
    return Task.CompletedTask;
});
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorErrores>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActualHttp>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton(builder.Configuration.GetSection(OpcionesCap.Seccion).Get<OpcionesCap>() ?? new OpcionesCap());
var opcionesDestinos = builder.Configuration.GetSection(OpcionesDestinos.Seccion).Get<OpcionesDestinos>() ?? new OpcionesDestinos();
// El correo es un canal aprobado cuando el servidor tiene configurado el envío por SMTP.
var opcionesEmail = builder.Configuration.GetSection(OpcionesEmail.Seccion).Get<OpcionesEmail>() ?? new OpcionesEmail();
if (opcionesEmail.Habilitado && !opcionesDestinos.CanalesAprobados.Contains(SistemaAlertas.Domain.Comunidades.TipoCanal.Email))
    opcionesDestinos.CanalesAprobados.Add(SistemaAlertas.Domain.Comunidades.TipoCanal.Email);
builder.Services.AddSingleton(opcionesDestinos);

// RF-13: autenticación con JWT y autorización por rol.
var jwt = builder.Configuration.GetSection(OpcionesJwt.Seccion).Get<OpcionesJwt>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Emisor,
            ValidAudience = jwt.Audiencia,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Clave)),
            NameClaimType = NombresClaim.Nombre,
            RoleClaimType = NombresClaim.Rol,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        o.Events = new JwtBearerEvents { OnTokenValidated = ValidacionSesion.AlValidarToken };
    });
builder.Services.AddAuthorization(o =>
{
    foreach (var (politica, roles) in Politicas.Todas())
        o.AddPolicy(politica, p => p.RequireAuthenticatedUser().RequireRole(roles.Select(r => r.ToString())));
});
builder.Services.AddHostedService<RevisionVigenciaAvisos>();
builder.Services.AddHostedService<ProcesadorColaSms>();
builder.Services.AddHostedService<MonitorDisponibilidad>();

builder.Services.AddLimitesPeticiones(builder.Configuration);

builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? ["http://localhost:5173"])
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(ui => ui.SwaggerEndpoint("/openapi/v1.json", "Alertas Pirai"));
}

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// La salud también dice por dónde salen los SMS: la colección Postman se detiene si saldrían SMS reales.
app.MapGet("/api/salud", async (AlertasDbContext db, SistemaAlertas.Application.Difusion.Sms.IEmisorSms sms) =>
    Results.Ok(new
    {
        estado = "ok",
        baseDeDatos = await db.Database.CanConnectAsync() ? "ok" : "sin conexión",
        hora = DateTimeOffset.UtcNow,
        sms = new
        {
            proveedor = sms.Proveedor,
            enviaReal = sms.EnviaReal
        }
    }));

// Aplica las migraciones y crea el primer Administrador.
if (app.Configuration.GetValue("BaseDeDatos:MigrarAlIniciar", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AlertasDbContext>();
    await db.Database.MigrateAsync();
    var contrasenaAdmin = app.Configuration["Semilla:ContrasenaAdmin"];
    if (!string.IsNullOrWhiteSpace(contrasenaAdmin))
        await scope.ServiceProvider.GetRequiredService<ServicioUsuarios>().SembrarAdministradorAsync(contrasenaAdmin, default);
    var contrasenaAprobador = app.Configuration["Semilla:ContrasenaAprobador"];
    if (!string.IsNullOrWhiteSpace(contrasenaAprobador))
        await scope.ServiceProvider.GetRequiredService<ServicioUsuarios>().SembrarAprobadorDemoAsync(contrasenaAprobador, default);
    var contrasenaOperador = app.Configuration["Semilla:ContrasenaOperador"];
    if (!string.IsNullOrWhiteSpace(contrasenaOperador))
        await scope.ServiceProvider.GetRequiredService<ServicioUsuarios>().SembrarOperadorDemoAsync(contrasenaOperador, default);
}

app.Run();

public partial class Program;
