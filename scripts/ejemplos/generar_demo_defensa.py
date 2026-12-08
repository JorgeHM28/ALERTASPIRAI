"""Genera los avisos simulados de la defensa final en docs/ejemplos/defensa.

Un solo evento en el tramo El Torno del río Piraí, en los tres formatos que importa el sistema:
  01 Alert naranja (XML)  ->  02 Update roja (Excel)  ->  03 Cancel (JSON)
más un aviso inválido para mostrar la validación.

Los avisos son SIMULADOS: el remitente es una dirección local y la nota lo dice. El área es real.
Las horas se fijan en la mañana del día de la defensa, para que el aviso se vea "de hoy".

Uso:
  python scripts/ejemplos/generar_demo_defensa.py              # 2026-12-16
  python scripts/ejemplos/generar_demo_defensa.py 2026-12-15   # para ensayar otro día
Necesita openpyxl.
"""
import json, pathlib, sys
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment

DIA = sys.argv[1] if len(sys.argv) > 1 else '2026-12-16'
OUT = pathlib.Path(__file__).resolve().parents[2] / 'docs' / 'ejemplos' / 'defensa'
OUT.mkdir(parents=True, exist_ok=True)
NS = 'urn:oasis:names:tc:emergency:cap:1.2'
REMITENTE = 'senamhi-simulado@sat-pirai.local'
NOMBRE = 'SENAMHI Santa Cruz (simulado)'
NOTA = 'Aviso simulado para la defensa del SAT Río Piraí. No es un aviso oficial.'
EXPIRA = '2026-12-31T23:00:00-04:00'
EVENTO = 'Crecida del río Piraí'
SUFIJO = DIA.replace('-', '')[2:]  # 261216

def hora(hhmm):
    return f'{DIA}T{hhmm}:00-04:00'

# Tramo real: contiene El Torno, Jorochito, Limoncito, Santa Rita, Junta Piraí y La Angostura.
AREA = 'Río Piraí, tramo El Torno (La Angostura a Junta Piraí)'
POLIGONO = '-17.95,-63.53 -17.95,-63.34 -18.18,-63.34 -18.18,-63.53 -17.95,-63.53'

ALERTA = dict(id=f'SENAMHI-SIM-DEF-{SUFIJO}-01', sent=hora('06:00'))
UPDATE = dict(id=f'SENAMHI-SIM-DEF-{SUFIJO}-02', sent=hora('07:00'))
CANCEL = dict(id=f'SENAMHI-SIM-DEF-{SUFIJO}-03', sent=hora('08:00'))

def ref(a):
    return f'{REMITENTE},{a["id"]},{a["sent"]}'

# ---------- 01: Alert naranja en XML ----------
(OUT / '01-alerta-naranja-el-torno.xml').write_text(f'''<?xml version="1.0" encoding="UTF-8"?>
<alert xmlns="{NS}">
  <identifier>{ALERTA["id"]}</identifier>
  <sender>{REMITENTE}</sender>
  <sent>{ALERTA["sent"]}</sent>
  <status>Actual</status>
  <msgType>Alert</msgType>
  <scope>Public</scope>
  <note>{NOTA}</note>
  <info>
    <language>es-BO</language>
    <category>Met</category>
    <event>{EVENTO}</event>
    <urgency>Expected</urgency>
    <severity>Severe</severity>
    <certainty>Likely</certainty>
    <effective>{ALERTA["sent"]}</effective>
    <expires>{EXPIRA}</expires>
    <senderName>{NOMBRE}</senderName>
    <headline>Alerta naranja por crecida del río Piraí en El Torno</headline>
    <description>Lluvias de 70 mm en la cuenca alta durante la noche. El nivel del río en La Angostura subió 1,4 m en 6 horas y sigue subiendo.</description>
    <instruction>Aléjese de las riberas del Piraí. Prepare su mochila de emergencia y ubique la ruta de evacuación de su comunidad.</instruction>
    <area>
      <areaDesc>{AREA}</areaDesc>
      <polygon>{POLIGONO}</polygon>
    </area>
  </info>
</alert>
''', encoding='utf-8')

