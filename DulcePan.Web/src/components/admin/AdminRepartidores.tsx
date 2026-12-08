import { useEffect, useState } from 'react';
import { dulcePanApi } from '../../api/client';
import { Repartidor } from '../../types/dulcepan';
import { SetMensaje } from './AdminPanel';

/** Motorizados para los pedidos a domicilio (RF-16). */
export function AdminRepartidores({ setMensaje }: { setMensaje: SetMensaje }) {
  const [lista, setLista] = useState<Repartidor[]>([]);
  const [nombre, setNombre] = useState('');
  const [telefono, setTelefono] = useState('');

  const cargar = () => dulcePanApi.getRepartidores().then(setLista).catch((err) => setMensaje({ tipo: 'err', texto: err.message }));
  useEffect(() => {
    cargar();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const crear = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await dulcePanApi.crearRepartidor({ nombre, telefono, activo: true });
      setNombre('');
      setTelefono('');
      setMensaje({ tipo: 'ok', texto: `Repartidor ${nombre} agregado.` });
      cargar();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  const cambiarActivo = async (r: Repartidor) => {
    try {
      await dulcePanApi.actualizarRepartidor(r.id, { nombre: r.nombre, telefono: r.telefono, activo: !r.activo });
      cargar();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  return (
    <div className="grid-2">
      <div className="card">
        <h3>Repartidores</h3>
        <p className="muted">Se eligen en Pedidos al enviar un pedido a domicilio. Uno ocupado (con un pedido en camino) no se puede asignar a otro.</p>
        {lista.length === 0 ? (
          <p className="muted">Todavía no hay repartidores.</p>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Nombre</th>
                <th>Teléfono</th>
                <th>Estado</th>
                <th>Activo</th>
              </tr>
            </thead>
            <tbody>
              {lista.map((r) => (
                <tr key={r.id}>
                  <td><strong>{r.nombre}</strong></td>
                  <td>{r.telefono || '—'}</td>
                  <td>
                    {!r.activo ? (
                      <span className="badge">Inactivo</span>
                    ) : r.pedidoEnCamino ? (
                      <span className="badge badge-pending">🛵 En camino · {r.pedidoEnCamino}</span>
                    ) : (
                      <span className="badge badge-ok">Disponible</span>
                    )}
                  </td>
                  <td>
                    <button type="button" className={`interruptor ${r.activo ? 'on' : ''}`} onClick={() => cambiarActivo(r)}
                      aria-label={`${r.nombre}: ${r.activo ? 'activo' : 'inactivo'}`} aria-pressed={r.activo}>
                      <span />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
      <form className="card" onSubmit={crear}>
        <h3>Agregar repartidor</h3>
        <label htmlFor="rep-nombre">Nombre</label>
        <input id="rep-nombre" value={nombre} onChange={(e) => setNombre(e.target.value)} required minLength={2} maxLength={60} />
        <label htmlFor="rep-telefono">Teléfono</label>
        <input id="rep-telefono" value={telefono} onChange={(e) => setTelefono(e.target.value)} maxLength={20} placeholder="809-555-1234" />
        <button className="btn" type="submit">Agregar</button>
      </form>
    </div>
  );
}
