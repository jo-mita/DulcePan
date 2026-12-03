import { useEffect, useState } from 'react';
import { adminApi } from '../../api/client';
import { CategoriaAdmin } from '../../types/dulcepan';
import { SetMensaje } from './AdminPanel';

const ICONOS_SUGERIDOS = ['🥖', '🍞', '🥐', '🎂', '🧁', '🍰', '🍪', '🥧', '🍩', '🥤', '☕', '🧃', '🍳', '🥪', '🍬', '🎁'];

export function AdminCategorias({ onCambio, setMensaje }: { onCambio: () => Promise<void>; setMensaje: SetMensaje }) {
  const [categorias, setCategorias] = useState<CategoriaAdmin[]>([]);
  const [editando, setEditando] = useState<Record<string, { nombre: string; icono: string }>>({});
  const [nueva, setNueva] = useState({ nombre: '', icono: '🍪' });
  const [borrar, setBorrar] = useState<string | null>(null);

  const cargar = async () => {
    try {
      setCategorias(await adminApi.categorias());
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  useEffect(() => {
    cargar();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const accion = async (fn: () => Promise<unknown>, ok: string) => {
    try {
      await fn();
      setMensaje({ tipo: 'ok', texto: ok });
      await Promise.all([cargar(), onCambio()]);
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  const mover = (indice: number, direccion: -1 | 1) => {
    const ids = categorias.map((c) => c.id);
    const destino = indice + direccion;
    if (destino < 0 || destino >= ids.length) return;
    [ids[indice], ids[destino]] = [ids[destino], ids[indice]];
    accion(() => adminApi.ordenarCategorias(ids), 'Orden actualizado.');
  };

  const crear = (e: React.FormEvent) => {
    e.preventDefault();
    accion(async () => {
      await adminApi.crearCategoria({ ...nueva, activa: true });
      setNueva({ nombre: '', icono: '🍪' });
    }, `Categoría "${nueva.nombre}" creada.`);
  };

  return (
    <div className="admin-dos-columnas">
      <div className="card">
        <h3>Categorías del menú</h3>
        <p className="muted">El orden de esta lista es el orden en que salen en la tienda. Si apagas una, sus productos se esconden de la tienda.</p>
        <ul className="lista-categorias">
          {categorias.map((c, i) => {
            const ed = editando[c.id];
            return (
              <li key={c.id} className={c.activa ? '' : 'fila-inactiva'}>
                <div className="orden-botones">
                  <button onClick={() => mover(i, -1)} disabled={i === 0} aria-label="Subir">▲</button>
                  <button onClick={() => mover(i, 1)} disabled={i === categorias.length - 1} aria-label="Bajar">▼</button>
                </div>
                {ed ? (
                  <>
                    <input className="input-icono" value={ed.icono} onChange={(e) => setEditando({ ...editando, [c.id]: { ...ed, icono: e.target.value } })} />
                    <input value={ed.nombre} onChange={(e) => setEditando({ ...editando, [c.id]: { ...ed, nombre: e.target.value } })} style={{ marginBottom: 0 }} />
                    <button className="btn" onClick={() =>
                      accion(async () => {
                        await adminApi.actualizarCategoria(c.id, { nombre: ed.nombre, icono: ed.icono, activa: c.activa });
                        const { [c.id]: _, ...resto } = editando;
                        setEditando(resto);
                      }, 'Categoría guardada.')}>Guardar</button>
                    <button className="btn-link" onClick={() => { const { [c.id]: _, ...resto } = editando; setEditando(resto); }}>Cancelar</button>
                  </>
                ) : (
                  <>
                    <span className="cat-icono">{c.icono}</span>
                    <div className="cat-nombre">
                      <strong>{c.nombre}</strong>
                      <span className="muted">{c.cantidadProductos} producto(s)</span>
                    </div>
                    <button className={`interruptor ${c.activa ? 'on' : ''}`} title={c.activa ? 'Visible en la tienda' : 'Oculta en la tienda'}
                      aria-label={c.activa ? 'Apagar categoría' : 'Encender categoría'}
                      onClick={() => accion(() => adminApi.actualizarCategoria(c.id, { nombre: c.nombre, icono: c.icono, activa: !c.activa }),
                        c.activa ? `"${c.nombre}" quedó oculta en la tienda.` : `"${c.nombre}" se ve otra vez en la tienda.`)}>
                      <span />
                    </button>
                    <button className="btn btn-secundario" onClick={() => setEditando({ ...editando, [c.id]: { nombre: c.nombre, icono: c.icono } })}>Editar</button>
                    {borrar === c.id ? (
                      <>
                        <button className="btn btn-danger" onClick={() => { setBorrar(null); accion(() => adminApi.eliminarCategoria(c.id), 'Categoría eliminada.'); }}>Sí, borrar</button>
                        <button className="btn-link" onClick={() => setBorrar(null)}>No</button>
                      </>
                    ) : (
                      <button className="btn-link" onClick={() => setBorrar(c.id)}>Borrar</button>
                    )}
                  </>
                )}
              </li>
            );
          })}
        </ul>
      </div>

      <form className="card" onSubmit={crear}>
        <h3>Nueva categoría</h3>
        <label htmlFor="cat-nombre">Nombre</label>
        <input id="cat-nombre" value={nueva.nombre} onChange={(e) => setNueva({ ...nueva, nombre: e.target.value })} placeholder="Ej.: Galletas, Desayunos, Bocadillos" required maxLength={40} />
        <label>Ícono</label>
        <div className="iconos">
          {ICONOS_SUGERIDOS.map((i) => (
            <button type="button" key={i} className={nueva.icono === i ? 'activo' : ''} onClick={() => setNueva({ ...nueva, icono: i })}>{i}</button>
          ))}
        </div>
        <button className="btn btn-full" type="submit">Crear categoría</button>
      </form>
    </div>
  );
}
