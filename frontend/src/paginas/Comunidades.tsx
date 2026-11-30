import { useEffect, useState } from 'react'
import { api, fecha, puedeEditar, soloFecha, type Canal, type Comunidad, type Contacto, type HistorialContacto, type Rol, type TipoCanal, type Zona } from '../api'
import Mapa, { COLOR_RIESGO } from './Mapa'
import { useConfirmar } from '../components/ui/useConfirmar'
import { Alert } from '../components/ui/Alert'
import { useEnfocarAlAbrir } from '../components/ui/useEnfocarAlAbrir'

const TIPOS: TipoCanal[] = ['Sms', 'WhatsApp', 'Email', 'Radio']
const PROCEDENCIAS = ['Asamblea comunal', 'Padrón municipal', 'Dirigente de la OTB', 'Registro en campaña de prevención', 'Solicitud propia']
const ACCION_CONTACTO: Record<string, string> = { Alta: 'Alta', Modificacion: 'Modificación', Baja: 'Baja' }

interface Destinatarios {
  destinatarios: { contactoId: string; nombre: string; comunidad: string; canales: Canal[] }[]
  excluidos: { contactoId: string; nombre: string; comunidad: string; motivos: string[] }[]
  comunidadesSinCanal: { comunidadId: string; nombre: string; zona: string | null; motivo: string }[]
}

const vacia = { nombre: '', municipio: '', poblacion: '', latitud: '', longitud: '', zonaId: '' }

