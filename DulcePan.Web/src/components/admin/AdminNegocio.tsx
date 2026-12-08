import { useEffect, useState } from 'react';
import { adminApi } from '../../api/client';
import { EstadoTienda, HorarioDia, Negocio } from '../../types/dulcepan';
import { SetMensaje } from './AdminPanel';

const CAMPOS: { clave: keyof Negocio; titulo: string; ayuda?: string; largo?: boolean; max: number }[] = [
  { clave: 'nombre', titulo: 'Nombre del negocio', max: 60 },
  { clave: 'eslogan', titulo: 'Eslogan', ayuda: 'Sale al pie de la página.', max: 120 },
  { clave: 'descripcion', titulo: 'Descripción', ayuda: 'Sale en la portada, debajo del título.', largo: true, max: 400 },
  { clave: 'telefono', titulo: 'Teléfono', max: 30 },
  { clave: 'whatsApp', titulo: 'WhatsApp', ayuda: 'Solo números, con código de país. Ej.: 18095550100', max: 20 },
  { clave: 'email', titulo: 'Correo', max: 80 },
  { clave: 'instagram', titulo: 'Instagram', ayuda: 'Enlace completo, empieza con https://', max: 200 },
  { clave: 'facebook', titulo: 'Facebook', ayuda: 'Enlace completo, empieza con https://', max: 200 },
  { clave: 'tikTok', titulo: 'TikTok', ayuda: 'Enlace completo, empieza con https://', max: 200 },
];

