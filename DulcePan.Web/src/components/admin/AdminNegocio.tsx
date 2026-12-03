import { useEffect, useState } from 'react';
import { adminApi } from '../../api/client';
import { Negocio } from '../../types/dulcepan';
import { SetMensaje } from './AdminPanel';

const CAMPOS: { clave: keyof Negocio; titulo: string; ayuda?: string; largo?: boolean; max: number }[] = [
  { clave: 'nombre', titulo: 'Nombre del negocio', max: 60 },
  { clave: 'eslogan', titulo: 'Eslogan', ayuda: 'Sale al pie de la página.', max: 120 },
  { clave: 'descripcion', titulo: 'Descripción', ayuda: 'Sale en la portada, debajo del título.', largo: true, max: 400 },
  { clave: 'horario', titulo: 'Horario', max: 200 },
  { clave: 'telefono', titulo: 'Teléfono', max: 30 },
  { clave: 'whatsApp', titulo: 'WhatsApp', ayuda: 'Solo números, con código de país. Ej.: 18095550100', max: 20 },
  { clave: 'email', titulo: 'Correo', max: 80 },
  { clave: 'instagram', titulo: 'Instagram', ayuda: 'Enlace completo, empieza con https://', max: 200 },
  { clave: 'facebook', titulo: 'Facebook', ayuda: 'Enlace completo, empieza con https://', max: 200 },
  { clave: 'tikTok', titulo: 'TikTok', ayuda: 'Enlace completo, empieza con https://', max: 200 },
];

export function AdminNegocio({ setMensaje }: { setMensaje: SetMensaje }) {
  const [n, setN] = useState<Negocio | null>(null);
  const [guardando, setGuardando] = useState(false);

  useEffect(() => {
    adminApi.negocio().then(setN).catch((err) => setMensaje({ tipo: 'err', texto: err.message }));
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  if (!n) return <div className="card"><p className="muted">Cargando…</p></div>;

  const guardar = async (e: React.FormEvent) => {
    e.preventDefault();
    setGuardando(true);
    try {
      setN(await adminApi.guardarNegocio(n));
      setMensaje({ tipo: 'ok', texto: 'Datos del negocio guardados. El asistente del chat también los usa.' });
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    } finally {
      setGuardando(false);
    }
  };

  return (
    <form className="card form-negocio" onSubmit={guardar}>
      <h3>Datos del negocio</h3>
      <p className="muted">Se muestran en la tienda web (portada, pie de página y sucursales) y los usa el asistente del chat. Deja vacío lo que no quieras mostrar.</p>
      <div className="grid-negocio">
        {CAMPOS.map((c) => (
          <div key={c.clave} className={c.largo ? 'ancho-completo' : ''}>
            <label>{c.titulo}</label>
            {c.largo ? (
              <textarea rows={3} maxLength={c.max} value={n[c.clave]} onChange={(e) => setN({ ...n, [c.clave]: e.target.value })} />
            ) : (
              <input maxLength={c.max} value={n[c.clave]} onChange={(e) => setN({ ...n, [c.clave]: e.target.value })} required={c.clave === 'nombre'} />
            )}
            {c.ayuda && <span className="muted ayuda">{c.ayuda}</span>}
          </div>
        ))}
      </div>
      <button className="btn" type="submit" disabled={guardando}>{guardando ? 'Guardando…' : 'Guardar datos'}</button>
    </form>
  );
}
