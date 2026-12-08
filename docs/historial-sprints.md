# Historial de sprints y calidad

Qué entregó cada sprint y cómo se aseguró la calidad.

## Sprint 2: mensajes, aprobación, destinos y web pública

Entrega: 20/11/2026. Requisitos: RF-02, RF-05, RF-06, RF-07 y RF-11.

### Flujo

1. Llega o se registra un **aviso oficial** (RF-01). No se modifica nunca.
2. Desde el aviso se **prepara una versión** del mensaje (`POST /api/avisos/{id}/versiones`). El tipo lo decide el sistema:
   - **Alert** si es la primera versión de ese evento.
   - **Update** si ya hay una versión aprobada, o si el aviso es un Update oficial del SENAMHI que referencia a un aviso registrado.
   - **Cancel** si el aviso oficial es un Cancel (y hay algo aprobado que cancelar).
   Los hechos (evento, urgencia, severidad, certeza), el nivel y el ámbito (vigencia y área) se copian del aviso y no se editan. El operador redacta el titular, la descripción y las instrucciones.
3. El borrador se corrige (`PUT /api/versiones/{id}`; un campo en `null` se conserva y `""` lo borra).
   Un borrador que no se va a usar se elimina con `DELETE /api/versiones/{id}`. Solo se eliminan borradores (lo que ya se envió a revisión, se rechazó o se aprobó es historial de RF-11) y solo los elimina quien los preparó o un administrador (si no, 403). El borrado queda en la bitácora del aviso.
   **Instrucciones oficiales (RF-05):** se eligen de un protocolo del catálogo con `PUT /api/versiones/{id}/protocolo` y `{ "protocoloId": "…" }` (o `null` para quitarlo). La versión copia el texto, el título y la cita (institución, documento y fecha). Mientras esté vinculada, las instrucciones no se editan a mano. Una alerta o actualización sin protocolo no pasa a revisión. La cancelación no lo exige. La corrección de una rechazada, y un Update que conserva las instrucciones, heredan el protocolo.
4. **Enviar a revisión** (`POST /api/versiones/{id}/enviar-revision`) genera el XML CAP 1.2 con el Builder y lo valida contra el **XSD oficial de OASIS** (`src/SistemaAlertas.Application/Cap/CAP-v1.2.xsd`, sin cambios, incluido como recurso del ensamblado). El XSD controla el orden de los elementos, las enumeraciones y el formato de las fechas. Si la versión está incompleta, o si el XML no es válido, queda como borrador y la respuesta dice por qué.
5. El **aprobador** revisa la fuente, las instrucciones, el contenido CAP, el tipo, las referencias y el alcance, y decide:
   - `POST /api/versiones/{id}/aprobar`: se guardan su identidad y la fecha. La versión queda inmutable.
   - **Separación de funciones:** quien preparó la versión no puede aprobarla, aunque sea administrador (400). En desarrollo se crea el usuario `aprobador` / `Aprobador12345` (rol Aprobador, `Semilla:ContrasenaAprobador`) para mostrar el flujo completo.
   - `POST /api/versiones/{id}/rechazar` con `{ "motivo": "…" }` (obligatorio). La versión vuelve al operador.
6. Una versión rechazada se corrige con `POST /api/versiones/{id}/corregir`, que crea la versión siguiente en borrador con el motivo a la vista (Prototype).
7. Una versión aprobada se corrige con `POST /api/versiones/{id}/update` o se cancela con `POST /api/versiones/{id}/cancel`. Al aprobarse, el Update o el Cancel reemplaza a la versión que referencia.
8. **Destinos** (RF-07): `GET /api/versiones/{id}/destinos/previa` muestra el alcance sin guardarlo. `POST /api/versiones/{id}/destinos` guarda la lista de una versión aprobada.
9. **Difusión** (`POST /api/difusion/{versionId}`): toma la versión aprobada vigente y los SMS de su lista de destinos.
10. **Web pública** (`GET /api/publico/avisos`, sin sesión): muestra la última versión aprobada de cada evento con texto, nivel en palabras, instrucciones y área. No muestra contactos ni datos internos.

### Referencias

- Un Update o Cancel solo puede referirse a la versión vigente de su mismo evento, que debe estar aprobada, no reemplazada y no ser un Cancel. Cualquier otra referencia se rechaza como **incoherente**. Una versión que no existe se rechaza como **referencia inexistente**.
- Un Update o Cancel oficial importado cuyo `<references>` apunta a un aviso que no está registrado se guarda igual, porque es el documento oficial. No se puede preparar un mensaje desde él (referencia inexistente).
- Cada evento tiene a lo sumo una versión en curso (borrador o en revisión).