const DIAS = ['Domingo', 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado'];
const ORDEN = [1, 2, 3, 4, 5, 6, 0]; // lunes primero

const ESTADOS: { id: EstadoTienda; titulo: string; ayuda: string }[] = [
  { id: 'auto', titulo: 'Según el horario', ayuda: 'Abre y cierra sola con las horas de abajo.' },
  { id: 'abierto', titulo: 'Abierta', ayuda: 'Abierta ahora, aunque el horario diga otra cosa.' },
  { id: 'cerrado', titulo: 'Cerrada', ayuda: 'Cerrada ahora (feriado, inventario, imprevisto…).' },
];

export function AdminNegocio({ setMensaje }: { setMensaje: SetMensaje }) {
  const [n, setN] = useState<Negocio | null>(null);
  const [guardando, setGuardando] = useState(false);
  const [cambiandoEstado, setCambiandoEstado] = useState(false);

  useEffect(() => {
    adminApi.negocio().then(setN).catch((err) => setMensaje({ tipo: 'err', texto: err.message }));
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  if (!n) return <div className="card"><p className="muted">Cargando…</p></div>;

  const cambiarDia = (dia: number, cambios: Partial<HorarioDia>) =>
    setN({ ...n, horarioSemanal: n.horarioSemanal.map((d) => (d.dia === dia ? { ...d, ...cambios } : d)) });

  /** Copia el horario del lunes a martes–viernes (lo más común en una panadería). */
  const copiarLunes = () => {
    const lunes = n.horarioSemanal.find((d) => d.dia === 1);
    if (!lunes) return;
    setN({
      ...n,
      horarioSemanal: n.horarioSemanal.map((d) => (d.dia >= 2 && d.dia <= 5 ? { ...d, abierto: lunes.abierto, abre: lunes.abre, cierra: lunes.cierra } : d)),
    });
  };

  const guardar = async (e: React.FormEvent) => {
    e.preventDefault();
    setGuardando(true);
    try {
      setN(await adminApi.guardarNegocio(n));
      setMensaje({ tipo: 'ok', texto: 'Datos del negocio y horario guardados. La tienda y el chat ya los muestran.' });
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    } finally {
      setGuardando(false);
    }
  };

  /** El botón de abrir/cerrar se guarda al instante: es lo que se usa en el día a día. */
  const cambiarEstado = async (estado: EstadoTienda) => {
    if (estado === n.estadoTienda) return;
    setCambiandoEstado(true);
    try {
      const guardado = await adminApi.guardarNegocio({ ...n, estadoTienda: estado });
      setN(guardado);
      setMensaje({
        tipo: 'ok',
        texto:
          estado === 'cerrado'
            ? 'La tienda quedó CERRADA. El cartel de la portada ya dice "Cerrado".'
            : estado === 'abierto'
              ? 'La tienda quedó ABIERTA. El cartel de la portada ya dice "Abierto".'
              : 'La tienda abre y cierra sola según el horario.',
      });
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    } finally {
      setCambiandoEstado(false);
    }
  };

  const porDia = new Map(n.horarioSemanal.map((d) => [d.dia, d]));

  return (
    <form className="card form-negocio" onSubmit={guardar}>
      <h3>Datos del negocio</h3>
      <p className="muted">Se muestran en la tienda web (portada, pie de página y sucursales) y los usa el asistente del chat. Deja vacío lo que no quieras mostrar.</p>

      {/* ---------- Estado de la tienda ---------- */}
      <section className="negocio-bloque" aria-labelledby="titulo-estado">
        <h4 id="titulo-estado">Estado de la tienda ahora</h4>
        <p className="muted">Cambia el cartel de la puerta en la portada de la tienda (Abierto / Cerrado). Se guarda al tocarlo.</p>
        <div className="estado-opciones" role="radiogroup" aria-label="Estado de la tienda">
          {ESTADOS.map((e) => (
            <button
              key={e.id}
              type="button"
              role="radio"
              aria-checked={n.estadoTienda === e.id}
              className={`estado-opcion estado-${e.id} ${n.estadoTienda === e.id ? 'activa' : ''}`}
              onClick={() => cambiarEstado(e.id)}
              disabled={cambiandoEstado}
            >
              <strong>{e.titulo}</strong>
              <span>{e.ayuda}</span>
            </button>
          ))}
        </div>
      </section>

      {/* ---------- Horario de la semana ---------- */}
      <section className="negocio-bloque" aria-labelledby="titulo-horario">
        <div className="negocio-bloque-cabeza">
          <h4 id="titulo-horario">Horario de la semana</h4>
          <button type="button" className="btn-link" onClick={copiarLunes}>Copiar el lunes a martes–viernes</button>
        </div>
        <table className="tabla-horario">
          <thead>
            <tr>
              <th>Día</th>
              <th>Abre ese día</th>
              <th>Hora de apertura</th>
              <th>Hora de cierre</th>
            </tr>
          </thead>
          <tbody>
            {ORDEN.map((num) => {
              const d = porDia.get(num);
              if (!d) return null;
              return (
                <tr key={num} className={d.abierto ? '' : 'dia-cerrado'}>
                  <th scope="row">{DIAS[num]}</th>
                  <td>
                    <span className="dia-switch">
                      <button
                        type="button"
                        className={`interruptor ${d.abierto ? 'on' : ''}`}
                        onClick={() => cambiarDia(num, { abierto: !d.abierto })}
                        aria-label={`${DIAS[num]}: ${d.abierto ? 'abierto' : 'cerrado'}`}
                        aria-pressed={d.abierto}
                      >
                        <span />
                      </button>
                      <span className={d.abierto ? 'badge badge-ok' : 'badge badge-danger'}>{d.abierto ? 'Abierto' : 'Cerrado'}</span>
                    </span>
                  </td>
                  <td>
                    <input type="time" value={d.abre} disabled={!d.abierto} aria-label={`${DIAS[num]}: hora de apertura`}
                      onChange={(e) => cambiarDia(num, { abre: e.target.value })} required={d.abierto} />
                  </td>
                  <td>
                    <input type="time" value={d.cierra} disabled={!d.abierto} aria-label={`${DIAS[num]}: hora de cierre`}
                      onChange={(e) => cambiarDia(num, { cierra: e.target.value })} required={d.abierto} />
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
        {n.horario && <p className="muted ayuda">Así lo lee el asistente del chat: {n.horario}</p>}
      </section>

      {/* ---------- Contacto y redes ---------- */}
      <section className="negocio-bloque" aria-labelledby="titulo-contacto">
        <h4 id="titulo-contacto">Contacto y redes</h4>
        <div className="grid-negocio">
          {CAMPOS.map((c) => (
            <div key={c.clave} className={c.largo ? 'ancho-completo' : ''}>
              <label htmlFor={`negocio-${c.clave}`}>{c.titulo}</label>
              {c.largo ? (
                <textarea id={`negocio-${c.clave}`} rows={3} maxLength={c.max} value={n[c.clave] as string} onChange={(e) => setN({ ...n, [c.clave]: e.target.value })} />
              ) : (
                <input id={`negocio-${c.clave}`} maxLength={c.max} value={n[c.clave] as string} onChange={(e) => setN({ ...n, [c.clave]: e.target.value })} required={c.clave === 'nombre'} />
              )}
              {c.ayuda && <span className="muted ayuda">{c.ayuda}</span>}
            </div>
          ))}
        </div>
      </section>

      <button className="btn" type="submit" disabled={guardando}>{guardando ? 'Guardando…' : 'Guardar datos y horario'}</button>
    </form>
  );
}
