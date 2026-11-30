import { useCallback, useEffect, useState } from 'react'
import { CheckCircle2, Download, RefreshCw, XCircle } from 'lucide-react'
import {
  api, descargarTexto, fecha, puedeEditar, type InformeDisponibilidad,
  type CanalDifusion, type ConteoEstados, type EstadoTrabajo, type Rol, type SeguimientoDetalle, type SeguimientoResumen, type TareaVista,
} from '../api'
import { Alert } from '../components/ui/Alert'

/** RF-08 pide que el panel se actualice en menos de 1 minuto: se vuelve a pedir cada 10 s. */
const REFRESCO_MS = 10_000

const NOMBRE_CANAL: Record<CanalDifusion, string> = {
  Sms: 'SMS', Radio: 'Radio', Altavoz: 'Altavoz', RedesSociales: 'Redes sociales', WhatsApp: 'WhatsApp', Email: 'Email',
}
const NOMBRE_ESTADO: Record<EstadoTrabajo, string> = {
  Pendiente: 'Pendiente', Enviado: 'Enviado', Fallido: 'Fallido', Bloqueado: 'Bloqueado', Confirmada: 'Realizada', NoRealizada: 'No realizada',
  Cancelado: 'Cancelado',
}

function Estado({ estado }: { estado: EstadoTrabajo | null }) {
  if (!estado) return <span className="tenue">—</span>
  return <span className={`estado-trabajo estado-trabajo-${estado}`}>{NOMBRE_ESTADO[estado]}</span>
}

/** Resumen de un conteo en palabras, sin depender del color. */
function TextoConteo({ c, tareas }: { c: ConteoEstados; tareas?: boolean }) {
  if (c.total === 0) return <span className="tenue">ninguno</span>
  const partes = tareas
    ? [`${c.confirmadas} realizadas`, c.noRealizadas ? `${c.noRealizadas} no realizadas` : '', c.cancelados ? `${c.cancelados} canceladas` : '', c.pendientes ? `${c.pendientes} pendientes` : '']
    : [`${c.enviados} enviados`, c.fallidos ? `${c.fallidos} fallidos` : '', c.bloqueados ? `${c.bloqueados} bloqueados` : '', c.cancelados ? `${c.cancelados} cancelados` : '', c.pendientes ? `${c.pendientes} pendientes` : '']
  return <span>{partes.filter(Boolean).join(' · ')} <span className="tenue">de {c.total}</span></span>
}

function Barra({ avance }: { avance: number }) {
  return <div className="avance" role="progressbar" aria-valuemin={0} aria-valuemax={100} aria-valuenow={avance} aria-label={`Avance ${avance} %`}>
    <span style={{ width: `${avance}%` }} /><b>{avance} %</b>
  </div>
}