### Protocolos oficiales (RF-05)

- Catálogo en `GET /api/protocolos` (`?activos=true` para elegir). Cada protocolo tiene título, instrucciones, institución, documento de referencia y fecha del documento, todos obligatorios.
- Lo mantiene un administrador: `POST /api/protocolos`, `PUT /api/protocolos/{id}` y `POST /api/protocolos/{id}/desactivar` o `/activar`. No se borra, porque las versiones lo citan.
- Si se corrige un protocolo, las versiones ya preparadas conservan el texto y la cita que copiaron.
- En desarrollo (`Semilla:DatosDemo`) se cargan dos protocolos de ejemplo, marcados como «Datos de demostración».

### Destinos por comunidad (RF-07)

- **Alcance:** son las comunidades cuya zona toca el área de la versión. Si la comunidad tiene ubicación, esa ubicación debe caer dentro del área.
- **Contactos:** solo entran los habilitados (activos, autorizados y con canal), por los canales elegidos. Los canales deben estar entre los aprobados (`Destinos:CanalesAprobados`, por defecto Sms, WhatsApp, Llamada y Radio; en el Sprint 3 se quitó Llamada).
- **Sin duplicados:** la clave de la tabla `destinos_envio` es (lista, canal, dirección).
- **Pendientes:** una comunidad del alcance que no aporta ningún destino queda en `comunidades_pendientes` con su motivo.
- Los destinos se ven enmascarados para quien no tiene permiso de edición.

### Nivel (RF-06)

El nivel sale de la severidad oficial y siempre se escribe con palabras:

| Severidad | Nivel |
|---|---|
| Extreme | Alerta roja |
| Severe | Alerta naranja |
| Moderate | Alerta amarilla |
| Minor | Alerta verde |

- El SMS empieza con el nivel en mayúsculas (`ALERTA NARANJA: …`).
- La radio y el altavoz reciben el texto completo para leerlo en voz alta.
- En la web el color solo acompaña al texto.

### Pantallas

- **Página de inicio pública** (sin sesión): avisos vigentes con su texto y un mapa, cancelaciones de las últimas 24 h y qué significa cada nivel. El enlace `/?aviso={id}` abre un aviso concreto.
- **Avisos**: tiene el botón «Preparar mensaje» y explica por qué un aviso no se puede preparar.
- **Protocolos**: catálogo de protocolos oficiales. Todos lo consultan; el administrador lo mantiene.
- **Mensajes**: lista de versiones por estado. El borrador tiene un selector «Protocolo oficial» que llena las instrucciones y muestra su fuente. Para cada versión permite editar el borrador, eliminarlo (con confirmación), enviarlo a revisión, aprobar o rechazar con motivo, corregir, preparar un Update o un Cancel, revisar los destinos por comunidad y difundir.

### Base de datos

La migración `Sprint2VersionesMensaje` hace lo siguiente:
- Agrega `avisos.referencias` y `avisos.cadena_id`, y rellena los avisos existentes.
- Crea `versiones_mensaje`, `listas_destinos`, `destinos_envio` y `comunidades_pendientes`.

La migración `Sprint2ProtocolosOficiales` crea `protocolos_oficiales` y agrega a `versiones_mensaje` las columnas `protocolo_id`, `protocolo_titulo` y `protocolo_cita`.

### Pendiente para retomar

Nada del Sprint 2. El catálogo de protocolos (RF-05), la regla de que quien prepara no aprueba y la validación contra el XSD oficial quedaron hechos el 24/11/2026.

## Sprint 3: difusión, seguimiento, datos reales y SQA

Entrega: 4/12/2026. Requisitos: RF-04, RF-08, RNF-02, RNF-04 y RNF-08, más los datos reales de la cuenca, el registro propio de cuentas de consulta, la importación desde Excel y el aseguramiento de la calidad (ver `docs/historial-sprints.md`).

### Datos

- **Reales:** los 22 municipios de la cuenca del Piraí (como zonas) y 48 localidades (como comunidades). Fuentes, criterio y cómo se regeneran: `datos/cuenca-pirai/README.md`. La API los carga sola al iniciar si la tabla de zonas está vacía (`Semilla:CuencaPirai`).
- **Simulados:** los avisos. Por indicación del docente no hay datos oficiales del SENAMHI ni del SEARPI. Los ejemplos de `docs/ejemplos/sprint-3` usan áreas reales del río, pero el remitente es `senamhi-simulado@sat-pirai.local` y la nota de cada aviso dice que es simulado.
- **Contactos:** ninguno. Cada integrante del equipo carga el suyo para recibir los SMS de la demo.
- **Usuarios:** los de los casos de uso (`admin`, `operador` y `aprobador`). Las cuentas de Consulta las crea cada persona con el registro propio.
- **Limpiar la base:** `scripts/limpiar-datos.sql` borra avisos, mensajes, zonas, comunidades y contactos, y conserva los tres usuarios. Antes de correrlo hay que sacar un respaldo con `pg_dump`.

