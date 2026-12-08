# Avisos de la defensa final (16/12/2026)

Avisos simulados de un solo evento en el tramo El Torno del río Piraí, en los tres formatos que importa el sistema. Se importan en orden en **Avisos → Importar CAP**:

| Archivo | Qué es |
|---|---|
| `01-alerta-naranja-el-torno.xml` | Alert, Severe (alerta naranja) |
| `02-actualizacion-roja-el-torno.xlsx` | Update del 01, Extreme (alerta roja), en la plantilla Excel |
| `03-cancelacion-el-torno.json` | Cancel del 02 (fin de la alerta) |
| `90-invalido-sin-info.xml` | Inválido: el sistema lo rechaza |

Antes de la demo (o para ensayarla otra vez): `bash scripts/reiniciar-demo.sh` saca un respaldo y borra avisos y mensajes; conserva usuarios, zonas, comunidades, contactos y protocolos.

Se regeneran con `python scripts/ejemplos/generar_demo_defensa.py [AAAA-MM-DD]` (por defecto, el 16/12/2026).