# ---------- 02: Update rojo en Excel (misma plantilla que docs/ejemplos/sprint-3/plantilla-aviso.xlsx) ----------
CAMPOS = [
    ('identificador', 'Código único del aviso', UPDATE['id']),
    ('remitente', 'Correo de quien emite', REMITENTE),
    ('enviado', 'Fecha y hora de emisión (AAAA-MM-DDTHH:MM-04:00)', UPDATE['sent']),
    ('estado', 'Actual, Exercise (simulacro) o Test', 'Actual'),
    ('tipo', 'Alert, Update o Cancel', 'Update'),
    ('referencias', 'Solo para Update o Cancel: remitente,identificador,enviado del aviso anterior', ref(ALERTA)),
    ('nota', 'Observación', NOTA),
    ('categoria', 'Met (meteorológico) o Geo, Safety...', 'Met'),
    ('evento', 'Qué pasa', EVENTO),
    ('urgencia', 'Immediate, Expected, Future o Past', 'Immediate'),
    ('severidad', 'Extreme (roja), Severe (naranja), Moderate (amarilla) o Minor (verde)', 'Extreme'),
    ('certeza', 'Observed, Likely, Possible o Unlikely', 'Observed'),
    ('nombreRemitente', 'Institución', NOMBRE),
    ('titular', 'Titular corto', 'Alerta roja: desborde del río Piraí en El Torno'),
    ('descripcion', 'Qué se observó y qué se espera', 'El río superó la cota de desborde en Jorochito y Limoncito. El agua llegaría a Santa Rita y Junta Piraí en 3 a 5 horas.'),
    ('instruccion', 'Qué debe hacer la población', 'Evacúe de inmediato hacia la zona alta o al punto de encuentro de su comunidad. No cruce el río ni zonas inundadas.'),
    ('vigenteDesde', 'Desde cuándo vale', UPDATE['sent']),
    ('expira', 'Hasta cuándo vale', EXPIRA),
    ('area', 'Nombre del área (se puede repetir con su polígono)', AREA),
    ('poligono', 'Polígono CAP: lat,lon separados por espacios, el primero igual al último', POLIGONO),
]
wb = Workbook()
ws = wb.active
ws.title = 'Aviso'
ws.append(['Campo', 'Valor', 'Qué poner'])
for c in ws[1]:
    c.font = Font(bold=True, color='FFFFFF'); c.fill = PatternFill('solid', fgColor='14213D')
for campo, ayuda, valor in CAMPOS:
    ws.append([campo, valor, ayuda])
ws.column_dimensions['A'].width = 18; ws.column_dimensions['B'].width = 70; ws.column_dimensions['C'].width = 60
for fila in ws.iter_rows(min_row=2):
    for c in fila: c.alignment = Alignment(wrap_text=True, vertical='top')
wb.save(OUT / '02-actualizacion-roja-el-torno.xlsx')

# ---------- 03: Cancel en JSON ----------
(OUT / '03-cancelacion-el-torno.json').write_text(json.dumps({
    'identifier': CANCEL['id'], 'sender': REMITENTE, 'sent': CANCEL['sent'], 'status': 'Actual', 'msgType': 'Cancel',
    'scope': 'Public', 'note': NOTA, 'references': ref(UPDATE),
    'info': [{
        'language': 'es-BO', 'category': ['Met'], 'event': EVENTO, 'urgency': 'Past', 'severity': 'Minor', 'certainty': 'Observed',
        'senderName': NOMBRE, 'headline': 'Fin de la alerta por crecida del río Piraí en El Torno',
        'description': 'El nivel del río bajó por debajo de la cota de alerta en todo el tramo.',
        'instruction': 'Puede volver a su vivienda con precaución. Revise daños antes de reconectar la energía.',
        'effective': CANCEL['sent'], 'expires': EXPIRA,
        'area': [{'areaDesc': AREA, 'polygon': [POLIGONO]}],
    }],
}, ensure_ascii=False, indent=2), encoding='utf-8')

# ---------- 90: inválido, para mostrar que el sistema lo rechaza ----------
(OUT / '90-invalido-sin-info.xml').write_text(f'''<?xml version="1.0" encoding="UTF-8"?>
<alert xmlns="{NS}">
  <identifier>SENAMHI-SIM-DEF-{SUFIJO}-INVALIDO</identifier>
  <sender>{REMITENTE}</sender>
  <sent>{ALERTA["sent"]}</sent>
  <status>Actual</status>
  <msgType>Alert</msgType>
  <scope>Public</scope>
</alert>
''', encoding='utf-8')

print('Avisos de la defensa generados en', OUT, 'para el', DIA)