### Flujo de la difusión (RF-04)

`POST /api/difusion/{versionId}` (rol Aprobador o Administrador), sobre una versión aprobada y vigente:

1. **Reglas** (Chain of Responsibility): el aviso no está descartado, la versión está aprobada, **no se difundió antes**, no fue reemplazada, está vigente y está completa.
2. **CAP emitido:** se toma el XML CAP 1.2 aprobado, se valida contra el XSD oficial, se calcula su SHA-256 y se archiva tal cual en `caps_emitidos`. Un Update o Cancel queda enlazado al CAP emitido de la versión que reemplaza. **Si el XML no es válido, no sale nada por ningún canal.**
3. **Web:** la versión queda marcada como publicada (`publicada_web_en`) y aparece en la página pública.
4. **SMS, WhatsApp y Email:** un SMS por contacto habilitado de la lista de destinos (RF-07), un mensaje por **grupo de WhatsApp** configurado y un correo por contacto con canal Email. WhatsApp y Email se activan cuando están configurados (ver `docs/guia-uso.md`). Al difundir se vuelve a mirar cada contacto: si se desactivó o perdió la autorización después de aprobar, ya no recibe.
5. **Tareas manuales:** radio y redes sociales, una para toda el área; altavoz, una por comunidad del alcance (también las comunidades sin contactos). Cada tarea lleva el texto listo para leer o publicar.
6. **Bitácora:** el evento Difundido pasa la versión y el aviso a "Difundido" y queda guardado en `eventos_aviso`.

Cada canal es independiente: si uno falla, queda una incidencia en la bitácora y los demás siguen.

**Update y Cancel.** Al difundir un Update o un Cancel, antes que nada se detiene lo que seguía pendiente de las versiones anteriores del mismo evento: los SMS en cola y las tareas sin hacer quedan como **Cancelado**, con el motivo. Lo ya enviado o confirmado no se toca. Un Cancel nunca lleva las instrucciones de la alerta. Usa la instrucción del Cancel oficial o un texto de cierre ("El aviso anterior queda cancelado…"), y no se le vincula protocolo. Un aviso Cancel es apto para difundirse, porque la población debe saber que la alerta terminó.

### Cola de envíos: SMS, WhatsApp y Email (RNF-02 y RNF-08)

- La cola es la tabla `trabajos_difusion`: sobrevive a un reinicio de la API.
- Un servicio en segundo plano revisa la cola cada 5 s (`Sms:IntervaloColaSegundos`). Toma lotes de 200 (`Sms:TamanoLote`) y manda 10 SMS a la vez (`Sms:EnviosSimultaneos`). En las pruebas, 1000 SMS con 20 ms de red cada uno terminan en unos 2 s.
- **Reintentos:** solo ante un fallo recuperable (proveedor saturado, sin red). Se reintenta a los 60 s, como máximo 2 veces (3 intentos en total). Un fallo definitivo, como un número inválido, no se reintenta.
- Antes de cada envío o reintento se revisa la versión. Si fue reemplazada por un Update o Cancel, ya no está aprobada o venció, el SMS queda **Cancelado** y no sale.
- **Proveedores:** Simulador (por defecto), Twilio, o **SMS Gateway for Android**: un celular manda los SMS con su chip, útil porque Twilio no da cuentas de prueba en Bolivia. Cómo configurarlo: `docs/guia-uso.md`.
- Un aviso de prueba o simulacro (`status` Exercise o Test) no sale por un proveedor real: queda **Bloqueado**. Con el simulador sale marcado `[PRUEBA]`.

### Seguimiento (RF-08)

- `GET /api/difusion/seguimiento`: versiones difundidas con su avance (porcentaje de trabajos terminados).
- `GET /api/difusion/seguimiento/{versionId}`: el CAP emitido, la publicación web, el avance por comunidad (SMS y altavoz), las tareas y cada SMS con sus intentos. También indica si el lote de SMS terminó dentro de los 5 minutos. Los teléfonos se ven enmascarados sin permiso de edición.
- `GET /api/difusion/{versionId}/cap`: el XML exacto que se emitió.
- `POST /api/difusion/tareas/{id}/confirmar` con `{ "observacion": "…" }` (opcional) y `POST /api/difusion/tareas/{id}/no-realizada` con el motivo (obligatorio). Son para Operador o Administrador. Una tarea cerrada no se vuelve a cerrar.
- **Pantalla Seguimiento:** se actualiza sola cada 10 s (RF-08 pide menos de 1 minuto). Los estados están escritos en palabras y el color solo acompaña.

