-- Borra solo avisos y mensajes para volver a probar.
-- Conserva usuarios, zonas, comunidades, contactos y protocolos.
-- Antes de correrlo, sacar un respaldo:
--   docker exec sistema_alertas_db pg_dump -U alertas -d sistema_alertas -Fc > respaldos/antes.dump
-- Uso:
--   docker exec -i sistema_alertas_db psql -U alertas -d sistema_alertas -v ON_ERROR_STOP=1 < scripts/limpiar-datos.sql
TRUNCATE evidencias_tarea, trabajos_difusion, destinos_envio, comunidades_pendientes, listas_destinos,
         caps_emitidos, eventos_aviso, versiones_mensaje, avisos;
