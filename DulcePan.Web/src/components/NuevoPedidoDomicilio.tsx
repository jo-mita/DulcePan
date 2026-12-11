import { useEffect, useMemo, useState } from 'react';
import { dulcePanApi } from '../api/client';
import { borrador } from '../lib/borrador';
import { normalizarTexto } from '../lib/texto';
import { InventarioItem, NuevoPedidoDomicilio as Datos, Sucursal } from '../types/dulcepan';

interface Props {
  sucursales: Sucursal[];
  sucursalInicial: string;
  inventario: InventarioItem[];
  onCerrar: () => void;
  onCreado: (codigo: string) => Promise<void>;
}

/**
 * Pedido a domicilio que toma el personal por teléfono o WhatsApp (RF-15):
 * datos del cliente, dirección exacta y punto de referencia, pago contra entrega o transferencia,
 * y los productos. La mercancía queda apartada al instante para que no se venda en mostrador.
 */
export function NuevoPedidoDomicilio({ sucursales, sucursalInicial, inventario, onCerrar, onCreado }: Props) {
  const guardado = borrador.leer('nuevoPedidoDom', {
    sucursalId: sucursalInicial || sucursales[0]?.id || '',
    cliente: '',
    telefono: '',
    direccion: '',
    referencia: '',
    nota: '',
    formaPago: 'EnTienda' as Datos['formaPago'],
    items: {} as Record<string, number>,
  });
  const [sucursalId, setSucursalId] = useState(guardado.sucursalId || sucursalInicial || sucursales[0]?.id || '');
  const [cliente, setCliente] = useState(guardado.cliente);
  const [telefono, setTelefono] = useState(guardado.telefono);
  const [direccion, setDireccion] = useState(guardado.direccion);
  const [referencia, setReferencia] = useState(guardado.referencia);
  const [nota, setNota] = useState(guardado.nota);
  const [formaPago, setFormaPago] = useState<Datos['formaPago']>(guardado.formaPago);
  const [buscar, setBuscar] = useState('');
  const [items, setItems] = useState<Record<string, number>>(guardado.items);
  const [error, setError] = useState('');
  const [enviando, setEnviando] = useState(false);

  useEffect(() => {
    borrador.guardar('nuevoPedidoDom', { sucursalId, cliente, telefono, direccion, referencia, nota, formaPago, items });
  }, [sucursalId, cliente, telefono, direccion, referencia, nota, formaPago, items]);

  const cerrarYLimpiar = () => {
    borrador.borrar('nuevoPedidoDom');
    onCerrar();
  };

  const deLaSucursal = useMemo(
    () => inventario.filter((i) => i.sucursalId === sucursalId).sort((a, b) => a.productoNombre.localeCompare(b.productoNombre)),
    [inventario, sucursalId],
  );
  const texto = normalizarTexto(buscar.trim());
  const resultados = texto
    ? deLaSucursal.filter((i) => normalizarTexto(`${i.productoNombre} ${i.productoCodigo}`).includes(texto)).slice(0, 8)
    : [];

  const elegidos = deLaSucursal.filter((i) => items[i.productoId] > 0);
  const subtotal = elegidos.reduce((t, i) => t + i.precio * items[i.productoId], 0);

  const cambiarCantidad = (i: InventarioItem, cantidad: number) => {
    const c = Math.max(0, Math.min(cantidad, i.stock));
    setItems((prev) => {
      const copia = { ...prev };
      if (c === 0) delete copia[i.productoId];
      else copia[i.productoId] = c;
      return copia;
    });
  };

  const cambiarSucursal = (id: string) => {
    setSucursalId(id);
    setItems({}); // el stock es de cada sucursal
  };

  const enviar = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    if (elegidos.length === 0) {
      setError('Agrega al menos un producto.');
      return;
    }
    setEnviando(true);
    try {
      const pedido = await dulcePanApi.crearPedidoDomicilio({
        sucursalId,
        clienteNombre: cliente,
        clienteTelefono: telefono,
        nota,
        formaPago,
        tipoEntrega: 'Delivery',
        direccionEntrega: direccion,
        referenciaEntrega: referencia,
        items: elegidos.map((i) => ({ productoId: i.productoId, cantidad: items[i.productoId] })),
      });
      borrador.borrar('nuevoPedidoDom');
      await onCreado(pedido.codigo);
    } catch (err: any) {
      setError(err.message);
    } finally {
      setEnviando(false);
    }
  };

  return (
    <div className="modal-fondo" role="dialog" aria-modal="true" aria-labelledby="titulo-nuevo-pedido" onClick={onCerrar}>
      <form className="modal-panel" onSubmit={enviar} onClick={(e) => e.stopPropagation()}>
        <div className="modal-head">
          <h3 id="titulo-nuevo-pedido">Nuevo pedido a domicilio</h3>
          <button type="button" className="btn btn-link" onClick={cerrarYLimpiar}>Cerrar</button>
        </div>

        <div className="form-pedido-dom">
          <div>
            <label htmlFor="pd-sucursal">Sucursal que despacha</label>
            <select id="pd-sucursal" value={sucursalId} onChange={(e) => cambiarSucursal(e.target.value)}>
              {sucursales.map((s) => <option key={s.id} value={s.id}>{s.nombre}</option>)}
            </select>
          </div>
          <div>
            <label htmlFor="pd-pago">Cómo paga</label>
            <select id="pd-pago" value={formaPago} onChange={(e) => setFormaPago(e.target.value as Datos['formaPago'])}>
              <option value="EnTienda">💵 Contra entrega (efectivo o tarjeta al recibir)</option>
              <option value="Transferencia">🏦 Transferencia bancaria</option>
            </select>
          </div>
          <div>
            <label htmlFor="pd-cliente">Nombre del cliente</label>
            <input id="pd-cliente" value={cliente} onChange={(e) => setCliente(e.target.value)} required minLength={2} maxLength={80} />
          </div>
          <div>
            <label htmlFor="pd-telefono">Teléfono / WhatsApp</label>
            <input id="pd-telefono" type="tel" value={telefono} onChange={(e) => setTelefono(e.target.value)} required placeholder="809-555-1234" />
          </div>
          <div className="ancho-completo">
            <label htmlFor="pd-direccion">Dirección exacta</label>
            <input id="pd-direccion" value={direccion} onChange={(e) => setDireccion(e.target.value)} required minLength={10} maxLength={200}
              placeholder="Calle, número, sector" />
          </div>
          <div className="ancho-completo">
            <label htmlFor="pd-referencia">Punto de referencia</label>
            <input id="pd-referencia" value={referencia} onChange={(e) => setReferencia(e.target.value)} maxLength={150}
              placeholder="Ej.: casa azul, frente al colmado" />
          </div>
        </div>

        <h4 className="pd-subtitulo">Productos</h4>
        <input type="search" placeholder="Buscar producto por nombre o código" value={buscar} onChange={(e) => setBuscar(e.target.value)}
          aria-label="Buscar producto" />
        {resultados.length > 0 && (
          <ul className="pd-resultados">
            {resultados.map((i) => (
              <li key={i.productoId}>
                <span>{i.productoNombre} <small className="muted">· {i.stock} disponibles · RD$ {i.precio.toFixed(2)}</small></span>
                <button type="button" className="btn btn-secundario" disabled={i.stock <= 0 || (items[i.productoId] ?? 0) >= i.stock}
                  onClick={() => { cambiarCantidad(i, (items[i.productoId] ?? 0) + 1); setBuscar(''); }}>
                  Agregar
                </button>
              </li>
            ))}
          </ul>
        )}

        {elegidos.length > 0 ? (
          <table className="tabla-compacta pd-tabla">
            <tbody>
              {elegidos.map((i) => (
                <tr key={i.productoId}>
                  <td>{i.productoNombre}</td>
                  <td>
                    <input type="number" min={0} max={i.stock} value={items[i.productoId]} aria-label={`Cantidad de ${i.productoNombre}`}
                      onChange={(e) => cambiarCantidad(i, parseInt(e.target.value || '0', 10))} />
                  </td>
                  <td style={{ textAlign: 'right' }}>RD$ {(i.precio * items[i.productoId]).toFixed(2)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <p className="muted">Busca y agrega los productos que pidió el cliente.</p>
        )}

        <label htmlFor="pd-nota">Nota (opcional)</label>
        <input id="pd-nota" value={nota} onChange={(e) => setNota(e.target.value)} maxLength={300} placeholder="Ej.: sin azúcar, tocar el timbre" />

        <p className="pd-total">
          Productos: <strong>RD$ {subtotal.toFixed(2)}</strong>
          <span className="muted"> · el envío se calcula al guardar</span>
        </p>
        {error && <div className="alert alert-error" role="alert">{error}</div>}

        <div className="modal-acciones">
          <button type="button" className="btn btn-link" onClick={cerrarYLimpiar}>Cancelar</button>
          <button className="btn btn-ok" type="submit" disabled={enviando}>{enviando ? 'Guardando…' : 'Guardar pedido'}</button>
        </div>
      </form>
    </div>
  );
}
