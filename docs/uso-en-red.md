# Usar el sistema entre varias computadoras

El sistema corre en **una sola computadora** (la del equipo, con Docker) y los demás entran desde su navegador por la red Wi‑Fi. Todos ven los mismos datos en tiempo real: lo que uno registra o aprueba lo ven los demás, y **Seguimiento** se actualiza solo cada 10 segundos.

## 1. En la computadora que corre el sistema

1. Conéctala a la misma Wi‑Fi que los demás y levanta el sistema: `docker compose up -d --build` (agrega `--profile whatsapp` si usan WhatsApp).
2. Averigua su IP para decírsela a los demás:
   - Mac: `ipconfig getifaddr en0` (por ejemplo `10.26.79.81`).
   - Windows: `ipconfig` → "Dirección IPv4".
3. En Mac, si aparece el aviso del firewall para Docker, acéptalo (Ajustes del Sistema → Red → Firewall).

No hay que configurar la IP en ningún archivo: la web llama a la API en su misma dirección (`/api/...`) y el nginx del contenedor `web` la reenvía a la API. Si la IP cambia, el sistema sigue funcionando; solo cambia la dirección que abren los demás.

## 2. En las demás computadoras

Abren en el navegador `http://10.26.79.81:5173` (la IP de la computadora del sistema). No instalan nada.

Para comprobar que llegan a la API: `http://10.26.79.81:5080/api/salud` debe responder `"estado":"ok"`.

## 3. Una cuenta y un rol por persona

Quien tenga `admin` crea las cuentas en **Usuarios** (o cada uno crea la suya con **Crear una de consulta** en el login y el admin le cambia el rol):

| Persona | Rol | Qué hace en la prueba |
|---|---|---|
| Uno | Operador | Registra o importa el aviso, prepara el mensaje, carga comunidades y contactos, confirma las tareas |
| Otro | Aprobador | Revisa, aprueba o rechaza con motivo, y difunde |
| Otro | Consulta | Mira Seguimiento y la web pública (solo lectura) |
| Otro | Administrador | Gestiona usuarios y protocolos |

Quien prepara una versión no puede aprobarla: por eso conviene que operador y aprobador sean personas distintas.

## Si no conecta

- **La página no abre desde otra computadora:** revisen que estén en la misma Wi‑Fi y que la IP sea la correcta. Algunas redes (como la de la universidad) aíslan los dispositivos entre sí; en ese caso usen un punto de acceso del celular de uno del equipo.
- **La página abre pero dice que no puede conectar con el servidor:** falta `API_URL_RED` o no se reconstruyó con `--build`.
- **Error de CORS en la consola del navegador:** falta `WEB_URL_RED` o no coincide exactamente con la dirección que se abre en el navegador.