### Importar desde Excel

- La plantilla es `docs/ejemplos/sprint-3/plantilla-aviso.xlsx`: en la hoja "Aviso" va el campo en la columna A y el valor en la B. Las filas `area` y `poligono` se pueden repetir en pares.
- En **Avisos > Importar CAP** se elige el `.xlsx`. La API lo recibe en base64 por el mismo `POST /api/avisos/importar` y lo reconoce por su firma.
- Sigue los mismos pasos que XML y JSON (Template Method) y termina en el Builder: se valida igual. El original se guarda con su SHA-256, calculado sobre el archivo, y se descarga como `.xlsx`.

### Registro propio y acceso

- `POST /api/auth/registro` con nombre de usuario, nombre completo, email y contraseña. La cuenta nace con el rol **Consulta** y vuelve con la sesión iniciada. Los otros roles los da un Administrador.
- El login y el registro tienen un límite de intentos por IP (`LimiteAcceso:PorMinuto`, 10 por defecto y 600 en desarrollo, para que corra la colección Postman).

### Base de datos

La migración `Sprint3Difusion`:

- Crea `caps_emitidos`, `trabajos_difusion` (una sola tabla para envío SMS y tarea manual, con la columna `tipo`) y `eventos_aviso`.
- Agrega `versiones_mensaje.publicada_web_en`.
- Amplía `avisos.tipo_contenido_original` a 100 caracteres (el tipo MIME del Excel).

La migración `Sprint3QuitarLlamada` quita el canal **Llamada**, porque el sistema no hace llamadas: borra esos canales de los contactos y de las listas de destinos. Los canales de un contacto quedan en SMS, WhatsApp, Email y Radio.

Relación con el diagrama ER: CAP emitido, Trabajo de difusión (Envío SMS y Tarea manual) y Bitácora quedan como tablas. El **Canal** se guarda como texto en cada trabajo (`Sms`, `Radio`, `Altavoz`, `RedesSociales`), igual que el canal de cada contacto. La relación "Dispone" (Comunidad y Canal, con su responsable) queda para cuando haya acuerdos con las comunidades.

### Archivos de prueba

| Archivo | Qué es |
|---|---|
| `01-alerta-naranja-el-torno.xml` | Alert, severidad Severe (naranja), tramo El Torno |
| `02-actualizacion-roja-el-torno.xml` | Update del 01, Extreme (roja) |
| `03-cancelacion-el-torno.xml` | Cancel del 02 |
| `04-alerta-amarilla-norte.json` | Alert, Moderate (amarilla), Montero, Portachuelo, General Saavedra y Mineros |
| `05-alerta-roja-porongo.xlsx` | Alert, Extreme (roja), Porongo y La Guardia, en la plantilla Excel |
| `06-simulacro-porongo.json` | Simulacro (`status` Exercise) |
| `plantilla-aviso.xlsx` | Plantilla vacía |
| `90-`, `91-`, `92-…` | Inválidos: sin `<info>`, Update sin `references` y Excel sin la hoja "Aviso" |

Se regeneran con `scripts/ejemplos/generar_avisos.py`. Los avisos vencen el 31/12/2026.

### Audio de radio

En Docker configura `RADIO_REGION` y `RADIO_CLAVE` en `.env` con la región y la clave del mismo recurso Azure Speech. Ejecuta `docker compose up -d --build`. Con dotnet en desarrollo guarda `Radio:Region` y `Radio:Clave` mediante `dotnet user-secrets set` en el proyecto `src/SistemaAlertas.Api`.

En **Seguimiento → Tareas manuales**, el operador o administrador puede generar el audio de una tarea de radio pendiente, escucharlo y descargar el MP3. El audio lee solo el mensaje a la población (nivel, descripción, instrucciones y zona), no la indicación para el operador. Generar el audio consume cuota de Azure; pedir de nuevo el de la misma tarea reutiliza el que ya se generó. El operador confirma la tarea después de emitir el aviso.

### Dónde corre el sistema