/** RF-12: comunidades, contactos y canales. */
export default function Comunidades({ roles }: { roles: Rol[] }) {
  const [zonas, setZonas] = useState<Zona[]>([])
  const [comunidades, setComunidades] = useState<Comunidad[]>([])
  const [filtroZona, setFiltroZona] = useState('')
  const { confirmar, dialogo } = useConfirmar()
  const [aviso, setAviso] = useState('')
  const [detalle, setDetalle] = useState<Comunidad | null>(null)
  const [form, setForm] = useState<typeof vacia | null>(null)
  const [error, setError] = useState('')
  const [destinatarios, setDestinatarios] = useState<Destinatarios | null>(null)
  const editar = puedeEditar(roles)
  const { panel, titulo } = useEnfocarAlAbrir<HTMLDivElement>(detalle?.id)

  const verDestinatarios = () => api<Destinatarios>(`/api/destinatarios${filtroZona ? `?zonaIds=${filtroZona}` : ''}`)
    .then(setDestinatarios).catch((e) => setError((e as Error).message))

  const cargar = () => api<Comunidad[]>(`/api/comunidades${filtroZona ? `?zonaId=${filtroZona}` : ''}`).then(setComunidades)
  const abrir = (id: string) => api<Comunidad>(`/api/comunidades/${id}`).then(setDetalle)
  useEffect(() => { api<Zona[]>('/api/zonas').then(setZonas) }, [])
  useEffect(() => { cargar(); setDestinatarios(null) }, [filtroZona])

  async function guardarComunidad(e: React.FormEvent) {
    e.preventDefault(); setError('')
    if (!form) return
    const cuerpo = {
      nombre: form.nombre, municipio: form.municipio || null, zonaId: form.zonaId,
      poblacion: form.poblacion ? Number(form.poblacion) : null,
      latitud: form.latitud ? Number(form.latitud) : null, longitud: form.longitud ? Number(form.longitud) : null,
    }
    try {
      const c = detalle
        ? await api<Comunidad>(`/api/comunidades/${detalle.id}`, { method: 'PUT', json: cuerpo })
        : await api<Comunidad>('/api/comunidades', { method: 'POST', json: cuerpo })
      setForm(null); setDetalle(c); cargar()
    } catch (err) { setError((err as Error).message) }
  }

  async function eliminarComunidad(c: Comunidad) {
    if (!await confirmar({ titulo: `¿Eliminar la comunidad «${c.nombre}»?`, texto: 'Se borran también todos sus contactos y su historial. No se puede deshacer.', etiqueta: 'Eliminar comunidad', peligro: true })) return
    await api(`/api/comunidades/${c.id}`, { method: 'DELETE' }); setDetalle(null); setAviso(`Comunidad «${c.nombre}» eliminada.`); cargar()
  }

  const zonaSel = zonas.filter((z) => !filtroZona || z.id === filtroZona)

  return (
    <section>
      <div className="barra">
        <h2>Comunidades y contactos</h2>
        <div className="acciones">
          <select aria-label="Filtrar por zona" value={filtroZona} onChange={(e) => setFiltroZona(e.target.value)}>
            <option value="">Todas las zonas</option>
            {zonas.map((z) => <option key={z.id} value={z.id}>{z.nombre}</option>)}
          </select>
          <button onClick={verDestinatarios}>Destinatarios disponibles</button>
          {editar && <button className="primario" onClick={() => { setDetalle(null); setForm({ ...vacia, zonaId: filtroZona }) }}>Nueva comunidad</button>}
        </div>
      </div>
      {error && <p className="error" role="status">{error}</p>}
      {aviso && <Alert key={aviso} tone="success" dismissible>{aviso}</Alert>}

      {destinatarios && (
        <div className="tarjeta">
          <div className="barra"><h3>Destinatarios disponibles {filtroZona ? 'en la zona' : 'en todas las zonas'}</h3><button onClick={() => setDestinatarios(null)}>Cerrar</button></div>
          <p className="tenue">Solo reciben alertas los contactos activos, autorizados y con al menos un canal.</p>
          <p><b>{destinatarios.destinatarios.length}</b> contacto(s) habilitado(s) · <b>{destinatarios.excluidos.length}</b> excluido(s) · <b>{destinatarios.comunidadesSinCanal.length}</b> comunidad(es) sin canal</p>
          {destinatarios.comunidadesSinCanal.length > 0 && (
            <p className="error" role="status">Sin canal: {destinatarios.comunidadesSinCanal.map((c) => `${c.nombre} (${c.motivo})`).join(' · ')}</p>
          )}
          {destinatarios.excluidos.length > 0 && (
            <p className="tenue">Excluidos: {destinatarios.excluidos.map((x) => `${x.nombre}, ${x.comunidad}: ${x.motivos.join(', ')}`).join(' · ')}</p>
          )}
        </div>
      )}

      <div className="dos-columnas">
        <div>
          {form && <p className="tenue">Toca el mapa en el lugar de la comunidad: la latitud y la longitud se llenan solas y queda marcado con un pin.</p>}
          <Mapa alto={300}
            capas={zonaSel.map((z) => ({ clave: z.id, geometria: z.geometria, color: COLOR_RIESGO[z.nivelRiesgo], etiqueta: z.nombre }))}
            puntos={comunidades.filter((c) => c.latitud != null).map((c) => ({ clave: c.id, lat: c.latitud!, lon: c.longitud!, etiqueta: c.nombre }))}
            alClicMapa={form ? (lat, lon) => setForm({ ...form, latitud: String(lat), longitud: String(lon) }) : undefined}
            seleccion={form
              ? (form.latitud && form.longitud ? { lat: Number(form.latitud), lon: Number(form.longitud) } : null)
              : (detalle?.latitud != null && detalle.longitud != null ? { lat: detalle.latitud, lon: detalle.longitud } : null)} />
          <div className="table-scroll"><table>
            <thead><tr><th>Comunidad</th><th>Zona</th><th>Población</th><th>Contactos habilitados</th></tr></thead>
            <tbody>
              {comunidades.map((c) => (
                <tr key={c.id} className="clicable" onClick={() => { setForm(null); abrir(c.id) }}>
                  <td><button className="row-link" onClick={(e) => { e.stopPropagation(); setForm(null); abrir(c.id) }}>{c.nombre}</button></td><td>{c.zona}</td><td>{c.poblacion ?? '—'}</td>
                  <td>{c.contactosHabilitados} de {c.totalContactos}{c.sinCanal && <span className="etiqueta" style={{ background: '#c62828', marginLeft: 6 }}>sin canal</span>}</td>
                </tr>
              ))}
              {comunidades.length === 0 && <tr><td colSpan={4} className="tenue">No hay comunidades.</td></tr>}
            </tbody>
          </table></div>
        </div>

        <div ref={panel}>
          {form && (
            <form className="tarjeta" onSubmit={guardarComunidad}>
              <h3>{detalle ? `Editar ${detalle.nombre}` : 'Nueva comunidad'}</h3>
              <label>Nombre<input required value={form.nombre} onChange={(e) => setForm({ ...form, nombre: e.target.value })} /></label>
              <label>Zona
                <select required value={form.zonaId} onChange={(e) => setForm({ ...form, zonaId: e.target.value })}>
                  <option value="">Elige una zona…</option>
                  {zonas.map((z) => <option key={z.id} value={z.id}>{z.nombre}</option>)}
                </select>
              </label>
              <label>Municipio<input value={form.municipio} onChange={(e) => setForm({ ...form, municipio: e.target.value })} /></label>
              <label>Población<input type="number" min={0} value={form.poblacion} onChange={(e) => setForm({ ...form, poblacion: e.target.value })} /></label>
              <div className="fila">
                <label>Latitud<input type="number" step="any" value={form.latitud} onChange={(e) => setForm({ ...form, latitud: e.target.value })} /></label>
                <label>Longitud<input type="number" step="any" value={form.longitud} onChange={(e) => setForm({ ...form, longitud: e.target.value })} /></label>
              </div>
              <p className="tenue">{form.latitud && form.longitud ? 'Ubicación marcada en el mapa con el pin rojo. Puedes tocar otro punto para cambiarla.' : 'Toca el mapa para marcar la ubicación (o escríbela a mano).'}</p>
              <div className="acciones">
                <button className="primario">Guardar</button>
                <button type="button" onClick={() => setForm(null)}>Cancelar</button>
              </div>
            </form>
          )}
          {!form && detalle && (
            <div className="tarjeta">
              <h3 ref={titulo} tabIndex={-1}>{detalle.nombre}</h3>
              <p className="tenue">{detalle.zona} · {detalle.municipio ?? 'sin municipio'} · {detalle.poblacion ?? '?'} habitantes</p>
              {editar && (
                <div className="acciones">
                  <button onClick={() => setForm({
                    nombre: detalle.nombre, municipio: detalle.municipio ?? '', poblacion: detalle.poblacion?.toString() ?? '',
                    latitud: detalle.latitud?.toString() ?? '', longitud: detalle.longitud?.toString() ?? '', zonaId: detalle.zonaId,
                  })}>Editar</button>
                  <button className="peligro" onClick={() => eliminarComunidad(detalle)}>Eliminar</button>
                </div>
              )}
              {detalle.sinCanal && <p className="error" role="status">Esta comunidad no tiene ningún contacto activo, autorizado y con canal: no recibirá alertas.</p>}
              <CanalesComunidad comunidadId={detalle.id} editar={editar} />
              <h4>Contactos</h4>
              {(detalle.contactos ?? []).map((ct) => (
                <EditorContacto key={ct.id} contacto={ct} editar={editar} alCambiar={(m) => { abrir(detalle.id); if (m) setAviso(m) }} />
              ))}
              {editar && <EditorContacto comunidadId={detalle.id} editar alCambiar={() => { abrir(detalle.id); cargar() }} />}
            </div>
          )}
          {!form && !detalle && <p className="tenue">Elige una comunidad para ver sus contactos.</p>}
        </div>
      </div>
      {dialogo}
    </section>
  )
}

