#!/usr/bin/env bash
# Deja la base lista para la demo de la defensa (o para volver a ensayarla).
#  1. Saca un respaldo en respaldos/antes-demo-FECHA.dump
#  2. Borra avisos, mensajes, difusiones y seguimiento (scripts/limpiar-datos.sql)
# Conserva usuarios, zonas, comunidades, contactos y protocolos.
# Uso, con el sistema levantado (docker compose up -d):
#   bash scripts/reiniciar-demo.sh
# Para volver al estado anterior:
#   docker exec -i sistema_alertas_db pg_restore -U alertas -d sistema_alertas --clean --if-exists < respaldos/antes-demo-FECHA.dump
set -euo pipefail
cd "$(dirname "$0")/.."

respaldo="respaldos/antes-demo-$(date +%Y%m%d-%H%M).dump"
mkdir -p respaldos
docker exec sistema_alertas_db pg_dump -U alertas -d sistema_alertas -Fc > "$respaldo"
echo "Respaldo: $respaldo"

docker exec -i sistema_alertas_db psql -U alertas -d sistema_alertas -v ON_ERROR_STOP=1 -q < scripts/limpiar-datos.sql

docker exec sistema_alertas_db psql -U alertas -d sistema_alertas -At -F ' | ' -c "
  select 'avisos', count(*) from avisos union all
  select 'versiones', count(*) from versiones_mensaje union all
  select 'comunidades', count(*) from comunidades union all
  select 'contactos', count(*) from contactos union all
  select 'protocolos activos', count(*) from protocolos_oficiales where activo union all
  select 'usuarios', count(*) from usuarios"
echo "Base lista para la demo. Importa los avisos de docs/ejemplos/defensa en orden: 01, 02, 03."