Por decisión del equipo (30/11/2026), el sistema se ejecuta **en local**, en la computadora del equipo con Docker, y no en un servidor. El SMS sale por un celular con SMS Gateway, que solo se alcanza en la misma red Wi‑Fi y cuya dirección cambia al reconectarse. WhatsApp sale por WAHA, que también corre en esa computadora. Para la demo: la computadora y el celular en la misma Wi‑Fi y, si cambió la dirección del celular, se corrige la `Url` (ver `docs/guia-uso.md`).

### Cierre de requisitos (30/11/2026)

Una revisión contra el documento del proyecto encontró cinco puntos incompletos. Quedaron así (migración `Sprint3CierreRequisitos`):

- **RF-09, historial de las zonas.** Al editar, reimportar o borrar una zona, su forma anterior (polígono, nivel, documento de origen, desde cuándo y hasta cuándo valió y quién la cambió) se guarda en `zonas_historial`. Se ve en **Zonas → Historial** y en `GET /api/zonas/{id}/historial`, y se conserva aunque la zona se borre.
- **RF-12, canales y responsables de la comunidad.** Cada comunidad registra sus canales (altavoz, radio, redes), con su responsable, cómo ubicarlo y si el uso está acordado (`GET/PUT /api/comunidades/{id}/canales`). En **Seguimiento**, cada tarea de altavoz o radio muestra al responsable de esa comunidad.
- **RF-08, evidencias.** A una tarea manual se le pueden subir archivos que la respaldan: imagen, PDF o audio, hasta 5 MB y 10 por tarea (`POST /api/difusion/tareas/{id}/evidencias`). Se descargan desde Seguimiento.
- **RNF-01, disponibilidad.** Un monitor guarda un latido cada minuto. Un hueco de más de 3 minutos (la API detenida o sin base) queda como periodo sin servicio. Seguimiento muestra el porcentaje de los últimos 30 días y los periodos (`GET /api/disponibilidad`).
- **RNF-02, preparación separada de la entrega.** El detalle del seguimiento mide la **preparación del despacho**: desde que se emite el CAP hasta que el último envío y la última tarea quedan creados. La entrega de los SMS, que depende del proveedor, se muestra aparte.

Además:
- **Comunidades:** la ubicación se elige con un clic en el mapa. La latitud y la longitud se llenan solas y el punto queda marcado con un pin rojo.
- **RNF-10:** todos los mapas llevan un texto alternativo que el lector de pantalla lee, con las zonas que muestra.

## Aseguramiento de la calidad (SQA)

Sprint 3. Cómo se prueba el sistema, qué cubre cada prueba, cómo se mide y qué defectos se encontraron.

### Resumen

| Control | Herramienta | Resultado (27/11/2026) |
|---|---|---|
| Pruebas unitarias y de integración | xUnit, EF Core en memoria | 262 pruebas, todas pasan |
| Pruebas de la API real | Colección Postman (CLI) contra PostgreSQL/PostGIS | 151 peticiones y 337 aserciones, 0 fallas. Se puede correr dos veces seguidas (la segunda da 336, porque una prueba acepta "ya estaba hecho") |
| Cobertura de código | coverlet (`tests/cobertura.runsettings`) | 81,4 % de líneas y 76,5 % de ramas (Domain 87,2 %, Application 81,0 %, Infrastructure 72,3 %) |
| Análisis estático .NET | Analizadores de .NET, conjunto recomendado (`Directory.Build.props`) | 0 avisos; en CI se compila con `-warnaserror` |
| Análisis estático frontend | TypeScript estricto (`tsc -b`) y ESLint | 0 errores, 2 advertencias de estilo de React (`Comunidades.tsx` y `Mapa.tsx`) |
| Integración continua | GitHub Actions (`.github/workflows/ci.yml`) | Backend, frontend y Postman en verde en GitHub |

### Cómo correr cada control

```bash
# Pruebas
dotnet test tests/SistemaAlertas.Tests

# Cobertura (deja coverage.cobertura.xml en ./cobertura)
dotnet test tests/SistemaAlertas.Tests --settings tests/cobertura.runsettings --collect:"XPlat Code Coverage" --results-directory cobertura

# Análisis estático como error
dotnet build SistemaAlertas.sln -warnaserror

# Frontend
cd frontend && npx tsc -b && npm run lint

# API real: levantar el sistema y correr la colección completa
docker compose up -d --build
postman collection run "postman/collections/SAT Rio Pirai" -e postman/environments/Local.environment.yaml
```

La colección deja datos de prueba en la base. Para no ensuciar la base de trabajo, se puede copiar a otra y apuntar la API a la copia:

```bash
docker exec sistema_alertas_db psql -U alertas -d postgres -c "CREATE DATABASE sistema_alertas_pruebas TEMPLATE sistema_alertas"
ConnectionStrings__Alertas="Host=localhost;Port=5433;Database=sistema_alertas_pruebas;Username=alertas;Password=alertas_dev" \
  ASPNETCORE_URLS=http://localhost:5081 dotnet run --no-launch-profile --project src/SistemaAlertas.Api
postman collection run "postman/collections/SAT Rio Pirai" -e postman/environments/Local.environment.yaml --env-var baseUrl=http://localhost:5081
```

### Estrategia

1. **Dominio primero.** Las reglas de negocio viven en las entidades (estados del aviso y de la versión, reintentos del SMS, tareas manuales, CAP emitido) y se prueban sin base ni red.
2. **Servicios con dobles de prueba.** La difusión, el módulo CAP y los decoradores SMS se prueban con fuentes, colas y proveedores falsos, para forzar fallos que con el sistema real son difíciles de provocar (el servidor web no responde, el proveedor SMS se cae).
3. **Persistencia con EF Core en memoria.** La cola SMS y la carga de la cuenca usan el mismo `AlertasDbContext` que la API, con un proveedor en memoria: son rápidas y corren en cualquier máquina.
4. **API real con Postman.** La colección recorre el sistema completo contra PostgreSQL/PostGIS: permisos, validaciones, el flujo aviso → versión → aprobación → difusión → seguimiento, y los casos de error.
5. **Datos de prueba propios.** Los avisos de `docs/ejemplos/sprint-3` (XML, JSON y Excel, válidos e inválidos) se usan en las pruebas automáticas y sirven para probar a mano.

### Matriz de trazabilidad

| Requisito | Pruebas xUnit | Carpeta Postman |
|---|---|---|
| RF-01 Registro e importación de avisos | `ImportadoresTests`, `AvisoAptitudTests`, `ModuloCapTests`, `EjemplosSprint3Tests` | RF-01 Avisos CAP; RF-04 RF-08 (Excel) |
| RF-02 Versiones Alert, Update y Cancel (un Cancel no lleva instrucciones de evacuación) | `VersionesMensajeTests`, `MensajeCapBuilderTests` | RF-02 RF-11 Mensajes y aprobación; RF-06 (Preparar Cancel) |
| RF-04 Difusión multicanal (SMS, WhatsApp a grupos, Email) y CAP emitido; un Update o Cancel detiene lo pendiente de la versión anterior | `ServicioDifusionTests`, `TrabajosDifusionTests`, `ColaSmsTests`, `CanalesAutomaticosTests`, `SmsGatewayEmisorTests`, `PatronesComportamientoTests` | RF-06 Web pública y difusión; RF-04 RF-08 |
| RF-05 Protocolos oficiales | `VersionesMensajeTests` | RF-02 RF-11 Mensajes y aprobación |
| RF-06 Texto y nivel en palabras | `VersionesMensajeTests` | RF-06 Web pública y difusión |
| RF-07 Destinos por comunidad | `VersionesMensajeTests` | RF-07 Destinos por comunidad |
| RF-08 Seguimiento, con evidencias de las tareas | `DatosCuencaPiraiTests` (conteos), `CierreRequisitosTests` (evidencias) | RF-04 RF-08 Difusión y seguimiento |
| RF-09 Zonas, con su historial | `ConversorGeoJsonTests`, `DominioTests`, `DatosCuencaPiraiTests`, `CierreRequisitosTests` | RF-09 Zonas GeoJSON (incluye el historial) |
| RF-11 Aprobación y rechazo | `VersionesMensajeTests`, `PatronesComportamientoTests` | RF-02 RF-11 Mensajes y aprobación |
| RF-12 Comunidades, contactos, canales y responsables | `DominioTests`, `ProxyRepositorioContactosTests`, `CierreRequisitosTests` | RF-12 Comunidades y contactos |
| RF-13 Usuarios, roles y registro propio | `DominioTests` | RF-13 Usuarios y permisos; RF-04 RF-08 (registro) |
| RNF-01 Disponibilidad y periodos sin servicio | `CierreRequisitosTests` | RF-04 RF-08 (disponibilidad) |
| RNF-02 Preparación del despacho (medida aparte de la entrega) y lote SMS en menos de 5 minutos | `ColaSmsTests` (1000 SMS, envío en paralelo) | RF-04 RF-08 (detalle del seguimiento) |
| RNF-04 Bitácora | `DecoradoresSmsTests`, `PatronesComportamientoTests` | RF-04 RF-08 (bitácora del aviso) |
| RNF-08 Reintentos solo ante fallos recuperables, revisando antes que la versión siga vigente | `TrabajosDifusionTests`, `ColaSmsTests`, `DecoradoresSmsTests` | — |