function EditorContacto({ contacto, comunidadId, editar, alCambiar }: {
  contacto?: Contacto; comunidadId?: string; editar: boolean; alCambiar: (mensaje?: string) => void
}) {
  const [abierto, setAbierto] = useState(false)
  const [nombre, setNombre] = useState(contacto?.nombre ?? '')
  const [cargo, setCargo] = useState(contacto?.cargo ?? '')
  const [activo, setActivo] = useState(contacto?.activo ?? true)
  const [procedencia, setProcedencia] = useState(contacto?.procedencia ?? '')
  const [autorizado, setAutorizado] = useState(contacto?.autorizado ?? false)
  const [referencia, setReferencia] = useState(contacto?.referenciaAutorizacion ?? '')
  const [fechaAut, setFechaAut] = useState(contacto?.fechaAutorizacion ?? '')
  const [historial, setHistorial] = useState<HistorialContacto[] | null>(null)
  const [canales, setCanales] = useState<Canal[]>(contacto?.canales ?? [{ tipo: 'Sms', destino: '+591', preferido: true }])
  const [error, setError] = useState('')
  const { confirmar, dialogo } = useConfirmar()

  async function guardar() {
    setError('')
    const cuerpo = {
      nombre, cargo: cargo || null, activo, canales, procedencia, autorizado,
      referenciaAutorizacion: referencia || null, fechaAutorizacion: fechaAut || null,
    }
    try {
      if (contacto) await api(`/api/contactos/${contacto.id}`, { method: 'PUT', json: cuerpo })
      else await api(`/api/comunidades/${comunidadId}/contactos`, { method: 'POST', json: cuerpo })
      setAbierto(false)
      if (!contacto) {
        setNombre(''); setCargo(''); setProcedencia(''); setAutorizado(false); setReferencia(''); setFechaAut('')
        setCanales([{ tipo: 'Sms', destino: '+591', preferido: true }])
      }
      alCambiar()
    } catch (e) { setError((e as Error).message) }
  }

  async function eliminar() {
    if (contacto && await confirmar({ titulo: `¿Eliminar a ${contacto.nombre}?`, texto: 'Se borra el contacto y sus canales. No se puede deshacer.', etiqueta: 'Eliminar contacto', peligro: true })) { await api(`/api/contactos/${contacto.id}`, { method: 'DELETE' }); alCambiar(`Contacto «${contacto.nombre}» eliminado.`) }
  }

  async function verHistorial() {
    if (!contacto) return
    if (historial) { setHistorial(null); return }
    try { setHistorial(await api<HistorialContacto[]>(`/api/contactos/${contacto.id}/historial`)) }
    catch (e) { setError((e as Error).message) }
  }

  if (!abierto) {
    return contacto ? (
      <div className="contacto">
        <div className="contacto-datos">
          <div className="contacto-cabecera">
            <b>{contacto.nombre}</b>{contacto.cargo && <span className="tenue">{contacto.cargo}</span>}
            {contacto.habilitado
              ? <span className="etiqueta" style={{ background: '#2e7d32' }}>Recibe alertas</span>
              : <span className="etiqueta gris" title="No está entre los destinatarios disponibles">Excluido: {contacto.motivosNoHabilitado.join(', ')}</span>}
          </div>
          <dl className="contacto-lista">
            <dt>Canales</dt><dd>{contacto.canales.map((c) => `${c.tipo}: ${c.destino}${c.preferido ? ' (preferido)' : ''}`).join(' · ')}</dd>
            <dt>Procedencia</dt><dd>{contacto.procedencia}</dd>
            <dt>Autorización</dt><dd>{contacto.autorizado
              ? `Autorizó (${contacto.referenciaAutorizacion}${contacto.fechaAutorizacion ? `, ${soloFecha(contacto.fechaAutorizacion)}` : ''})`
              : 'Sin autorización'}</dd>
          </dl>
          {historial && (
            <ul className="tenue">
              {historial.length === 0 && <li>Sin cambios registrados desde que existe el historial.</li>}
              {historial.map((h) => <li key={h.id}>{fecha(h.fecha)} · {ACCION_CONTACTO[h.accion]} por {h.usuario ?? '?'}{h.cambios ? `: ${h.cambios}` : ''}</li>)}
            </ul>
          )}
          {error && <p className="error" role="status">{error}</p>}
        </div>
        <div className="acciones">
          <button onClick={verHistorial}>{historial ? 'Ocultar historial' : 'Historial'}</button>
          {editar && <><button onClick={() => setAbierto(true)}>Editar</button><button className="peligro" onClick={eliminar}>Eliminar</button></>}
        </div>
      </div>
    ) : <button onClick={() => setAbierto(true)}>+ Agregar contacto</button>
  }

  const cambiarCanal = (i: number, c: Partial<Canal>) =>
    setCanales(canales.map((x, j) => (j === i ? { ...x, ...c } : c.preferido ? { ...x, preferido: false } : x)))

  return (
    <div className="tarjeta interior">
      <div className="fila">
        <label>Nombre<input value={nombre} onChange={(e) => setNombre(e.target.value)} /></label>
        <label>Cargo<input value={cargo} onChange={(e) => setCargo(e.target.value)} placeholder="Presidente OTB" /></label>
      </div>
      <label>Procedencia del dato<input list="procedencias" required maxLength={150} value={procedencia}
        onChange={(e) => setProcedencia(e.target.value)} placeholder="De dónde se obtuvo el contacto" /></label>
      <datalist id="procedencias">{PROCEDENCIAS.map((p) => <option key={p} value={p} />)}</datalist>
      <div className="fila">
        <label className="check"><input type="checkbox" checked={activo} onChange={(e) => setActivo(e.target.checked)} /> Activo</label>
        <label className="check"><input type="checkbox" checked={autorizado} onChange={(e) => setAutorizado(e.target.checked)} /> Autorizó recibir alertas</label>
      </div>
      {autorizado && (
        <div className="fila">
          <label>Referencia de la autorización<input required maxLength={200} value={referencia} onChange={(e) => setReferencia(e.target.value)} placeholder="Acta de asamblea 14/2026" /></label>
          <label>Fecha de autorización<input type="date" max={new Date().toISOString().slice(0, 10)} value={fechaAut} onChange={(e) => setFechaAut(e.target.value)} /></label>
        </div>
      )}
      {(!activo || !autorizado) && <p className="tenue">Este contacto no estará entre los destinatarios hasta que esté activo y autorizado.</p>}
      <b>Canales</b>
      {canales.map((c, i) => (
        <div className="fila" key={i}>
          <select aria-label={`Tipo del canal ${i + 1}`} value={c.tipo} onChange={(e) => cambiarCanal(i, { tipo: e.target.value as TipoCanal })}>
            {TIPOS.map((t) => <option key={t}>{t}</option>)}
          </select>
          <input aria-label={`Destino del canal ${i + 1}`} value={c.destino} onChange={(e) => cambiarCanal(i, { destino: e.target.value })}
            placeholder={c.tipo === 'Email' ? 'correo@ejemplo.com' : c.tipo === 'Radio' ? 'Emisora / frecuencia' : '+59171234567'} />
          <label className="check"><input type="radio" checked={c.preferido} onChange={() => cambiarCanal(i, { preferido: true })} /> preferido</label>
          <button aria-label={`Quitar canal ${i + 1}`} title="Quitar canal" onClick={() => setCanales(canales.filter((_, j) => j !== i))}>×</button>
        </div>
      ))}
      <button onClick={() => setCanales([...canales, { tipo: 'Email', destino: '', preferido: false }])}>+ Canal</button>
      {error && <p className="error" role="status">{error}</p>}
      <div className="acciones">
        <button className="primario" onClick={guardar}>Guardar contacto</button>
        <button onClick={() => setAbierto(false)}>Cancelar</button>
      </div>
      {dialogo}
    </div>
  )
}

