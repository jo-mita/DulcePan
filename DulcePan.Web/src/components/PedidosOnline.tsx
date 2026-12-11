import { useCallback, useEffect, useState } from 'react';
import { dulcePanApi } from '../api/client';
import { borrador } from '../lib/borrador';
import { EstadoPedido, InventarioItem, PedidoOnline, Repartidor, Sucursal, TurnoCaja } from '../types/dulcepan';
import { NuevoPedidoDomicilio } from './NuevoPedidoDomicilio';

type MetodoCobro = 'Efectivo' | 'Tarjeta' | 'Transferencia';

interface Props {
  pedidos: PedidoOnline[];
  sucursales: Sucursal[];
  sucursalActual: string;
  turnosCaja: TurnoCaja[];
  inventario: InventarioItem[];
  verTodas: boolean;
  setVerTodas: (v: boolean) => void;
  verCerrados: boolean;
  setVerCerrados: (v: boolean) => void;
  onCambio: () => Promise<void>;
  setMensaje: (m: { tipo: 'ok' | 'err'; texto: string } | null) => void;
}

const ETIQUETA_ESTADO: Record<EstadoPedido, string> = {
  Nuevo: '🆕 Nuevo',
  EnPreparacion: '👩‍🍳 En preparación',
  Listo: '✅ Listo',
  EnCamino: '🛵 En camino',
  Entregado: '📦 Entregado',
  Cancelado: '✖ Cancelado',
};

const ORDEN: Record<EstadoPedido, number> = { Nuevo: 0, EnPreparacion: 1, Listo: 2, EnCamino: 3, Entregado: 4, Cancelado: 5 };

function haceCuanto(fechaUtc: string) {
  const min = Math.max(0, Math.round((Date.now() - new Date(fechaUtc).getTime()) / 60000));
  if (min < 1) return 'hace un momento';
  if (min < 60) return `hace ${min} min`;
  const h = Math.floor(min / 60);
  if (h < 24) return `hace ${h} h`;
  return new Date(fechaUtc).toLocaleString('es-DO');
}

function EtiquetaPago({ p }: { p: PedidoOnline }) {
  if (p.estadoPago === 'Pagado' && p.formaPago === 'EnLinea')
    return <span className="badge badge-ok">💳 Pagado en línea · {p.referenciaPago}</span>;
  if (p.estadoPago === 'Pagado' && p.formaPago === 'Transferencia') return <span className="badge badge-ok">🏦 Pagado por transferencia</span>;
  if (p.estadoPago === 'Pagado') return <span className="badge badge-ok">Pagado en tienda</span>;
  if (p.formaPago === 'Transferencia') return <span className="badge badge-pending">🏦 Paga por transferencia — confirmar antes de entregar</span>;
  if (p.formaPago === 'EnLinea' && p.estadoPago === 'Rechazado')
    return <span className="badge badge-danger">Pago en línea rechazado — cobrar al retirar</span>;
  if (p.formaPago === 'EnLinea') return <span className="badge badge-pending">Pago en línea pendiente</span>;
  return (
    <span className="badge badge-pending">
      {p.tipoEntrega === 'Delivery' ? '💵 Paga al recibir (cobra el motorista)' : '💵 Paga al retirar'}
    </span>
  );
}