### Reglas de análisis estático que no se aplican

Están en `.editorconfig`, cada una con su motivo:

- **CA1707:** los nombres de las pruebas usan guiones bajos para leerse como frases.
- **CA1725:** los parámetros se llaman `ct` aunque la interfaz diga `cancellationToken`.
- **CA1710:** el código está en español (`ExcepcionDominio`).
- **CA1848 y CA1873:** el registro de alto rendimiento (`LoggerMessage`) no compensa con el volumen de logs del sistema.
- **CA1861:** las migraciones las genera EF Core.

### Defectos encontrados y corregidos en el Sprint 3

| # | Defecto | Cómo se encontró | Corrección |
|---|---|---|---|
| 1 | Importar un Excel daba error 500: su tipo MIME (65 caracteres) no entraba en `avisos.tipo_contenido_original` (64). | Postman, carpeta RF-04 RF-08 | La columna admite 100 caracteres (migración `Sprint3Difusion`). |
| 2 | Si una comunidad o un contacto se borraba después de guardar la lista de destinos, difundir fallaba por clave foránea. Además el error dejaba cambios pendientes que hacían fallar a los canales siguientes y a la bitácora. | Postman, carpeta RF-06 | Al difundir se vuelve a mirar cada contacto (debe existir y seguir activo y autorizado) y cada comunidad. Si un canal falla, se descartan sus cambios pendientes (`GuardarODescartarAsync`). |
| 3 | Un Update cuya versión anterior se aprobó pero nunca se difundió no se podía difundir: exigía un CAP previo que no existía. | Postman, carpeta RF-06 | El enlace al CAP previo queda vacío en ese caso; el XML conserva su `<references>`. |
| 4 | Una versión se podía difundir dos veces y duplicaba los SMS y las tareas. | Revisión del flujo | Nueva regla `ReglaNoDifundidaAntes` en la cadena de difusión y CAP emitido único por versión. |
| 5 | La fecha del documento de origen en el GeoJSON de zonas dependía de la configuración regional del servidor. | Analizador CA1305 | Se formatea con la cultura invariante. |
| 6 | El nombre de zona se comparaba en minúsculas según la configuración regional. | Analizadores CA1304 y CA1311 | Diccionario sin distinción de mayúsculas (`OrdinalIgnoreCase`) y minúsculas invariantes. |
| 7 | El login y el registro aceptaban intentos sin límite (fuerza bruta, cuentas masivas). | Revisión de seguridad | Límite por IP (`LimiteAcceso:PorMinuto`, 10 por defecto). |
| 8 | La cola SMS reintentaba dentro de la misma llamada con esperas de medio segundo; con los 60 s que pide RNF-08 habría bloqueado la cola. | Revisión de RNF-08 | El reintento lo agenda la cola persistente (`EnvioSms.ProximoIntento`). |

#### Prueba completa con los canales reales (30/11/2026)

| # | Defecto | Corrección | Prueba |
|---|---|---|---|
| 19 | En la prueba desde la app, el SMS de 237 caracteres se mandó en 2 partes; el celular lo marcó "Sent" (más de 25 s) pero no llegó, igual que la alerta partida del 27/11. WhatsApp, email y web sí llegaron. | El SMS de una alerta cabe siempre en un mensaje de 160 caracteres (nivel, lugar y primera instrucción; se acorta el titular antes que la instrucción) y no repite el nivel. El margen tras "Sent" sube a 60 s y la espera total a 120 s. | `TextoSmsTests` |

#### Revisión del audio de radio (30/11/2026)

Jorge agregó el audio MP3 de las tareas de radio con Azure Speech. En la revisión se corrigió:

| # | Defecto | Corrección | Prueba |
|---|---|---|---|
| 15 | El audio leía también la indicación para el operador ("Leer al aire en las radios comunitarias, dos veces: …"). | El audio lee el texto completo de la versión, que es el mensaje a la población (`TextoLocucion`). | `AudioRadioTests` |
| 16 | Cada clic en "Generar audio" volvía a pedirlo a Azure y gastaba cuota. | El MP3 de cada tarea se guarda en memoria y se reutiliza. | `AudioRadioTests` |
| 17 | `docker-compose.override.yml` cambiaba los nombres de los contenedores en todas las computadoras (`sprint3_radio_db`…), lo que rompía los comandos de los docs y scripts. | Se quitó el archivo; los contenedores vuelven a ser `sistema_alertas_*`. | — |
| 18 | Caracteres rotos ("generaci?n", "devolvi?") en el doc y en un mensaje de error. | Corregidos. La lógica pasó del controlador a `AudioRadioAzure` (Adapter), que se puede probar. | — |

