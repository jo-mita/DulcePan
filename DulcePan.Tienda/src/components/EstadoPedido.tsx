import { useEffect, useState } from 'react';
import { almacen, rd, tiendaApi } from '../api';
import { Pedido } from '../types';

interface Props {
  pedidoInicial: Pedido | null;
  recienCreado: boolean;
  onCerrar: () => void;
}

const PASOS_RETIRO = [
  { estado: 'Nuevo', titulo: 'Recibido', texto: 'La tienda ya tiene tu pedido.' },
  { estado: 'EnPreparacion', titulo: 'Preparándose', texto: 'Lo están empacando.' },
  { estado: 'Listo', titulo: 'Listo para retirar', texto: 'Puedes pasar a buscarlo.' },
  { estado: 'Entregado', titulo: 'Entregado', texto: '¡Buen provecho!' },
] as const;

const PASOS_DELIVERY = [
  { estado: 'Nuevo', titulo: 'Recibido', texto: 'La tienda ya tiene tu pedido.' },
  { estado: 'EnPreparacion', titulo: 'Preparándose', texto: 'Lo están empacando.' },
  { estado: 'Listo', titulo: 'Listo para salir', texto: 'En un momento sale el motorista.' },
  { estado: 'EnCamino', titulo: 'En camino', texto: 'Tu pedido va hacia tu dirección. Ten el teléfono a mano.' },
  { estado: 'Entregado', titulo: 'Entregado', texto: '¡Buen provecho!' },
] as const;

export function EstadoPedido({ pedidoInicial, recienCreado, onCerrar }: Props) {
  const [pedido, setPedido] = useState<Pedido | null>(pedidoInicial);
  const [codigo, setCodigo] = useState(pedidoInicial?.codigo ?? almacen.leer<string>('ultimoPedido', ''));
  const [buscando, setBuscando] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Se actualiza solo cada 10 segundos mientras está abierto
  useEffect(() => {
    if (!pedido || pedido.estado === 'Entregado' || pedido.estado === 'Cancelado') return;
    const t = setInterval(async () => {
      try {
        setPedido(await tiendaApi.pedido(pedido.codigo));
      } catch {
        /* se reintenta */
      }
    }, 10000);
    return () => clearInterval(t);
  }, [pedido]);

  const buscar = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setBuscando(true);
    try {
      const p = await tiendaApi.pedido(codigo.toUpperCase());
      setPedido(p);
      almacen.guardar('ultimoPedido', p.codigo);
    } catch (err: any) {
      setPedido(null);
      setError(err.message);
    } finally {
      setBuscando(false);
    }
  };

  const esDelivery = pedido?.tipoEntrega === 'Delivery';
  const PASOS = esDelivery ? PASOS_DELIVERY : PASOS_RETIRO;
  const pasoActual = pedido ? PASOS.findIndex((p) => p.estado === pedido.estado) : -1;

  return (
    <div className="modal-fondo" role="dialog" aria-modal="true" aria-labelledby="titulo-estado" onClick={onCerrar}>
      <div className="modal estado" onClick={(e) => e.stopPropagation()}>
        <button className="icon-btn cerrar-modal" onClick={onCerrar} aria-label="Cerrar">✕</button>

        {recienCreado && pedido ? (
          <>
            <h2 id="titulo-estado">¡Pedido confirmado!</h2>
            <p>Guarda este código para darle seguimiento:</p>
          </>
        ) : (
          <>
            <h2 id="titulo-estado">Seguir mi pedido</h2>
            <form className="buscar-pedido" onSubmit={buscar}>
              <input
                value={codigo}
                onChange={(e) => setCodigo(e.target.value)}
                placeholder="WEB-XXXXXX"
                aria-label="Código del pedido"
                required
              />
              <button className="btn" disabled={buscando}>{buscando ? 'Buscando…' : 'Buscar'}</button>
            </form>
            {error && <p className="error" role="alert">{error}</p>}
          </>
        )}

        {pedido && (
          <>
            <div className="codigo-grande" aria-label={`Código ${pedido.codigo}`}>{pedido.codigo}</div>

            {pedido.estado === 'Cancelado' ? (
              <p className="error">Este pedido fue cancelado. Si tienes dudas, escríbenos por el chat.</p>
            ) : (
              <ol className="pasos">
                {PASOS.map((p, i) => (
                  <li
                    key={p.estado}
                    className={i < pasoActual || (i === pasoActual && p.estado === 'Entregado') ? 'hecho' : i === pasoActual ? 'actual' : ''}
                  >
                    <strong>{p.titulo}</strong>
                    {i === pasoActual && <span>{p.texto}</span>}
                  </li>
                ))}
              </ol>
            )}
            {pedido.estado !== 'Entregado' && pedido.estado !== 'Cancelado' && (
              <p className="muted">Esta pantalla se actualiza sola cuando la tienda avanza tu pedido.</p>
            )}

            <dl className="resumen">
              {esDelivery ? (
                <>
                  <div>
                    <dt>Entregamos en</dt>
                    <dd>
                      {pedido.direccionEntrega}
                      {pedido.referenciaEntrega && <span className="muted"> ({pedido.referenciaEntrega})</span>}
                    </dd>
                  </div>
                  <div>
                    <dt>Sale de</dt>
                    <dd>{pedido.sucursalNombre}</dd>
                  </div>
                </>
              ) : (
                <div>
                  <dt>Retiras en</dt>
                  <dd>{pedido.sucursalNombre} — {pedido.sucursalDireccion}</dd>
                </div>
              )}
              <div>
                <dt>Pago</dt>
                <dd>
                  {pedido.estadoPago === 'Pagado'
                    ? pedido.formaPago === 'EnLinea' ? `Pagado en línea (ref. ${pedido.referenciaPago})` : 'Pagado'
                    : esDelivery ? 'Pagas al recibir tu pedido' : 'Pagas al retirar, en efectivo o con tarjeta'}
                </dd>
              </div>
              {esDelivery && (
                <div>
                  <dt>Envío</dt>
                  <dd>{pedido.costoEnvio > 0 ? rd(pedido.costoEnvio) : 'Gratis'}</dd>
                </div>
              )}
              <div>
                <dt>Total</dt>
                <dd>{rd(pedido.total)}</dd>
              </div>
            </dl>
            <ul className="resumen-items">
              {pedido.detalles.map((d) => (
                <li key={d.productoId}>{d.cantidad} × {d.nombre}</li>
              ))}
            </ul>
          </>
        )}
      </div>
    </div>
  );
}
