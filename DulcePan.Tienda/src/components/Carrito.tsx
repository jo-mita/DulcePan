import { useEffect, useRef, useState } from 'react';
import { almacen, borrador, rd, tiendaApi } from '../api';
import { DeliveryInfo, FormaPago, ItemCarrito, Pedido, Producto, Sucursal, TipoEntrega } from '../types';

interface Props {
  abierto: boolean;
  onCerrar: () => void;
  items: ItemCarrito[];
  productos: Producto[];
  sucursales: Sucursal[];
  sucursalId: string;
  setSucursalId: (id: string) => void;
  cambiarCantidad: (productoId: string, cantidad: number) => void;
  pasarelaSimulada: boolean;
  delivery: DeliveryInfo | undefined;
  onPedidoCreado: (pedido: Pedido) => void;
}

export function Carrito({
  abierto,
  onCerrar,
  items,
  productos,
  sucursales,
  sucursalId,
  setSucursalId,
  cambiarCantidad,
  pasarelaSimulada,
  delivery,
  onPedidoCreado,
}: Props) {
  const datosGuardados = almacen.leer('cliente', { nombre: '', telefono: '', direccion: '', referencia: '' });
  const formCookie = almacen.leer('carritoForm', {
    nombre: datosGuardados.nombre ?? '',
    telefono: datosGuardados.telefono ?? '',
    tipoEntrega: 'Retiro' as TipoEntrega,
    direccion: datosGuardados.direccion ?? '',
    referencia: datosGuardados.referencia ?? '',
    nota: '',
    formaPago: 'EnLinea' as FormaPago,
  });
  const formGuardado = borrador.leer('carritoForm', formCookie);
  const [nombre, setNombre] = useState(formGuardado.nombre || formCookie.nombre || datosGuardados.nombre || '');
  const [telefono, setTelefono] = useState(formGuardado.telefono || formCookie.telefono || datosGuardados.telefono || '');
  const [tipoEntrega, setTipoEntrega] = useState<TipoEntrega>(formGuardado.tipoEntrega ?? formCookie.tipoEntrega ?? 'Retiro');
  const [direccion, setDireccion] = useState<string>(formGuardado.direccion || formCookie.direccion || datosGuardados.direccion || '');
  const [referencia, setReferencia] = useState<string>(formGuardado.referencia || formCookie.referencia || datosGuardados.referencia || '');
  const [nota, setNota] = useState(formGuardado.nota ?? formCookie.nota ?? '');
  const [formaPago, setFormaPago] = useState<FormaPago>(formGuardado.formaPago ?? formCookie.formaPago ?? 'EnLinea');

  useEffect(() => {
    const estadoForm = { nombre, telefono, tipoEntrega, direccion, referencia, nota, formaPago };
    borrador.guardar('carritoForm', estadoForm);
    almacen.guardar('carritoForm', estadoForm);
    almacen.guardar('cliente', { nombre, telefono, direccion, referencia });
  }, [nombre, telefono, tipoEntrega, direccion, referencia, nota, formaPago]);
  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const panelRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (abierto) panelRef.current?.focus();
    const esc = (e: KeyboardEvent) => e.key === 'Escape' && onCerrar();
    if (abierto) window.addEventListener('keydown', esc);
    return () => window.removeEventListener('keydown', esc);
  }, [abierto, onCerrar]);

  const subtotal = items.reduce((t, i) => t + i.precio * i.cantidad, 0);
  const sucursal = sucursales.find((s) => s.id === sucursalId);

  // Delivery: el servidor vuelve a calcular todo; esto solo es para mostrarle el total al cliente
  const hayDelivery = delivery?.activo ?? false;
  const esDelivery = hayDelivery && tipoEntrega === 'Delivery';
  const envioGratis = !!delivery && delivery.envioGratisDesde > 0 && subtotal >= delivery.envioGratisDesde;
  const envio = esDelivery && delivery ? (envioGratis ? 0 : delivery.costoEnvio) : 0;
  const total = subtotal + envio;
  const faltaMinimo = esDelivery && !!delivery && delivery.pedidoMinimo > 0 && subtotal < delivery.pedidoMinimo;
  const faltaParaGratis = esDelivery && !!delivery && delivery.envioGratisDesde > 0 && !envioGratis ? delivery.envioGratisDesde - subtotal : 0;

  const confirmar = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setEnviando(true);
    try {
      const pedido = await tiendaApi.crearPedido({
        sucursalId,
        clienteNombre: nombre,
        clienteTelefono: telefono,
        nota,
        formaPago,
        tipoEntrega: esDelivery ? 'Delivery' : 'Retiro',
        direccionEntrega: esDelivery ? direccion : '',
        referenciaEntrega: esDelivery ? referencia : '',
        items: items.map((i) => ({ productoId: i.productoId, cantidad: i.cantidad })),
      });
      almacen.guardar('cliente', { nombre, telefono, direccion, referencia });
      almacen.guardar('carritoForm', { nombre, telefono, tipoEntrega, direccion, referencia, nota: '', formaPago });
      setNota('');
      onPedidoCreado(pedido);
    } catch (err: any) {
      setError(err.message);
    } finally {
      setEnviando(false);
    }
  };

  return (
    <>
      <div className={`velo ${abierto ? 'visible' : ''}`} onClick={onCerrar} aria-hidden="true" />
      <aside
        className={`carrito ${abierto ? 'abierto' : ''}`}
        aria-label="Tu pedido"
        aria-hidden={!abierto}
        tabIndex={-1}
        ref={panelRef}
      >
        <header className="carrito-head">
          <h2>Tu pedido</h2>
          <button className="icon-btn" onClick={onCerrar} aria-label="Cerrar carrito">✕</button>
        </header>

        {items.length === 0 ? (
          <div className="carrito-vacio">
            <p>Todavía no has elegido nada.</p>
            <button className="btn btn-claro" onClick={onCerrar}>Ver el menú</button>
          </div>
        ) : (
          <form className="carrito-cuerpo" onSubmit={confirmar}>
            <ul className="carrito-items">
              {items.map((i) => {
                const disponible = productos.find((p) => p.id === i.productoId)?.disponible ?? 0;
                return (
                  <li key={i.productoId}>
                    <div className="carrito-item-info">
                      <span>{i.nombre}</span>
                      <span className="muted">{rd(i.precio)} c/u</span>
                      {i.cantidad > disponible && (
                        <span className="aviso-stock">
                          {disponible === 0 ? `Agotado en ${sucursal?.nombre}` : `Solo quedan ${disponible} en ${sucursal?.nombre}`}
                        </span>
                      )}
                    </div>
                    <div className="cantidad">
                      <button type="button" onClick={() => cambiarCantidad(i.productoId, i.cantidad - 1)} aria-label={`Quitar un ${i.nombre}`}>−</button>
                      <span aria-live="polite">{i.cantidad}</span>
                      <button
                        type="button"
                        onClick={() => cambiarCantidad(i.productoId, i.cantidad + 1)}
                        disabled={i.cantidad >= Math.min(50, disponible)}
                        aria-label={`Agregar otro ${i.nombre}`}
                      >
                        +
                      </button>
                    </div>
                    <strong className="carrito-subtotal">{rd(i.precio * i.cantidad)}</strong>
                  </li>
                );
              })}
            </ul>

            {esDelivery && (
              <div className="carrito-desglose">
                <div><span>Productos</span><span>{rd(subtotal)}</span></div>
                <div>
                  <span>Envío</span>
                  <span>{envioGratis ? <strong className="envio-gratis">¡Gratis!</strong> : rd(envio)}</span>
                </div>
              </div>
            )}
            <div className="carrito-total">
              <span>Total</span>
              <strong>{rd(total)}</strong>
            </div>
            {faltaParaGratis > 0 && (
              <p className="nota-envio">Agrega {rd(faltaParaGratis)} más y el envío es gratis.</p>
            )}

            {hayDelivery && (
              <fieldset className="formas-pago">
                <legend>¿Cómo lo quieres recibir?</legend>
                <label className={`opcion-pago ${!esDelivery ? 'activa' : ''}`}>
                  <input type="radio" name="entrega" checked={!esDelivery} onChange={() => setTipoEntrega('Retiro')} />
                  <span>
                    <strong>🏪 Retiro en sucursal</strong>
                    <small>Sin costo extra. Pasas a buscarlo cuando esté listo.</small>
                  </span>
                </label>
                <label className={`opcion-pago ${esDelivery ? 'activa' : ''}`}>
                  <input type="radio" name="entrega" checked={esDelivery} onChange={() => setTipoEntrega('Delivery')} />
                  <span>
                    <strong>🛵 Delivery a mi casa</strong>
                    <small>
                      Envío {rd(delivery!.costoEnvio)}
                      {delivery!.envioGratisDesde > 0 && ` (gratis desde ${rd(delivery!.envioGratisDesde)})`}
                      {' · '}{delivery!.tiempoEstimado}
                    </small>
                  </span>
                </label>
              </fieldset>
            )}

            <fieldset>
              <legend>{esDelivery ? '¿Desde qué sucursal sale tu pedido?' : '¿Dónde lo recoges?'}</legend>
              <div className="sucursales-opciones">
                {sucursales.map((s) => (
                  <label key={s.id} className={`opcion-pago opcion-sucursal ${s.id === sucursalId ? 'activa' : ''}`}>
                    <input type="radio" name="sucursal" value={s.id} checked={s.id === sucursalId} onChange={() => setSucursalId(s.id)} required />
                    <span>
                      <strong>{s.nombre}</strong>
                      <small>{s.direccion}</small>
                    </span>
                  </label>
                ))}
              </div>
            </fieldset>

            {esDelivery && delivery && (
              <fieldset>
                <legend>Dirección de entrega</legend>
                <p className="muted nota-zonas">Entregamos en {delivery.zonas}.</p>
                <label>
                  Dirección
                  <textarea
                    value={direccion}
                    onChange={(e) => setDireccion(e.target.value)}
                    autoComplete="street-address"
                    required
                    minLength={10}
                    maxLength={200}
                    rows={2}
                    placeholder="Calle, número, edificio/apto y sector"
                  />
                </label>
                <label>
                  Punto de referencia <span className="muted">(opcional)</span>
                  <input
                    value={referencia}
                    onChange={(e) => setReferencia(e.target.value)}
                    maxLength={150}
                    placeholder="Ej.: casa azul, frente al colmado"
                  />
                </label>
                {faltaMinimo && (
                  <p className="aviso-stock">
                    El pedido mínimo para delivery es {rd(delivery.pedidoMinimo)} en productos (te faltan {rd(delivery.pedidoMinimo - subtotal)}).
                  </p>
                )}
              </fieldset>
            )}

            <fieldset>
              <legend>Tus datos</legend>
              <label>
                Nombre
                <input value={nombre} onChange={(e) => setNombre(e.target.value)} autoComplete="name" required minLength={2} maxLength={80} />
              </label>
              <label>
                Teléfono
                <input value={telefono} onChange={(e) => setTelefono(e.target.value)} inputMode="tel" autoComplete="tel" placeholder="809-000-0000" required />
              </label>
              <label>
                Nota para la tienda <span className="muted">(opcional)</span>
                <textarea value={nota} onChange={(e) => setNota(e.target.value)} maxLength={300} rows={2} placeholder="Ej.: el pan bien tostadito" />
              </label>
            </fieldset>

            <fieldset className="formas-pago">
              <legend>¿Cómo quieres pagar?</legend>
              <label className={`opcion-pago ${formaPago === 'EnLinea' ? 'activa' : ''}`}>
                <input type="radio" name="pago" checked={formaPago === 'EnLinea'} onChange={() => setFormaPago('EnLinea')} />
                <span>
                  <strong>Pagar ahora en línea</strong>
                  <small>
                    Con tarjeta Visa, Mastercard o American Express. {esDelivery ? 'Solo lo recibes en tu puerta.' : 'Llegas, retiras y listo.'}
                  </small>
                </span>
              </label>
              <label className={`opcion-pago ${formaPago === 'EnTienda' ? 'activa' : ''}`}>
                <input type="radio" name="pago" checked={formaPago === 'EnTienda'} onChange={() => setFormaPago('EnTienda')} />
                <span>
                  <strong>{esDelivery ? 'Pagar al recibir' : 'Pagar al retirar'}</strong>
                  <small>{esDelivery ? 'Pagas cuando llegue tu pedido, en efectivo. Si puedes, ten el monto exacto.' : 'En efectivo o con tarjeta, en la sucursal.'}</small>
                </span>
              </label>
              {formaPago === 'EnLinea' && pasarelaSimulada && (
                <p className="nota-prueba">Modo de prueba: no se cobra dinero real.</p>
              )}
            </fieldset>

            {error && <p className="error" role="alert">{error}</p>}

            <button className="btn btn-grande" type="submit" disabled={enviando || faltaMinimo}>
              {enviando ? 'Enviando pedido…' : formaPago === 'EnLinea' ? `Confirmar y pagar ${rd(total)}` : `Confirmar pedido de ${rd(total)}`}
            </button>
          </form>
        )}
      </aside>
    </>
  );
}