/** RF-08: seguimiento de la difusión por comunidad y canal. Se actualiza solo. */
export default function Seguimiento({ roles }: { roles: Rol[] }) {
  const [lista, setLista] = useState<SeguimientoResumen[]>([])
  const [elegida, setElegida] = useState<string | null>(null)
  const [detalle, setDetalle] = useState<SeguimientoDetalle | null>(null)
  const [error, setError] = useState('')
  const [cargando, setCargando] = useState(true)

  const cargar = useCallback(async () => {
    try {
      const l = await api<SeguimientoResumen[]>('/api/difusion/seguimiento')
      setLista(l)
      const id = elegida ?? l[0]?.versionId ?? null
      if (id !== elegida) setElegida(id)
      setDetalle(id ? await api<SeguimientoDetalle>(`/api/difusion/seguimiento/${id}`) : null)
      setError('')
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo cargar el seguimiento.') }
    finally { setCargando(false) }
  }, [elegida])

  useEffect(() => {
    cargar()
    const t = window.setInterval(cargar, REFRESCO_MS)
    return () => window.clearInterval(t)
  }, [cargar])

  return <section>
    <div className="barra">
      <div><h2>Seguimiento de la difusión</h2>
        <p className="tenue">Qué salió, a qué comunidades y por qué canal. Se actualiza solo cada 10 segundos.</p></div>
      <button className="icon-button" onClick={cargar} aria-label="Actualizar ahora" title="Actualizar ahora"><RefreshCw size={17} /></button>
    </div>
    {error && <Alert tone="danger">{error}</Alert>}
    <Disponibilidad />
    {!cargando && lista.length === 0 && !error && <Alert tone="info">Todavía no se difundió ningún mensaje. Cuando un aprobador difunda una versión, su avance aparece aquí.</Alert>}

    {lista.length > 0 && <div className="table-scroll"><table>
      <thead><tr><th>Mensaje</th><th>Difundido</th><th>SMS</th><th>WhatsApp y email</th><th>Tareas</th><th>Avance</th></tr></thead>
      <tbody>{lista.map(r => <tr key={r.versionId} aria-selected={r.versionId === elegida}>
        <td><button className="row-link" onClick={() => setElegida(r.versionId)}>
          {r.tipo} v{r.numero}: {r.titular}{r.esPrueba ? ' (prueba)' : ''}</button></td>
        <td>{fecha(r.difundidaEn)}</td>
        <td><TextoConteo c={r.sms} /></td>
        <td>{r.whatsApp?.total ? <>WhatsApp: <TextoConteo c={r.whatsApp} /></> : null}{r.whatsApp?.total && r.email?.total ? <br /> : null}{r.email?.total ? <>Email: <TextoConteo c={r.email} /></> : null}{!r.whatsApp?.total && !r.email?.total && <span className="tenue">ninguno</span>}</td>
        <td><TextoConteo c={r.tareas} tareas /></td>
        <td><Barra avance={r.avance} />{r.completo && <span className="tenue"> completo</span>}</td>
      </tr>)}</tbody>
    </table></div>}

    {detalle && <Detalle d={detalle} editar={puedeEditar(roles)} alCambiar={cargar} />}
  </section>
}

function Detalle({ d, editar, alCambiar }: { d: SeguimientoDetalle; editar: boolean; alCambiar: () => void }) {
  const r = d.resumen
  async function descargarCap() {
    const xml = await api<string>(`/api/difusion/${r.versionId}/cap`)
    descargarTexto(xml, 'application/xml', `${d.cap?.identificador ?? 'cap'}.xml`)
  }
  return <div className="tarjeta interior seguimiento">
    <div className="barra"><div><h3>{r.tipo} v{r.numero}: {r.titular}</h3>
      <p className="tenue">Difundido {fecha(r.difundidaEn)} · actualizado {fecha(d.actualizadoEn)}</p></div>
      <Barra avance={r.avance} /></div>

    <dl className="datos-seguimiento">
      <div><dt>CAP emitido</dt><dd>{d.cap
        ? <>{d.cap.identificador} ({d.cap.valido ? 'válido CAP 1.2' : 'no válido'}) <button className="row-link" onClick={descargarCap}><Download size={14} aria-hidden="true" />XML</button>
          <br /><small className="tenue">SHA-256 {d.cap.sha256.slice(0, 16)}…</small></>
        : '—'}</dd></div>
      <div><dt>Web pública</dt><dd>{d.publicadaWebEn ? `Publicado ${fecha(d.publicadaWebEn)}` : 'No publicado'}</dd></div>
      <div><dt>SMS</dt><dd><TextoConteo c={r.sms} /></dd></div>
      <div><dt>WhatsApp (grupos)</dt><dd>{r.whatsApp ? <TextoConteo c={r.whatsApp} /> : <span className="tenue">ninguno</span>}</dd></div>
      <div><dt>Email</dt><dd>{r.email ? <TextoConteo c={r.email} /> : <span className="tenue">ninguno</span>}</dd></div>
      <div><dt>Preparación del despacho (RNF-02)</dt><dd>{d.preparacionSegundos === null ? '—'
        : `${d.preparacionSegundos} s${d.preparacionDentroDeMeta ? ', dentro de la meta de 5 minutos' : ', fuera de la meta de 5 minutos'}`}
        <br /><small className="tenue">Desde que se emite el CAP hasta que todos los envíos y tareas quedan creados. No incluye la entrega.</small></dd></div>
      <div><dt>Entrega de los SMS</dt><dd>{d.dentroDeMeta === null
        ? (r.sms.total === 0 ? 'Sin SMS' : 'En curso')
        : `${d.dentroDeMeta ? 'En menos de 5 minutos' : 'Pasó los 5 minutos'}: el último terminó ${fecha(d.smsTerminadosEn)}`}</dd></div>
    </dl>

    <h4>Por comunidad</h4>
    {d.comunidades.length === 0 ? <p className="tenue">Ninguna comunidad recibió SMS ni tareas de altavoz.</p>
      : <div className="table-scroll"><table>
        <thead><tr><th>Comunidad</th><th>Municipio</th><th>SMS</th><th>Altavoz</th></tr></thead>
        <tbody>{d.comunidades.map(c => <tr key={c.comunidadId ?? c.comunidad}>
          <td>{c.comunidad}</td><td>{c.municipio ?? '—'}</td><td><TextoConteo c={c.sms} /></td><td><Estado estado={c.altavoz} /></td>
        </tr>)}</tbody></table></div>}

    <h4>Tareas manuales</h4>
    <Tareas tareas={d.tareas} editar={editar} alCambiar={alCambiar} />

    {d.envios.length > 0 && <>
      <h4>Envíos automáticos</h4>
      <div className="table-scroll"><table>
        <thead><tr><th>Canal</th><th>Comunidad</th><th>Destino</th><th>Estado</th><th>Intentos</th><th>Detalle</th></tr></thead>
        <tbody>{d.envios.map(e => <tr key={e.id}>
          <td>{NOMBRE_CANAL[e.canal]}</td><td>{e.comunidad ?? '—'}</td><td>{e.destino}</td><td><Estado estado={e.estado} /></td><td>{e.intentos}</td>
          <td>{e.estado === 'Pendiente' && e.proximoIntento ? `Próximo intento ${fecha(e.proximoIntento)}` : e.estado === 'Cancelado' ? e.resultado ?? '' : e.ultimoError ?? e.codigoProveedor ?? ''}</td>
        </tr>)}</tbody></table></div>
    </>}
  </div>
}

function AudioRadio({ id }: { id: string }) {
  const [audio, setAudio] = useState<Blob | null>(null)
  const [url, setUrl] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [error, setError] = useState('')
  useEffect(() => {
    if (!audio) return
    const enlace = URL.createObjectURL(audio)
    setUrl(enlace)
    return () => URL.revokeObjectURL(enlace)
  }, [audio])

  async function generar() {
    setOcupado(true)
    setError('')
    try { setAudio(await api<Blob>(`/api/difusion/tareas/${id}/audio`, { method: 'POST' })) }
    catch (e) { setError(e instanceof Error ? e.message : 'No se pudo generar el audio.') }
    finally { setOcupado(false) }
  }
  return <div>
    {url ? <div className="acciones">
      <audio controls src={url} aria-label="Audio del aviso para radio" />
      <a href={url} download={`radio-${id}.mp3`}>Descargar MP3</a>
    </div> : <button disabled={ocupado} onClick={generar}>{ocupado ? 'Generando audio…' : 'Generar audio de radio'}</button>}
    {error && <Alert tone="danger">{error}</Alert>}
  </div>
}

function Tareas({ tareas, editar, alCambiar }: { tareas: TareaVista[]; editar: boolean; alCambiar: () => void }) {
  const [abierta, setAbierta] = useState<{ id: string; modo: 'confirmar' | 'no-realizada' } | null>(null)
  const [texto, setTexto] = useState('')
  const [error, setError] = useState('')
  async function cerrar(e: { preventDefault: () => void }) {
    e.preventDefault()
    if (!abierta) return
    try {
      await api(`/api/difusion/tareas/${abierta.id}/${abierta.modo}`, { method: 'POST', json: { observacion: texto || null } })
      setAbierta(null); setTexto(''); setError(''); alCambiar()
    } catch (err) { setError(err instanceof Error ? err.message : 'No se pudo guardar.') }
  }
  if (tareas.length === 0) return <p className="tenue">No hay tareas manuales.</p>
  return <ul className="lista-tareas">{tareas.map(t => <li key={t.id}>
    <div className="barra">
      <div><b>{NOMBRE_CANAL[t.canal]}{t.comunidad ? ` · ${t.comunidad}` : ''}</b> <Estado estado={t.estado} />
        {t.confirmadoPor && <small className="tenue"> por {t.confirmadoPor}, {fecha(t.resultadoEn)}</small>}
        {t.responsable && <div><small>Responsable en la comunidad: {t.responsable}</small></div>}</div>
      {editar && t.estado === 'Pendiente' && <div className="acciones">
        <button className="primario" onClick={() => { setAbierta({ id: t.id, modo: 'confirmar' }); setTexto('') }}><CheckCircle2 size={16} aria-hidden="true" />Realizada</button>
        <button onClick={() => { setAbierta({ id: t.id, modo: 'no-realizada' }); setTexto('') }}><XCircle size={16} aria-hidden="true" />No se pudo</button>
      </div>}
    </div>
    <p className="texto-tarea">{t.textoLegible}</p>
    {editar && t.canal === 'Radio' && t.estado === 'Pendiente' && <AudioRadio id={t.id} />}
    {t.observacion && <p className="tenue">Observación: {t.observacion}</p>}
    <Evidencias tarea={t} editar={editar && t.estado !== 'Cancelado'} alCambiar={alCambiar} />
    {t.estado === 'Cancelado' && t.resultado && <p className="tenue">{t.resultado}</p>}
    {abierta?.id === t.id && <form onSubmit={cerrar} className="tarjeta interior">
      <label>{abierta.modo === 'confirmar' ? 'Observación (opcional)' : 'Motivo (obligatorio)'}
        <input value={texto} onChange={e => setTexto(e.target.value)} required={abierta.modo === 'no-realizada'} maxLength={500} autoFocus /></label>
      {error && <Alert tone="danger">{error}</Alert>}
      <div className="acciones"><button className="primario">Guardar</button><button type="button" onClick={() => setAbierta(null)}>Cancelar</button></div>
    </form>}
  </li>)}</ul>
}

/** RF-08: archivos que respaldan la tarea (foto, captura, audio o PDF, hasta 5 MB). */
function Evidencias({ tarea, editar, alCambiar }: { tarea: TareaVista; editar: boolean; alCambiar: () => void }) {
  const [subiendo, setSubiendo] = useState(false)
  const [error, setError] = useState('')
  const lista = tarea.evidencias ?? []
  async function subir(archivo: File | undefined) {
    if (!archivo) return
    setSubiendo(true); setError('')
    const datos = new FormData()
    datos.append('archivo', archivo)
    try { await api(`/api/difusion/tareas/${tarea.id}/evidencias`, { method: 'POST', body: datos }); alCambiar() }
    catch (e) { setError(e instanceof Error ? e.message : 'No se pudo subir la evidencia.') }
    finally { setSubiendo(false) }
  }
  async function abrir(id: string, nombre: string) {
    const blob = await api<Blob>(`/api/difusion/evidencias/${id}`)
    const url = URL.createObjectURL(blob)
    Object.assign(document.createElement('a'), { href: url, download: nombre }).click()
    URL.revokeObjectURL(url)
  }
  if (!editar && lista.length === 0) return null
  return <div className="evidencias">
    {lista.length > 0 && <p><b>Evidencias:</b> {lista.map((e, i) => <span key={e.id}>{i > 0 && ' · '}
      <button className="row-link" onClick={() => abrir(e.id, e.nombreArchivo)}>{e.nombreArchivo}</button>
      <small className="tenue"> ({Math.max(1, Math.round(e.tamano / 1024))} KB)</small></span>)}</p>}
    {editar && <label className="tenue">{subiendo ? 'Subiendo…' : 'Agregar evidencia (foto, captura, audio o PDF, hasta 5 MB)'}
      <input type="file" accept="image/jpeg,image/png,image/webp,application/pdf,audio/mpeg,audio/mp4,audio/ogg" disabled={subiendo}
        onChange={(e) => { subir(e.target.files?.[0]); e.target.value = '' }} /></label>}
    {error && <Alert tone="danger">{error}</Alert>}
  </div>
}

/** RNF-01: disponibilidad medida en los últimos 30 días y los periodos sin servicio. */
function Disponibilidad() {
  const [informe, setInforme] = useState<InformeDisponibilidad | null>(null)
  useEffect(() => { api<InformeDisponibilidad>('/api/disponibilidad?dias=30').then(setInforme).catch(() => setInforme(null)) }, [])
  if (!informe) return null
  return <details className="tarjeta interior">
    <summary>Disponibilidad del sistema (RNF-01): <b>{informe.porcentaje} %</b> en las últimas {informe.horasMedidas} horas medidas
      {informe.periodos.length > 0 ? `, ${informe.periodos.length} periodo(s) sin servicio` : ', sin cortes'}</summary>
    {informe.periodos.length === 0 ? <p className="tenue">No se registraron periodos sin servicio.</p>
      : <ul>{informe.periodos.map((p) => <li key={p.inicio}>{fecha(p.inicio)} a {fecha(p.fin)} ({p.minutos} min): {p.motivo}</li>)}</ul>}
  </details>
}