type TipoCanalComunidad = 'Altavoz' | 'Radio' | 'RedesSociales'
interface CanalComunidadDto { tipo: TipoCanalComunidad; descripcion: string | null; responsable: string; contactoResponsable: string | null; acordado: boolean }
const NOMBRE_CANAL_COMUNIDAD: Record<TipoCanalComunidad, string> = { Altavoz: 'Altavoz', Radio: 'Radio', RedesSociales: 'Redes sociales' }

/** RF-12: canales con los que cuenta la comunidad (altavoz, radio, redes) y quién es el responsable de cada uno. */
function CanalesComunidad({ comunidadId, editar }: { comunidadId: string; editar: boolean }) {
  const [canales, setCanales] = useState<CanalComunidadDto[]>([])
  const [editando, setEditando] = useState(false)
  const [error, setError] = useState('')
  useEffect(() => {
    setEditando(false)
    api<CanalComunidadDto[]>(`/api/comunidades/${comunidadId}/canales`).then(setCanales).catch(() => setCanales([]))
  }, [comunidadId])
  const cambiar = (i: number, cambio: Partial<CanalComunidadDto>) => setCanales(canales.map((c, j) => (j === i ? { ...c, ...cambio } : c)))
  async function guardar() {
    setError('')
    try {
      setCanales(await api<CanalComunidadDto[]>(`/api/comunidades/${comunidadId}/canales`, { method: 'PUT', json: canales }))
      setEditando(false)
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo guardar.') }
  }
  return <section>
    <h4>Canales de la comunidad</h4>
    {!editando && (canales.length === 0
      ? <p className="tenue">Sin canales registrados (altavoz, radio o redes) ni responsables.</p>
      : <ul>{canales.map((c, i) => <li key={i}><b>{NOMBRE_CANAL_COMUNIDAD[c.tipo]}</b>{c.descripcion ? ` (${c.descripcion})` : ''}: {c.responsable}
        {c.contactoResponsable ? `, ${c.contactoResponsable}` : ''}{c.acordado ? ' · acordado' : ' · sin acuerdo'}</li>)}</ul>)}
    {editando && <div className="tarjeta interior">
      {canales.map((c, i) => <div key={i} className="fila">
        <label>Canal<select value={c.tipo} onChange={(e) => cambiar(i, { tipo: e.target.value as TipoCanalComunidad })}>
          {(Object.keys(NOMBRE_CANAL_COMUNIDAD) as TipoCanalComunidad[]).map((t) => <option key={t} value={t}>{NOMBRE_CANAL_COMUNIDAD[t]}</option>)}
        </select></label>
        <label>Descripción<input value={c.descripcion ?? ''} placeholder="Ej.: altavoz de la plaza" onChange={(e) => cambiar(i, { descripcion: e.target.value })} /></label>
        <label>Responsable<input required value={c.responsable} onChange={(e) => cambiar(i, { responsable: e.target.value })} /></label>
        <label>Contacto<input value={c.contactoResponsable ?? ''} placeholder="Teléfono u otro" onChange={(e) => cambiar(i, { contactoResponsable: e.target.value })} /></label>
        <label className="check"><input type="checkbox" checked={c.acordado} onChange={(e) => cambiar(i, { acordado: e.target.checked })} />Acordado</label>
        <button type="button" className="peligro" onClick={() => setCanales(canales.filter((_, j) => j !== i))}>Quitar</button>
      </div>)}
      <button type="button" onClick={() => setCanales([...canales, { tipo: 'Altavoz', descripcion: null, responsable: '', contactoResponsable: null, acordado: false }])}>Agregar canal</button>
      {error && <p className="error" role="status">{error}</p>}
      <div className="acciones"><button className="primario" onClick={guardar}>Guardar canales</button><button type="button" onClick={() => setEditando(false)}>Cancelar</button></div>
    </div>}
    {editar && !editando && <button onClick={() => setEditando(true)}>Editar canales</button>}
  </section>
}