#### Defectos de la prueba real con SMS Gateway (27/11/2026)

Un integrante del equipo probó el SMS con un celular real.

| # | Defecto | Corrección | Prueba |
|---|---|---|---|
| 13 | El sistema marcaba "Enviado" cuando el celular solo había **aceptado** el pedido. El chip rechazó la alerta (`RESULT_ERROR_GENERIC_FAILURE`), el SMS nunca llegó y no hubo reintento. | Después de enviar, se consulta `GET /message/{id}` hasta un resultado: `Failed` es fallo pasajero con el error del chip (la cola reintenta), `Delivered` o `Sent` estable es enviado, y si no hay resultado a tiempo es fallo pasajero. | `SmsGatewayEmisorTests` |
| 14 | La alerta tenía tildes: el celular usó UCS-2, la partió en tres mensajes de 70 caracteres y el chip la rechazó. El mismo texto sin tildes llegó. | El SMS sale sin tildes, sin ñ y solo con caracteres del alfabeto básico de SMS (`TextoSms.ParaSms`). Los demás canales conservan las tildes. | `TextoSmsTests`, `ServicioDifusionTests` |

#### Defectos del informe de pruebas del equipo (27/11/2026)

Un integrante del equipo probó el Sprint 3 por la interfaz y por la API y encontró estos cuatro. Están corregidos y cada uno tiene su prueba.

| # | Defecto | Corrección | Prueba |
|---|---|---|---|
| 9 | **RF-04:** un Update o Cancel no detenía los SMS ni las tareas pendientes de la versión anterior: el mensaje viejo podía salir después del nuevo. | Al difundir un Update o Cancel, el primer comando (`DetenerDespachosAnteriores`) cierra como **Cancelado** lo pendiente de las otras versiones del evento, con el motivo. Lo ya enviado o confirmado no se toca. | `ColaSmsTests`, Postman "Difundir el Cancel detiene lo pendiente" |
| 10 | **RNF-08:** los envíos y reintentos no revisaban que la versión siguiera aprobada y vigente. | Antes de cada envío o reintento la cola consulta `VersionMensaje.MotivoParaDetenerDifusion`: si la versión fue reemplazada, ya no está aprobada o venció, el SMS se cancela y no sale. Un Cancel vale aunque haya vencido. | `ColaSmsTests`, `TrabajosDifusionTests` |
| 11 | **Riesgo para la población:** una cancelación salía con las instrucciones de evacuación de la alerta. La copiaba de la versión que cancelaba, o la pisaba al vincular un protocolo. | Un Cancel no hereda el texto ni el protocolo de la alerta. Usa la instrucción oficial del Cancel o un texto de cierre (`InstruccionCancelNeutra`), y no admite protocolo. En la pantalla no aparece el selector de protocolo para un Cancel. | `VersionesMensajeTests`, Postman "Preparar Cancel" |
| 12 | Un aviso Cancel figuraba como "no apto para difusión", pero se difundía. | La regla es que **sí** se difunde: la población debe saber que la alerta terminó. Un Cancel enlazado a su alerta es apto sin expiración, área ni instrucción propias. Si no se encuentra el aviso que cancela, el motivo es "referencia inexistente". | `AvisoAptitudTests` |

### Pruebas con personas pendientes

No se hacen con código y todavía no hay registro: **RNF-03** (facilidad de operación con tareas observadas), **RNF-07** (matriz de navegadores y tamaños de pantalla), **RNF-09** (comprensión de los mensajes) y la parte de lector de pantalla y teclado de **RNF-10**. Al hacerlas, anotar aquí quién, cuándo, con qué dispositivo y qué se encontró.

### Riesgos que quedan

- **Twilio no se probó con una cuenta real.** El adaptador está probado con un cliente simulado; los SMS de la demo los "envía" el simulador.
- **El nivel de riesgo de cada municipio es un criterio propio**, no un dato oficial (ver `datos/cuenca-pirai/README.md`).
- **WhatsApp y Email se probaron contra servidores locales falsos** (un WAHA de prueba y un servidor SMTP de depuración) y con pruebas unitarias. Faltan las pruebas con WAHA y Gmail reales.
- **WAHA no es la API oficial de WhatsApp**: el número vinculado podría ser bloqueado. Para la demo se usa un número de prueba.
- **Reintento real de SMS con Twilio** (fallo del proveedor, 60 s, máximo 2): probado solo con proveedores falsos en `ColaSmsTests`, porque el simulador nunca falla.
