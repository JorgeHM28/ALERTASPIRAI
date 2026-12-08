# Sistema de Alertas Tempranas · Río Piraí

**Proyecto:** Alertas Piraí, Sistema de Alertas Tempranas de inundación del río Piraí. API ASP.NET Core sobre **.NET 10** con PostgreSQL + PostGIS.

**Rama de la entrega:** [`entrega-api-swagger`](https://github.com/JorgeHM28/ALERTASPIRAI/tree/entrega-api-swagger)

## Equipo

| Integrante | Usuario de GitHub |
|---|---|
| César Bayes | [`rodetias123-coder`](https://github.com/rodetias123-coder) |
| Jorge Herbas | [`JorgeHM28`](https://github.com/JorgeHM28) |
| Miguel Mendoza | [`mangelomendozac-prog`](https://github.com/mangelomendozac-prog) |
| Pablo Quiroz | [`pabloquirozxd`](https://github.com/pabloquirozxd) |

**Acceso del docente:** el repositorio es privado. Jorge Herbas (`JorgeHM28`), dueño del repositorio, gestiona el acceso del docente.

## Entrega de la API desde Visual Studio

### Reproducir desde una base local vacía

Usa PostgreSQL con PostGIS. Para iniciar solo la base incluida ejecuta `docker compose up -d db`.:

```powershell
dotnet user-secrets remove "ConnectionStrings:Alertas" --project src/SistemaAlertas.Api
dotnet user-secrets remove "BaseDeDatos:MigrarAlIniciar" --project src/SistemaAlertas.Api
```

El perfil de desarrollo usa la conexión de Docker incluida y aplica automáticamente las migraciones, hasta `Sprint3Difusion`. Crea los usuarios iniciales y, cuando la tabla de zonas está vacía, carga los datos reales de la cuenca: los 22 municipios como zonas y 48 localidades como comunidades (ver `datos/cuenca-pirai/README.md`). Para otro servidor configura tu propia cadena. Ejemplo sin credenciales reales:

```text
Host=HOST;Port=5432;Database=BASE;Username=USUARIO;Password=CLAVE;SSL Mode=VerifyFull;Search Path=public,extensions
```

Sistema de alertas de inundación basado en CAP 1.2 (OASIS). Proyecto de Sistemas I (Scrum).

## Stack
- Backend: ASP.NET Core (.NET 10), EF Core + Npgsql + NetTopologySuite, autenticación JWT
- Base de datos: PostgreSQL 17 + PostGIS (Docker)
- Frontend: React 19 + Vite + TypeScript + Leaflet

## Cómo ejecutar

### Opción 1: todo con Docker (recomendada para el equipo)
Solo necesitas Docker Desktop abierto.

```bash
docker compose up -d --build     # base de datos, API y frontend
```

| Servicio | Dirección | Contenedor |
|---|---|---|
| Web | http://localhost:5173 | `sistema_alertas_web` |
| API | http://localhost:5080 (OpenAPI en `/openapi/v1.json`) | `sistema_alertas_api` |
| PostgreSQL + PostGIS | localhost:5433 | `sistema_alertas_db` |
| pgAdmin (visor de la base) | http://localhost:5050 | `sistema_alertas_pgadmin` |

Comandos útiles: `docker compose logs -f api` (ver logs), `docker compose down` (apagar) y `docker compose down -v` (apagar y borrar los datos).

### Opción 2: desarrollo local (para programar)
Requisitos: .NET SDK 10, Node 20 o superior y Docker Desktop.

```bash
docker compose up -d db                               # solo la base de datos
dotnet run --project src/SistemaAlertas.Api           # API en http://localhost:5080 (aplica migraciones al iniciar)
cd frontend && npm install && npm run dev             # Web en http://localhost:5173
```

No mezcles las dos opciones: si la API de Docker está corriendo, ocupa el puerto 5080.

Usuarios iniciales (solo en Development): **admin / Admin12345**, **operador / operador12345** y **aprobador / Aprobador12345**. Quien prepara un mensaje no puede aprobarlo, así que la aprobación la hace otra persona. Las cuentas de solo lectura las crea cada persona desde el login (**Crear una de consulta**). Cámbiales la contraseña después de entrar.

Para probar rápido en la web (el detalle está en [docs/historial-sprints.md](docs/historial-sprints.md)):
1. **Comunidades:** elige una localidad (por ejemplo, El Torno) y agrégale tu contacto con el canal SMS.
2. **Avisos → Importar CAP** con un archivo de `docs/ejemplos/sprint-3` (XML, JSON o Excel), o **Registrar a mano**.
3. **Mensajes:** prepara la versión, envíala a revisión, apruébala con otro usuario y difúndela.
4. **Seguimiento:** mira el avance por comunidad y confirma las tareas de radio, altavoz y redes.

## Pruebas

Plan, matriz de trazabilidad y defectos corregidos: [docs/historial-sprints.md](docs/historial-sprints.md#aseguramiento-de-la-calidad-sqa).

- **Unitarias:** `dotnet test` ejecuta las pruebas xUnit del dominio, la aplicación, la cola SMS y los datos de la cuenca (262 en esta entrega).
- **API con Postman:** la colección `postman/collections/SAT Rio Pirai` tiene una carpeta por requisito, con 151 peticiones y 337 aserciones. Incluye los casos de error y de permisos, por ejemplo "Consulta no puede crear zonas → 403".
  - En la app de Postman, abre esta carpeta del repo (Local View) o impórtala con **Import**, elige el entorno **Local** y ejecuta la colección completa con **Run**. El login guarda el token solo.
  - Por consola: `postman collection run "postman/collections/SAT Rio Pirai" -e postman/environments/Local.environment.yaml`

## Alcance del Sprint 1

| Requisito | Qué hace | API |
|---|---|---|
| RF-13 Usuarios y permisos | Login con JWT, 4 roles (Administrador, Operador, Aprobador, Consulta), alta, edición, activar o desactivar y cambio de contraseña. Siempre queda al menos un Administrador activo. | `/api/auth`, `/api/usuarios` |
| RF-09 Zonas en GeoJSON | Polígonos WGS84 guardados en PostGIS, validados (tipo, rango, autointersección). Importación de una FeatureCollection y exportación para Leaflet. | `/api/zonas`, `/api/zonas/importar`, `/api/zonas/geojson` |
| RF-12 Comunidades, contactos y canales | Comunidades por zona (con ubicación validada dentro del polígono), contactos con canales SMS, WhatsApp, llamada, email o radio, y un canal preferido. | `/api/comunidades`, `/api/contactos` |
| RF-01 Registro de avisos e importación CAP | Importa CAP 1.2 en XML o JSON (detecta el formato), valida contra el estándar, evita duplicados y guarda el área en PostGIS. El registro manual genera el CAP desde las zonas elegidas. | `/api/avisos`, `/api/avisos/importar`, `/api/avisos/{id}/cap` |

### Permisos por rol

| Rol | Ver datos | Editar zonas, comunidades y avisos | Gestionar usuarios |
|---|---|---|---|
| Administrador | ✔ | ✔ | ✔ |
| Operador | ✔ | ✔ | — |
| Aprobador | ✔ | — (aprobará mensajes en el Sprint 2) | — |
| Consulta | ✔ | — | — |

La matriz está en `src/SistemaAlertas.Api/Comun/Politicas.cs`.

## Mapa del código

Dónde está cada requisito, de la pantalla a la base. Las rutas parten de `src/SistemaAlertas.` (backend) y `frontend/src/paginas/` (web).

| Requisito | Pantalla (web) | API (`Api/Controllers/`) | Lógica (`Application/`) | Entidades (`Domain/`) |
|---|---|---|---|---|
| RF-13 Usuarios y roles | `Usuarios.tsx` | `AuthController`, `UsuariosController` | `Usuarios/ServicioUsuarios.cs` | `Usuarios/` |
| RF-09 Zonas GeoJSON | `Zonas.tsx`, `Mapa.tsx` | `ZonasController` | `Abstracciones.cs` (`IConversorGeoJson`), adaptador en `Infrastructure/Geo/` | `Zonas/` |
| RF-12 Comunidades y contactos | `Comunidades.tsx` | `ComunidadesController` | `Comunidades/`, proxy en `Infrastructure/Persistence/Repositorios/` | `Comunidades/` |
| RF-01 Avisos e importación CAP | `Avisos.tsx` | `AvisosController` | `Avisos/` (importadores en `Avisos/Importacion/`), `Cap/` | `Avisos/`, `Cap/` |
| RF-02, RF-11, RF-06 Versiones, aprobación y nivel | `Mensajes.tsx` | `VersionesController` | `Mensajes/ServicioVersiones.cs` | `Mensajes/` |
| RF-05 Protocolos oficiales | `Protocolos.tsx` | `ProtocolosController` | — | `Mensajes/ProtocoloOficial.cs` |
| RF-07 Destinos por comunidad | `Mensajes.tsx` | `VersionesController` | `Mensajes/ServicioDestinos.cs` | `Mensajes/ListaDestinos.cs` |
| RF-04 Difusión (SMS, WhatsApp, Email, radio) | `Mensajes.tsx` | `DifusionController` | `Difusion/` | `Difusion/` |
| RF-08 Seguimiento | `Seguimiento.tsx` | `DifusionController` | `Difusion/ServicioSeguimiento.cs` | `Difusion/` |
| Web pública | `Landing.tsx` | `PublicoController` | — | — |
| RNF-01 Disponibilidad | — | `DisponibilidadController` | `Disponibilidad/` | `Comun/Disponibilidad.cs` |

Los envíos reales están en `Infrastructure/`: `Sms/` (simulador, Twilio, SMS Gateway y sus decoradores), `Canales/` (WhatsApp, Email, radio) y `Difusion/` (cola persistente). La base: `Infrastructure/Persistence/` (tablas en `Configuraciones/Configuraciones.cs`, migraciones en `Migraciones/`). Los patrones y sus archivos están en [docs/patrones.md](docs/patrones.md).

## Estructura
```
src/SistemaAlertas.Domain          Entidades y reglas (Usuario, Zona, Comunidad, Contacto, Aviso, modelo CAP)
src/SistemaAlertas.Application     Casos de uso, Builder CAP, Factory Method de importadores
src/SistemaAlertas.Infrastructure  EF Core + PostGIS, migraciones, hash de contraseñas, JWT
src/SistemaAlertas.Api             Controladores REST, autorización por rol, manejo de errores
tests/SistemaAlertas.Tests         Pruebas xUnit
postman/                           Colección y entorno de Postman (formato v3, YAML)
frontend/                          SPA React + Leaflet
docs/patrones.md                   Patrones usados y descartados, y cómo encajan
docs/guia-uso.md                   Uso en red, pgAdmin, SMS, WhatsApp y Email
docs/historial-sprints.md          Qué hace cada sprint y aseguramiento de la calidad
docs/ejemplos/sprint-3/            Avisos simulados (XML, JSON y Excel) y la plantilla Excel
datos/cuenca-pirai/                Municipios y localidades reales de la cuenca
scripts/                           Limpieza de la base y generación de datos y ejemplos
.github/workflows/ci.yml           Integración continua
```

## Patrones de diseño
Ver [docs/patrones.md](docs/patrones.md).

## Notas
- En Mac con Apple Silicon la imagen `postgis/postgis` corre emulada (`platform: linux/amd64`), porque no publica una versión arm64.
- La clave JWT de `appsettings.Development.json` es solo para desarrollo. En producción se define con la variable de entorno `Jwt__Clave`.