export function PedidosOnline({
  pedidos,
  sucursales,
  sucursalActual,
  turnosCaja,
  inventario,
  verTodas,
  setVerTodas,
  verCerrados,
  setVerCerrados,
  onCambio,
  setMensaje,
}: Props) {
  const [metodo, setMetodo] = useState<Record<string, MetodoCobro>>({});
  const [repartidores, setRepartidores] = useState<Repartidor[]>([]);
  const [elegido, setElegido] = useState<Record<string, string>>({});
  const [nuevoAbierto, setNuevoAbierto] = useState(() => borrador.leer('nuevoPedidoDomAbierto', false));
  const [verEntregados, setVerEntregados] = useState(() => borrador.leer('pedidosVerEntregados', verCerrados));
  const [verCancelados, setVerCancelados] = useState(() => borrador.leer('pedidosVerCancelados', verCerrados));

  useEffect(() => {
    borrador.guardar('nuevoPedidoDomAbierto', nuevoAbierto);
  }, [nuevoAbierto]);

  useEffect(() => {
    borrador.guardar('pedidosVerEntregados', verEntregados);
    borrador.guardar('pedidosVerCancelados', verCancelados);
    setVerCerrados(verEntregados || verCancelados);
  }, [verEntregados, verCancelados, setVerCerrados]);

  const cargarRepartidores = useCallback(() => {
    dulcePanApi.getRepartidores().then(setRepartidores).catch(() => undefined);
  }, []);
  useEffect(() => {
    cargarRepartidores();
  }, [cargarRepartidores, pedidos]);
  const disponibles = repartidores.filter((r) => r.disponible);
  const [confirmarCancelar, setConfirmarCancelar] = useState<string | null>(null);
  const [ocupado, setOcupado] = useState<string | null>(null);

  const nombreSucursalActual = sucursales.find((s) => s.id === sucursalActual)?.nombre ?? '';
  const lista = pedidos
    .filter((p) => {
      if (p.estado === 'Entregado') return verEntregados;
      if (p.estado === 'Cancelado') return verCancelados;
      return true;
    })
    .sort((a, b) => ORDEN[a.estado] - ORDEN[b.estado] || new Date(b.creadoUtc).getTime() - new Date(a.creadoUtc).getTime());

  const ejecutar = async (id: string, accion: () => Promise<{ mensaje?: string } | unknown>, ok: string) => {
    setOcupado(id);
    setMensaje(null);
    try {
      const res = (await accion()) as { mensaje?: string };
      setMensaje({ tipo: 'ok', texto: res?.mensaje ?? ok });
      await onCambio();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    } finally {
      setOcupado(null);
      setConfirmarCancelar(null);
    }
  };

  const cambiarEstado = (p: PedidoOnline, estado: EstadoPedido) =>
    ejecutar(p.id, () => dulcePanApi.cambiarEstadoPedido(p.id, estado), `Pedido ${p.codigo}: ${ETIQUETA_ESTADO[estado]}`);

  const metodoDe = (p: PedidoOnline): MetodoCobro => metodo[p.id] ?? (p.formaPago === 'Transferencia' ? 'Transferencia' : 'Efectivo');

  const facturar = (p: PedidoOnline) =>
    ejecutar(
      p.id,
      () => dulcePanApi.facturarPedido(p.id, p.estadoPago === 'Pagado' ? null : metodoDe(p)),
      `Pedido ${p.codigo} facturado.`
    );

  const asignar = (p: PedidoOnline) => {
    const repartidorId = elegido[p.id] ?? disponibles[0]?.id;
    if (!repartidorId) return;
    const nombre = repartidores.find((r) => r.id === repartidorId)?.nombre ?? '';
    return ejecutar(p.id, () => dulcePanApi.asignarRepartidor(p.id, repartidorId), `Pedido ${p.codigo}: 🛵 en camino con ${nombre}`);
  };

  return (
    <div>
      <div className="card toolbar">
        <div>
          <h3 style={{ margin: 0 }}>Pedidos: tienda web y a domicilio</h3>
          <p className="muted" style={{ margin: '0.25rem 0 0' }}>
            {verTodas ? 'Todas las sucursales' : `Sucursal ${nombreSucursalActual}`} · se actualiza solo cada 5 segundos
          </p>
        </div>
        <div className="toolbar-controls">
          <button className="btn btn-ok" type="button" onClick={() => setNuevoAbierto(true)}>+ Nuevo pedido a domicilio</button>
          <label className="check">
            <input type="checkbox" checked={verTodas} onChange={(e) => setVerTodas(e.target.checked)} /> Ver todas las sucursales
          </label>
          <button
            type="button"
            className={`chip ${verEntregados ? 'activa' : ''}`}
            aria-pressed={verEntregados}
            title={verEntregados ? 'Ocultar pedidos entregados' : 'Mostrar pedidos entregados'}
            onClick={() => setVerEntregados((v) => !v)}
          >
            📦 Entregados
          </button>
          <button
            type="button"
            className={`chip ${verCancelados ? 'activa' : ''}`}
            aria-pressed={verCancelados}
            title={verCancelados ? 'Ocultar pedidos cancelados' : 'Mostrar pedidos cancelados'}
            onClick={() => setVerCancelados((v) => !v)}
          >
            ✖ Cancelados
          </button>
        </div>
      </div>

      {nuevoAbierto && (
        <NuevoPedidoDomicilio
          sucursales={sucursales}
          sucursalInicial={sucursalActual}
          inventario={inventario}
          onCerrar={() => setNuevoAbierto(false)}
          onCreado={async (codigo) => {
            setNuevoAbierto(false);
            setMensaje({ tipo: 'ok', texto: `Pedido a domicilio ${codigo} guardado. La mercancía quedó apartada.` });
            await onCambio();
          }}
        />
      )}

      {lista.length === 0 ? (
        <div className="card empty">No hay pedidos {verEntregados || verCancelados ? '' : 'pendientes '}por ahora. Cuando un cliente compre en la tienda web, aparecerá aquí.</div>
      ) : (
        <div className="pedidos-grid">
          {lista.map((p) => {
            const abierto = p.estado !== 'Entregado' && p.estado !== 'Cancelado';
            const cajaAbierta = turnosCaja.some((t) => t.sucursalId === p.sucursalId && t.abierta);
            return (
              <div key={p.id} className={`card pedido-card estado-${p.estado}`}>
                <div className="pedido-head">
                  <div>
                    <strong className="pedido-codigo">{p.codigo}</strong>
                    <div className="muted">
                      {haceCuanto(p.creadoUtc)} · {p.sucursalNombre}
                      {p.origen === 'POS' && ' · 📞 tomado en el POS'}
                    </div>
                    <span className={`badge ${p.tipoEntrega === 'Delivery' ? 'badge-pending' : 'badge-ok'}`}>
                      {p.tipoEntrega === 'Delivery' ? '🛵 Delivery' : '🏪 Retiro en tienda'}
                    </span>
                  </div>
                  <span className={`badge estado-badge-${p.estado}`}>{ETIQUETA_ESTADO[p.estado]}</span>
                </div>

                <div className="pedido-cliente">
                  👤 <strong>{p.clienteNombre}</strong> · 📞 <a href={`tel:${p.clienteTelefono}`}>{p.clienteTelefono}</a>
                </div>

                <table className="tabla-compacta">
                  <tbody>
                    {p.detalles.map((d) => (
                      <tr key={d.productoId}>
                        <td>{d.cantidad} ×</td>
                        <td>{d.nombre}</td>
                        <td style={{ textAlign: 'right' }}>RD$ {d.subtotal.toFixed(2)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
                {p.tipoEntrega === 'Delivery' && (
                  <div className="pedido-nota">
                    📍 <strong>{p.direccionEntrega}</strong>
                    {p.referenciaEntrega && <> · Ref.: {p.referenciaEntrega}</>}
                    <div className="muted">
                      Envío: {p.costoEnvio > 0 ? `RD$ ${p.costoEnvio.toFixed(2)}` : 'gratis'} · el total incluye el envío
                    </div>
                    {p.repartidorNombre && <div>🛵 Repartidor: <strong>{p.repartidorNombre}</strong></div>}
                    {p.entregadoUtc && (
                      <div>📦 Entregado: <strong>{new Date(p.entregadoUtc).toLocaleString('es-DO', { dateStyle: 'short', timeStyle: 'short' })}</strong></div>
                    )}
                  </div>
                )}
                {p.nota && <div className="pedido-nota">📝 {p.nota}</div>}

                <div className="pedido-total">
                  <EtiquetaPago p={p} />
                  <strong>RD$ {p.total.toFixed(2)}</strong>
                </div>

                {p.numeroFactura && <div className="muted">Factura: {p.numeroFactura}</div>}

                {abierto && (
                  <div className="pedido-acciones">
                    {p.estado === 'Nuevo' && (
                      <button className="btn btn-secundario" disabled={ocupado === p.id} onClick={() => cambiarEstado(p, 'EnPreparacion')}>
                        Empezar a preparar
                      </button>
                    )}
                    {(p.estado === 'Nuevo' || p.estado === 'EnPreparacion') && (
                      <button className="btn btn-secundario" disabled={ocupado === p.id} onClick={() => cambiarEstado(p, 'Listo')}>
                        Marcar listo
                      </button>
                    )}
                    {p.tipoEntrega === 'Delivery' && (p.estado === 'Nuevo' || p.estado === 'EnPreparacion' || p.estado === 'Listo') && (
                      <div className="asignar-fila">
                        {disponibles.length > 0 ? (
                          <>
                            <select
                              aria-label={`Repartidor para ${p.codigo}`}
                              value={elegido[p.id] ?? disponibles[0].id}
                              onChange={(e) => setElegido({ ...elegido, [p.id]: e.target.value })}
                            >
                              {disponibles.map((r) => <option key={r.id} value={r.id}>{r.nombre}</option>)}
                            </select>
                            <button className="btn btn-secundario" disabled={ocupado === p.id} onClick={() => asignar(p)}>
                              🛵 Asignar y enviar
                            </button>
                          </>
                        ) : (
                          <span className="muted">
                            {repartidores.length === 0
                              ? 'No hay repartidores. Agrégalos en Administración → Repartidores.'
                              : 'Todos los repartidores están en camino. Espera a que vuelva uno.'}
                          </span>
                        )}
                      </div>
                    )}

                    <div className="facturar-fila">
                      {p.estadoPago !== 'Pagado' && (
                        <select
                          aria-label={`Cómo se cobra ${p.codigo}`}
                          value={metodoDe(p)}
                          onChange={(e) => setMetodo({ ...metodo, [p.id]: e.target.value as MetodoCobro })}
                        >
                          <option value="Efectivo">Cobrar en efectivo</option>
                          <option value="Tarjeta">Cobrar con tarjeta</option>
                          <option value="Transferencia">Transferencia recibida</option>
                        </select>
                      )}
                      <button className="btn" disabled={ocupado === p.id || !cajaAbierta} onClick={() => facturar(p)}>
                        {p.tipoEntrega === 'Delivery' ? 'Facturar y marcar entregado' : 'Facturar y entregar'}
                      </button>
                    </div>
                    {p.tipoEntrega === 'Delivery' && p.estadoPago !== 'Pagado' && (
                      <div className="muted aviso">
                        Cobrar al cliente RD$ {p.total.toFixed(2)} (incluye RD$ {p.costoEnvio.toFixed(2)} de envío; la factura también lo incluye).
                      </div>
                    )}
                    {!cajaAbierta && (
                      <div className="muted aviso">Para facturar, abre la caja de la sucursal {p.sucursalNombre}.</div>
                    )}

                    {confirmarCancelar === p.id ? (
                      <div className="confirmar">
                        ¿Cancelar este pedido?
                        {p.estadoPago === 'Pagado' && ' Ya está pagado en línea: habrá que devolverle el dinero al cliente.'}
                        <button className="btn btn-danger" onClick={() => cambiarEstado(p, 'Cancelado')}>Sí, cancelar</button>
                        <button className="btn btn-link" onClick={() => setConfirmarCancelar(null)}>No</button>
                      </div>
                    ) : (
                      <button className="btn btn-link" onClick={() => setConfirmarCancelar(p.id)}>Cancelar pedido</button>
                    )}
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
