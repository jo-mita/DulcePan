import { useEffect, useState } from 'react';
import { adminApi } from '../../api/client';
import { FaqItem } from '../../types/dulcepan';
import { SetMensaje } from './AdminPanel';

const NUEVA_FAQ = (): FaqItem => ({
  id: typeof crypto !== 'undefined' && crypto.randomUUID ? crypto.randomUUID() : '00000000-0000-0000-0000-000000000000',
  pregunta: '',
  respuesta: '',
  activa: true,
});

export function AdminFaq({ setMensaje }: { setMensaje: SetMensaje }) {
  const [items, setItems] = useState<FaqItem[]>([]);
  const [cargando, setCargando] = useState(true);
  const [guardando, setGuardando] = useState(false);

  const cargar = async () => {
    setCargando(true);
    try {
      setItems(await adminApi.faq());
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    } finally {
      setCargando(false);
    }
  };

  useEffect(() => {
    cargar();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const actualizar = (index: number, patch: Partial<FaqItem>) => {
    setItems((prev) => prev.map((it, i) => (i === index ? { ...it, ...patch } : it)));
  };

  const mover = (index: number, dir: -1 | 1) => {
    const dest = index + dir;
    if (dest < 0 || dest >= items.length) return;
    setItems((prev) => {
      const copia = [...prev];
      [copia[index], copia[dest]] = [copia[dest], copia[index]];
      return copia;
    });
  };

  const eliminar = (index: number) => {
    setItems((prev) => prev.filter((_, i) => i !== index));
  };

  const agregar = () => {
    if (items.length >= 30) {
      setMensaje({ tipo: 'err', texto: 'Máximo 30 preguntas frecuentes.' });
      return;
    }
    setItems((prev) => [...prev, NUEVA_FAQ()]);
  };

  const guardar = async (e: React.FormEvent) => {
    e.preventDefault();
    setGuardando(true);
    try {
      const guardadas = await adminApi.guardarFaq(items);
      setItems(guardadas);
      setMensaje({ tipo: 'ok', texto: 'Preguntas frecuentes guardadas. Ya están visibles en el chat de la tienda.' });
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    } finally {
      setGuardando(false);
    }
  };

  if (cargando) return <div className="card"><p className="muted">Cargando preguntas frecuentes…</p></div>;

  return (
    <form className="card" onSubmit={guardar}>
      <div className="admin-faq-head">
        <div>
          <h3>Preguntas frecuentes del chat</h3>
          <p className="muted">
            Aparecen en la pestaña «Preguntas frecuentes» del chat de la tienda y también ayudan al asistente virtual a responder.
          </p>
        </div>
        <button type="button" className="btn btn-secundario" onClick={agregar} disabled={items.length >= 30}>
          + Agregar pregunta
        </button>
      </div>

      {items.length === 0 ? (
        <p className="muted">No hay preguntas todavía. Pulsa «+ Agregar pregunta» para crear la primera.</p>
      ) : (
        <div className="faq-admin-lista">
          {items.map((item, i) => (
            <div key={item.id || i} className={`faq-admin-item ${item.activa ? '' : 'fila-inactiva'}`}>
              <div className="faq-admin-controles">
                <div className="orden-botones" style={{ flexDirection: 'row' }}>
                  <button type="button" onClick={() => mover(i, -1)} disabled={i === 0} aria-label="Subir">▲</button>
                  <button type="button" onClick={() => mover(i, 1)} disabled={i === items.length - 1} aria-label="Bajar">▼</button>
                </div>
                <span className="muted">#{i + 1}</span>
                <div className="faq-admin-der">
                  <label className="faq-admin-check">
                    <input
                      type="checkbox"
                      checked={item.activa}
                      onChange={(e) => actualizar(i, { activa: e.target.checked })}
                    />
                    Visible en la tienda
                  </label>
                  <button type="button" className="btn-link" onClick={() => eliminar(i)}>Quitar</button>
                </div>
              </div>

              <label>Pregunta</label>
              <input
                value={item.pregunta}
                onChange={(e) => actualizar(i, { pregunta: e.target.value })}
                placeholder="Ej.: ¿Hacen bizcochos personalizados?"
                maxLength={150}
              />

              <label>Respuesta</label>
              <textarea
                rows={2}
                value={item.respuesta}
                onChange={(e) => actualizar(i, { respuesta: e.target.value })}
                placeholder="Escribe una respuesta clara y breve…"
                maxLength={800}
              />
            </div>
          ))}
        </div>
      )}

      <div style={{ marginTop: '1rem', display: 'flex', gap: '0.75rem', alignItems: 'center' }}>
        <button className="btn" type="submit" disabled={guardando}>
          {guardando ? 'Guardando…' : 'Guardar preguntas frecuentes'}
        </button>
        <span className="muted">{items.length}/30</span>
      </div>
    </form>
  );
}
