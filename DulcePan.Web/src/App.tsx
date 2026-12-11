import InventarioPorSucursal from './components/InventarioPorSucursal';
import BuscadorProducto from './components/BuscadorProducto';
import { BotonTema } from './components/BotonTema';
import { useCallback, useEffect, useState } from 'react';
import { dulcePanApi, urlImagen } from './api/client';
import { ChatClientes } from './components/ChatClientes';
import { HistorialVentas } from './components/HistorialVentas';
import { DatosTarjeta, PagoModal } from './components/PagoModal';
import { PedidosOnline } from './components/PedidosOnline';
import { AdminPanel } from './components/admin/AdminPanel';
import { borrador } from './lib/borrador';
import { normalizarTexto } from './lib/texto';
import {
  Abono,
  Cliente,
  ConversacionResumen,
  PedidoOnline,
  UsuarioSesion,
  InventarioItem,
  MetodoPagoPos,
  Producto,
  ReporteDiario,
  Sucursal,
  TurnoCaja,
  VentaResponse,
} from './types/dulcepan';
import './App.css';

interface CartItem {
  productoId: string;
  nombre: string;
  precio: number;
  precioOriginal: number;
  descuentoPorcentaje: number;
  stockMax: number;
  cantidad: number;
}

interface AppProps {
  usuario: UsuarioSesion;
  onSalir: () => void;
  onCambiarContrasena: () => void;
}

export function App({ usuario, onSalir, onCambiarContrasena }: AppProps) {
  const esAdmin = usuario.rol === 'Admin';
  const [tab, setTab] = useState<'pos' | 'caja' | 'reportes' | 'inventario' | 'clientes' | 'pedidos' | 'chat' | 'historial' | 'admin'>(() => {
    const guardada = borrador.leer<string>('tab', 'pos');
    if (!esAdmin && (guardada === 'admin' || guardada === 'historial')) return 'pos';
    return guardada as 'pos';
  });
  const [sucursales, setSucursales] = useState<Sucursal[]>([]);
  const [sucursalActual, setSucursalActual] = useState<string>(() => borrador.leer('sucursalActual', ''));
  const [productos, setProductos] = useState<Producto[]>([]);
  const [inventario, setInventario] = useState<InventarioItem[]>([]);
  const [turnosCaja, setTurnosCaja] = useState<TurnoCaja[]>([]);
  const [reporte, setReporte] = useState<ReporteDiario | null>(null);
  const [clientes, setClientes] = useState<Cliente[]>([]);
  const [ventas, setVentas] = useState<VentaResponse[]>([]);
  const [pendientesSync, setPendientesSync] = useState<number>(0);

  // Punto de Venta
  const [carrito, setCarrito] = useState<CartItem[]>(() => borrador.leer('posCarrito', []));
  const [clienteId, setClienteId] = useState<string>(() => borrador.leer('posClienteId', ''));
  const [metodoPago, setMetodoPago] = useState<MetodoPagoPos>(() => borrador.leer('posMetodoPago', 'Efectivo'));
  const [pagoAbierto, setPagoAbierto] = useState(() => borrador.leer('posPagoAbierto', false) && borrador.leer<CartItem[]>('posCarrito', []).length > 0);
  const [cobrando, setCobrando] = useState(false);
  const [busquedaPos, setBusquedaPos] = useState('');
  const [categoriaPos, setCategoriaPos] = useState('');
  const [mensaje, setMensaje] = useState<{ tipo: 'ok' | 'err'; texto: string } | null>(null);

  // Caja
  const [cajeroNombre, setCajeroNombre] = useState(() => borrador.leer('cajaCajero', usuario.nombreCompleto));
  const [montoInicial, setMontoInicial] = useState<number>(() => borrador.leer('cajaMontoInicial', 2000));
  const [efectivoContado, setEfectivoContado] = useState<number>(() => borrador.leer('cajaEfectivoContado', 0));

  // Inventario y Transferencias
  const [nuevoProd, setNuevoProd] = useState({ codigo: '', nombre: '', categoria: 'Panadería', precio: 0, stockActual: 0 });
  const [transf, setTransf] = useState(() => borrador.leer('invTransf', { origenId: '', destinoId: '', productoId: '', cantidad: 1 }));

  // Abonos Clientes
  const [abono, setAbono] = useState(() => borrador.leer('clienteAbono', { clienteId: '', monto: 0, metodoPago: 'Efectivo', nota: 'Abono a cuenta' }));

  useEffect(() => borrador.guardar('tab', tab), [tab]);
  useEffect(() => { if (sucursalActual) borrador.guardar('sucursalActual', sucursalActual); }, [sucursalActual]);
  useEffect(() => borrador.guardar('posCarrito', carrito), [carrito]);
  useEffect(() => borrador.guardar('posClienteId', clienteId), [clienteId]);
  useEffect(() => borrador.guardar('posMetodoPago', metodoPago), [metodoPago]);
  useEffect(() => borrador.guardar('posPagoAbierto', pagoAbierto), [pagoAbierto]);
  useEffect(() => borrador.guardar('cajaCajero', cajeroNombre), [cajeroNombre]);
  useEffect(() => borrador.guardar('cajaMontoInicial', montoInicial), [montoInicial]);
  useEffect(() => borrador.guardar('cajaEfectivoContado', efectivoContado), [efectivoContado]);
  useEffect(() => borrador.guardar('invTransf', transf), [transf]);
  useEffect(() => borrador.guardar('clienteAbono', abono), [abono]);

  useEffect(() => {
    if (!mensaje || mensaje.tipo !== 'ok') return;
    const t = setTimeout(() => setMensaje(null), 10_000);
    return () => clearTimeout(t);
  }, [mensaje]);
  const [abonos, setAbonos] = useState<Abono[]>([]);
  // Historial de abonos de la sucursal elegida (RF-14 / RF-01)
  useEffect(() => {
    if (!sucursalActual) return;
    dulcePanApi.getAbonos(sucursalActual).then(setAbonos).catch(() => setAbonos([]));
  }, [sucursalActual, clientes]);

  // Tienda web: pedidos y chat (se actualizan solos cada 5 segundos)
  const [pedidosOnline, setPedidosOnline] = useState<PedidoOnline[]>([]);
  const [conversaciones, setConversaciones] = useState<ConversacionResumen[]>([]);
  const [verTodasSucursales, setVerTodasSucursales] = useState(true);
  const [verPedidosCerrados, setVerPedidosCerrados] = useState(
    () => borrador.leer('pedidosVerEntregados', false) || borrador.leer('pedidosVerCancelados', false)
  );

  const cargarTiendaWeb = useCallback(async () => {
    try {
      const [peds, convs] = await Promise.all([
        dulcePanApi.getPedidos(verTodasSucursales ? undefined : sucursalActual || undefined, verPedidosCerrados),
        dulcePanApi.getConversaciones(),
      ]);
      setPedidosOnline(peds);
      setConversaciones(convs);
    } catch {
      /* si la API no responde, se reintenta en el próximo ciclo */
    }
  }, [sucursalActual, verTodasSucursales, verPedidosCerrados]);

  useEffect(() => {
    if (!sucursalActual) return;
    cargarTiendaWeb();
    const t = setInterval(cargarTiendaWeb, 5000);
    return () => clearInterval(t);
  }, [cargarTiendaWeb, sucursalActual]);

  const pedidosNuevos = pedidosOnline.filter((p) => p.estado === 'Nuevo').length;
  const chatsEsperando = conversaciones.filter((c) => c.estado === 'EsperandoRepresentante').length;

  const cargarTodo = async () => {
    try {
      const [sucData, prodData, invData, cajaData, repData, cliData, venData, syncData] = await Promise.all([
        dulcePanApi.getSucursales(),
        dulcePanApi.getProductos(),
        dulcePanApi.getInventario(),
        dulcePanApi.getTurnosCaja(),
        dulcePanApi.getReporteDiario(),
        dulcePanApi.getClientes(),
        dulcePanApi.getVentas(),
        dulcePanApi.getPendientesSync(),
      ]);
      setSucursales(sucData);
      if (!sucursalActual && sucData.length > 0) setSucursalActual(sucData[0].id);
      setProductos(prodData);
      setInventario(invData);
      setTurnosCaja(cajaData);
      setReporte(repData);
      setClientes(cliData);
      setVentas(venData);
      setPendientesSync(syncData.pendientes);
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  useEffect(() => {
    cargarTodo();
  }, []);

  const inventarioSucursalActual = inventario.filter((i) => i.sucursalId === sucursalActual);
  const cajaAbiertaActual = turnosCaja.find((t) => t.sucursalId === sucursalActual && t.abierta);

  const agregarAlCarrito = (item: InventarioItem) => {
    setCarrito((prev) => {
      const existe = prev.find((i) => i.productoId === item.productoId);
      if (existe) {
        if (existe.cantidad + 1 > item.stock) return prev;
        return prev.map((i) =>
          i.productoId === item.productoId ? { ...i, cantidad: i.cantidad + 1 } : i
        );
      }
      return [
        ...prev,
        {
          productoId: item.productoId,
          nombre: item.productoNombre,
          precio: item.precio,
          precioOriginal: item.precioOriginal ?? item.precio,
          descuentoPorcentaje: item.descuentoPorcentaje ?? 0,
          stockMax: item.stock,
          cantidad: 1,
        },
      ];
    });
  };

  const totalCarrito = carrito.reduce((acc, i) => acc + i.precio * i.cantidad, 0);
  const ahorroCarrito = carrito.reduce((acc, i) => acc + Math.max(0, i.precioOriginal - i.precio) * i.cantidad, 0);

  // Categorías y búsqueda del catálogo del POS (con 50+ productos hace falta filtrar)
  const categoriasPos = Array.from(new Set(inventarioSucursalActual.map((i) => i.categoria).filter(Boolean))).sort();
  const terminoPos = normalizarTexto(busquedaPos.trim());
  const catalogoPos = inventarioSucursalActual.filter(
    (i) =>
      (!categoriaPos || i.categoria === categoriaPos) &&
      (!terminoPos || normalizarTexto(`${i.productoNombre} ${i.productoCodigo} ${i.categoria}`).includes(terminoPos))
  );

  const procesarVenta = async (tarjeta?: DatosTarjeta) => {
    setMensaje(null);
    setCobrando(true);
    try {
      const res = await dulcePanApi.crearVenta({
        sucursalId: sucursalActual,
        clienteId: clienteId || null,
        metodoPago,
        items: carrito.map((c) => ({ productoId: c.productoId, cantidad: c.cantidad })),
        ...(tarjeta ?? {}),
      });
      setCarrito([]);
      setPagoAbierto(false);
      borrador.borrar('pagoModalTitular');
      const metodo = res.metodoPago === 'Tarjeta' && res.ultimosDigitos ? `Tarjeta •••• ${res.ultimosDigitos}` : res.metodoPago === 'ApplePay' ? 'Apple Pay' : res.metodoPago;
      setMensaje({
        tipo: 'ok',
        texto:
          `Factura ${res.numeroFactura} registrada por RD$ ${res.total.toFixed(2)} (${metodo})` +
          (res.referenciaPago ? ` · Referencia: ${res.referenciaPago}` : '') +
          (res.descuentoTotal > 0 ? ` · Ahorro del cliente: RD$ ${res.descuentoTotal.toFixed(2)}` : ''),
      });
      await cargarTodo();
    } catch (err: any) {
      // Si el pago con tarjeta falla (p. ej. número inválido), la ventana sigue abierta para corregirlo
      setMensaje({ tipo: 'err', texto: err.message });
      setPagoAbierto(false);
    } finally {
      setCobrando(false);
    }
  };

  /** Efectivo y crédito se registran directo; tarjeta y Apple Pay abren la ventana de cobro. */
  const iniciarCobro = () => {
    if (metodoPago === 'Tarjeta' || metodoPago === 'ApplePay') setPagoAbierto(true);
    else procesarVenta();
  };

  const handleAbrirCaja = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const res = await dulcePanApi.abrirCaja({ sucursalId: sucursalActual, cajeroNombre, montoInicial });
      setMensaje({ tipo: 'ok', texto: res.mensaje });
      await cargarTodo();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  const handleCerrarCaja = async (turnoId: string) => {
    try {
      const res = await dulcePanApi.cerrarCaja({ turnoCajaId: turnoId, efectivoContado });
      setEfectivoContado(0);
      setMensaje({ tipo: 'ok', texto: res.mensaje });
      await cargarTodo();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  const handleTransferir = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!transf.productoId) {
      setMensaje({ tipo: 'err', texto: 'Busca y selecciona un producto de la lista.' });
      return;
    }
    try {
      const res = await dulcePanApi.transferirInventario({
        sucursalOrigenId: transf.origenId,
        sucursalDestinoId: transf.destinoId,
        productoId: transf.productoId,
        cantidad: transf.cantidad,
      });
      setTransf((t) => ({ ...t, productoId: '', cantidad: 1 }));
      setMensaje({ tipo: 'ok', texto: res.mensaje });
      await cargarTodo();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  const handleAbonar = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const res = await dulcePanApi.abonarCliente({
        clienteId: abono.clienteId,
        sucursalId: sucursalActual,
        monto: abono.monto,
        metodoPago: abono.metodoPago,
        nota: abono.nota,
      });
      setAbono({ clienteId: '', monto: 0, metodoPago: 'Efectivo', nota: 'Abono a cuenta' });
      setMensaje({ tipo: 'ok', texto: res.mensaje });
      await cargarTodo();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  return (
    <div>
      <header className="navbar">
        <h1 className="navbar-marca">
          <img className="navbar-logo" src="/logo-dulcepan.png" alt="" aria-hidden="true" />
          DulcePan — Gestión Integral
        </h1>
        <div className="nav-controls">
          <select
            style={{ marginBottom: 0, width: 'auto' }}
            value={sucursalActual}
            onChange={(e) => {
              setSucursalActual(e.target.value);
              setCarrito([]);
            }}
          >
            {sucursales.map((s) => (
              <option key={s.id} value={s.id}>
                Sucursal: {s.nombre}
              </option>
            ))}
          </select>

          <button
            className="btn btn-sync"
            onClick={async () => {
              const res = await dulcePanApi.ejecutarSync();
              setMensaje({ tipo: 'ok', texto: res.mensaje });
              await cargarTodo();
            }}
          >
            🔄 Sincronizar ({pendientesSync})
          </button>

          <BotonTema />

          <div className="usuario-menu">
            <span className="usuario-nombre">
              👤 {usuario.nombreCompleto} <small>({esAdmin ? 'Administrador' : 'Cajero'})</small>
            </span>
            <button className="btn-nav" onClick={onCambiarContrasena}>Contraseña</button>
            <button className="btn-nav" onClick={onSalir}>Cerrar sesión</button>
          </div>
        </div>
      </header>

      <nav className="tabs">
        <button className={`tab-btn ${tab === 'pos' ? 'active' : ''}`} onClick={() => setTab('pos')}>
          1. Ventas (POS)
        </button>
        <button className={`tab-btn ${tab === 'caja' ? 'active' : ''}`} onClick={() => setTab('caja')}>
          2. Control de Caja
        </button>
        <button className={`tab-btn ${tab === 'reportes' ? 'active' : ''}`} onClick={() => setTab('reportes')}>
          3. Reportes Diarios
        </button>
        <button className={`tab-btn ${tab === 'inventario' ? 'active' : ''}`} onClick={() => setTab('inventario')}>
          4. Inventario y Transferencias
        </button>
        <button className={`tab-btn ${tab === 'clientes' ? 'active' : ''}`} onClick={() => setTab('clientes')}>
          5. Cuentas por Cobrar
        </button>
        <button className={`tab-btn ${tab === 'pedidos' ? 'active' : ''}`} onClick={() => setTab('pedidos')}>
          6. Pedidos Online {pedidosNuevos > 0 && <span className="tab-badge">{pedidosNuevos}</span>}
        </button>
        <button className={`tab-btn ${tab === 'chat' ? 'active' : ''}`} onClick={() => setTab('chat')}>
          7. Chat Clientes {chatsEsperando > 0 && <span className="tab-badge">{chatsEsperando}</span>}
        </button>
        {esAdmin && (
          <button className={`tab-btn tab-historial ${tab === 'historial' ? 'active' : ''}`} onClick={() => setTab('historial')}>
            🧾 Historial de Ventas
          </button>
        )}
        {esAdmin && (
          <button className={`tab-btn tab-admin ${tab === 'admin' ? 'active' : ''}`} onClick={() => setTab('admin')}>
            ⚙️ Administración
          </button>
        )}
      </nav>

      <main className={`container ${tab === 'pos' ? 'container-pos' : tab === 'inventario' ? 'container-inv' : ''}`}>
        {mensaje && (
          <div className={`alert ${mensaje.tipo === 'ok' ? 'alert-success' : ''}`}>
            {mensaje.texto}
          </div>
        )}

        {/* TAB 1: PUNTO DE VENTA (con las fotos, descuentos y cobro de la app de escritorio) */}
        {tab === 'pos' && (
          <div className="pos-layout">
            <div className="card pos-productos">
              <h3>Productos en Sucursal</h3>
              {!cajaAbiertaActual && (
                <div className="alert">
                  ⚠️ La caja de esta sucursal está cerrada. Ve a la pestaña <strong>2. Control de Caja</strong> para abrir turno antes de vender.
                </div>
              )}

              <div className="pos-filtros">
                <input
                  placeholder="Buscar producto…"
                  value={busquedaPos}
                  onChange={(e) => setBusquedaPos(e.target.value)}
                  aria-label="Buscar producto"
                />
                <div className="chips" role="tablist" aria-label="Categorías">
                  <button className={`chip ${categoriaPos === '' ? 'activa' : ''}`} onClick={() => setCategoriaPos('')}>Todo</button>
                  {categoriasPos.map((c) => (
                    <button key={c} className={`chip ${categoriaPos === c ? 'activa' : ''}`} onClick={() => setCategoriaPos(c)}>
                      {c}
                    </button>
                  ))}
                </div>
              </div>

              <div className="product-grid">
                {catalogoPos.map((item) => {
                  const foto = urlImagen(item.imagenUrl);
                  const conDescuento = (item.descuentoPorcentaje ?? 0) > 0;
                  return (
                    <div key={item.id} className="product-card">
                      <div className="product-foto">
                        {foto ? <img src={foto} alt={item.productoNombre} loading="lazy" /> : <span aria-hidden="true">🥖</span>}
                        {conDescuento && <span className="badge-descuento">-{Number(item.descuentoPorcentaje).toFixed(0)}%</span>}
                      </div>
                      <div>
                        <strong>{item.productoNombre}</strong>
                        <p style={{ margin: '0.25rem 0', fontSize: '0.85rem', color: '#64748b' }}>
                          Stock en sucursal: {item.stock} u.
                        </p>
                        <p className="precio-pos">
                          {conDescuento && <s className="precio-tachado">RD$ {item.precioOriginal.toFixed(2)}</s>}
                          RD$ {item.precio.toFixed(2)}
                        </p>
                      </div>
                      <button
                        className="btn"
                        disabled={item.stock <= 0 || !cajaAbiertaActual}
                        onClick={() => agregarAlCarrito(item)}
                      >
                        + Agregar
                      </button>
                    </div>
                  );
                })}
                {catalogoPos.length === 0 && <p className="muted">No hay productos con ese filtro.</p>}
              </div>
            </div>

            <div className="card factura-card">
              <h3>Factura Actual</h3>
              {carrito.length === 0 ? (
                <p style={{ color: '#64748b' }}>Agrega productos para facturar.</p>
              ) : (
                <table>
                  <thead>
                    <tr>
                      <th>Producto</th>
                      <th>Cant.</th>
                      <th>Precio</th>
                      <th>Subtotal</th>
                      <th></th>
                    </tr>
                  </thead>
                  <tbody>
                    {carrito.map((c) => (
                      <tr key={c.productoId}>
                        <td>{c.nombre}</td>
                        <td>{c.cantidad}</td>
                        <td>
                          {c.precioOriginal > c.precio && <s className="precio-tachado">{c.precioOriginal.toFixed(2)}</s>}
                          {c.precio.toFixed(2)}
                        </td>
                        <td>RD$ {(c.precio * c.cantidad).toFixed(2)}</td>
                        <td>
                          <button
                            className="btn btn-danger"
                            onClick={() => setCarrito((p) => p.filter((x) => x.productoId !== c.productoId))}
                          >
                            X
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}

              <div style={{ marginTop: '1rem' }}>
                <label>Cliente:</label>
                <select value={clienteId} onChange={(e) => setClienteId(e.target.value)}>
                  <option value="">Consumidor Final</option>
                  {clientes.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.nombre} (Deuda: RD$ {c.saldoPendiente.toFixed(2)})
                    </option>
                  ))}
                </select>

                <label>Método de Pago:</label>
                <select value={metodoPago} onChange={(e) => setMetodoPago(e.target.value as MetodoPagoPos)}>
                  <option value="Efectivo">Efectivo</option>
                  <option value="Tarjeta">💳 Tarjeta</option>
                  <option value="ApplePay">🍎 Apple Pay</option>
                  <option value="Credito">Crédito (Fiado)</option>
                </select>

                <h3 className="total-pos">Total: RD$ {totalCarrito.toFixed(2)}</h3>
                {ahorroCarrito > 0 && <p className="texto-ahorro">Ahorras RD$ {ahorroCarrito.toFixed(2)} con descuentos</p>}
                <button
                  className="btn btn-ok"
                  style={{ width: '100%' }}
                  disabled={carrito.length === 0 || !cajaAbiertaActual || cobrando}
                  onClick={iniciarCobro}
                >
                  {metodoPago === 'Tarjeta' || metodoPago === 'ApplePay' ? 'Cobrar' : 'Registrar Venta'}
                </button>
              </div>
            </div>
          </div>
        )}

        {pagoAbierto && (metodoPago === 'Tarjeta' || metodoPago === 'ApplePay') && (
          <PagoModal
            metodo={metodoPago}
            total={totalCarrito}
            procesando={cobrando}
            onCancelar={() => setPagoAbierto(false)}
            onCobrar={(t) => procesarVenta(t)}
          />
        )}

        {/* HISTORIAL DE VENTAS (de la app de escritorio, solo administradores) */}
        {tab === 'historial' && esAdmin && <HistorialVentas ventas={ventas} />}

        {/* TAB 2: CONTROL DE CAJA Y CUADRES (HU 2 / Req 6) */}
        {tab === 'caja' && (
          <div className="grid-2">
            <div className="card">
              <h3>Estado de Caja en Sucursal Actual</h3>
              {cajaAbiertaActual ? (
                <div>
                  <p><strong>Cajero(a):</strong> {cajaAbiertaActual.cajeroNombre}</p>
                  <p><strong>Fondo Inicial:</strong> RD$ {cajaAbiertaActual.montoInicial.toFixed(2)}</p>
                  <p><strong>Ventas Efectivo (Sistema):</strong> RD$ {cajaAbiertaActual.ventasEfectivoSistema.toFixed(2)}</p>
                  <p><strong>Ventas Tarjeta / Apple Pay:</strong> RD$ {cajaAbiertaActual.ventasTarjetaSistema.toFixed(2)}</p>
                  <p><strong>Ventas Crédito:</strong> RD$ {cajaAbiertaActual.ventasCreditoSistema.toFixed(2)}</p>
                  <hr />
                  <h4>Efectivo Esperado en Gaveta: RD$ {cajaAbiertaActual.efectivoEsperado.toFixed(2)}</h4>
                  <label>Efectivo Físico Contado al Cerrar (RD$):</label>
                  <input
                    type="number"
                    step="0.01"
                    value={efectivoContado || ''}
                    onChange={(e) => setEfectivoContado(parseFloat(e.target.value))}
                  />
                  <button className="btn" onClick={() => handleCerrarCaja(cajaAbiertaActual.id)}>
                    Cerrar Turno y Calcular Diferencia
                  </button>
                </div>
              ) : (
                <form onSubmit={handleAbrirCaja}>
                  <label>Nombre del Cajero(a):</label>
                  <input value={cajeroNombre} onChange={(e) => setCajeroNombre(e.target.value)} required />
                  <label>Monto Inicial en Caja (RD$):</label>
                  <input
                    type="number"
                    step="0.01"
                    value={montoInicial}
                    onChange={(e) => setMontoInicial(parseFloat(e.target.value))}
                    required
                  />
                  <button className="btn" type="submit">Abrir Caja en esta Sucursal</button>
                </form>
              )}
            </div>

            <div className="card">
              <h3>Historial de Cierres y Descuadres</h3>
              <table>
                <thead>
                  <tr>
                    <th>Sucursal</th>
                    <th>Cajero</th>
                    <th>Esperado</th>
                    <th>Contado</th>
                    <th>Diferencia</th>
                  </tr>
                </thead>
                <tbody>
                  {turnosCaja.map((t) => (
                    <tr key={t.id}>
                      <td>{t.sucursalNombre}</td>
                      <td>{t.cajeroNombre}</td>
                      <td>RD$ {t.efectivoEsperado.toFixed(2)}</td>
                      <td>{t.abierta ? 'Abierta' : `RD$ ${t.efectivoContadoCierre.toFixed(2)}`}</td>
                      <td style={{ color: t.diferencia < 0 ? '#dc2626' : '#059669', fontWeight: 700 }}>
                        {t.abierta ? '-' : `RD$ ${t.diferencia.toFixed(2)}`}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {/* TAB 3: REPORTES FINANCIEROS DIARIOS (HU 3 / Req 2) */}
        {tab === 'reportes' && reporte && (
          <div>
            <div className="card" style={{ marginBottom: '1.5rem' }}>
              <h3>Consolidado General del Día ({reporte.fecha})</h3>
              <div style={{ display: 'flex', gap: '2rem', flexWrap: 'wrap' }}>
                <div><strong>Total General:</strong> RD$ {reporte.consolidado.totalGeneral.toFixed(2)}</div>
                <div><strong>Efectivo:</strong> RD$ {reporte.consolidado.totalEfectivo.toFixed(2)}</div>
                <div><strong>Tarjeta:</strong> RD$ {reporte.consolidado.totalTarjeta.toFixed(2)}</div>
                <div><strong>Apple Pay:</strong> RD$ {(reporte.consolidado.totalApplePay ?? 0).toFixed(2)}</div>
                <div><strong>Crédito:</strong> RD$ {reporte.consolidado.totalCredito.toFixed(2)}</div>
                <div><strong>En línea:</strong> RD$ {(reporte.consolidado.totalOnline ?? 0).toFixed(2)}</div>
                <div><strong>Transferencia:</strong> RD$ {(reporte.consolidado.totalTransferencia ?? 0).toFixed(2)}</div>
                <div><strong>Facturas Emitidas:</strong> {reporte.consolidado.cantidadFacturas}</div>
              </div>
            </div>

            <div className="card">
              <h3>Desglose Diario por Sucursal</h3>
              <table>
                <thead>
                  <tr>
                    <th>Sucursal</th>
                    <th>Facturas</th>
                    <th>Efectivo</th>
                    <th>Tarjeta</th>
                    <th>Apple Pay</th>
                    <th>Crédito</th>
                    <th>En línea</th>
                    <th>Transferencia</th>
                    <th>Total Sucursal</th>
                  </tr>
                </thead>
                <tbody>
                  {reporte.porSucursal.map((s) => (
                    <tr key={s.sucursal} className={s.sucursal === sucursales.find((x) => x.id === sucursalActual)?.nombre ? 'fila-activa' : ''}>
                      <td><strong>{s.sucursal}</strong>{s.sucursal === sucursales.find((x) => x.id === sucursalActual)?.nombre && <span className="badge badge-ok" style={{ marginLeft: 6 }}>Activa</span>}</td>
                      <td>{s.cantidadVentas}</td>
                      <td>RD$ {s.efectivo.toFixed(2)}</td>
                      <td>RD$ {s.tarjeta.toFixed(2)}</td>
                      <td>RD$ {(s.applePay ?? 0).toFixed(2)}</td>
                      <td>RD$ {s.credito.toFixed(2)}</td>
                      <td>RD$ {(s.online ?? 0).toFixed(2)}</td>
                      <td>RD$ {(s.transferencia ?? 0).toFixed(2)}</td>
                      <td><strong>RD$ {s.total.toFixed(2)}</strong></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {/* TAB 4: INVENTARIO CENTRALIZADO Y TRANSFERENCIAS (HU 5 y HU 6) */}
        {tab === 'inventario' && (() => {
          const stockOrigen = transf.origenId && transf.productoId
            ? inventario.find((i) => i.sucursalId === transf.origenId && i.productoId === transf.productoId)?.stock ?? 0
            : null;
          const stockDestino = transf.destinoId && transf.productoId
            ? inventario.find((i) => i.sucursalId === transf.destinoId && i.productoId === transf.productoId)?.stock ?? 0
            : null;
          const mismasSucursales = Boolean(transf.origenId && transf.destinoId && transf.origenId === transf.destinoId);
          const excedeStock = stockOrigen !== null && transf.cantidad > stockOrigen;

          return (
            <div className="grid-inventario">
              <InventarioPorSucursal
                inventario={inventario}
                sucursales={sucursales}
                sucursalInicial={sucursalActual}
                onTransferirProducto={(productoId, origenId, destinoId) => {
                  setTransf((t) => ({
                    ...t,
                    productoId,
                    origenId: origenId ?? t.origenId,
                    destinoId: destinoId ?? (origenId && t.destinoId === origenId ? '' : t.destinoId),
                    cantidad: 1,
                  }));
                }}
              />

              <div className="card transf-card">
                <h3>Transferir entre sucursales</h3>
                <p className="muted" style={{ marginTop: '-0.35rem' }}>
                  Mueve mercancía de una tienda a otra o pulsa <strong>⇄</strong> en cualquier producto.
                </p>
                <form onSubmit={handleTransferir}>
                  <div className="transf-sucursales-head">
                    <label style={{ margin: 0 }}>Sucursal Origen:</label>
                    <button
                      type="button"
                      className="btn-link"
                      title="Intercambiar origen y destino"
                      onClick={() => setTransf((t) => ({ ...t, origenId: t.destinoId, destinoId: t.origenId }))}
                    >
                      ⇅ Intercambiar
                    </button>
                  </div>
                  <select value={transf.origenId} onChange={(e) => setTransf({ ...transf, origenId: e.target.value })} required>
                    <option value="">Seleccionar origen...</option>
                    {sucursales.map((s) => <option key={s.id} value={s.id}>{s.nombre}</option>)}
                  </select>

                  <label>Sucursal Destino:</label>
                  <select value={transf.destinoId} onChange={(e) => setTransf({ ...transf, destinoId: e.target.value })} required>
                    <option value="">Seleccionar destino...</option>
                    {sucursales.map((s) => <option key={s.id} value={s.id}>{s.nombre}</option>)}
                  </select>

                  <label>Producto:</label>
                  <BuscadorProducto
                    productos={productos}
                    value={transf.productoId}
                    onChange={(productoId) => setTransf({ ...transf, productoId })}
                    stockPorProducto={
                      transf.origenId
                        ? new Map(inventario.filter((i) => i.sucursalId === transf.origenId).map((i) => [i.productoId, i.stock]))
                        : undefined
                    }
                  />

                  {transf.productoId && (stockOrigen !== null || stockDestino !== null) && (
                    <div className="transf-preview">
                      {stockOrigen !== null && (
                        <span>
                          Origen: <strong>{stockOrigen} u.</strong>
                        </span>
                      )}
                      {stockDestino !== null && (
                        <span>
                          Destino: <strong>{stockDestino} u.</strong>
                        </span>
                      )}
                    </div>
                  )}

                  <label>Cantidad:</label>
                  <input
                    type="number"
                    min={1}
                    max={stockOrigen !== null && stockOrigen > 0 ? stockOrigen : undefined}
                    value={Number.isNaN(transf.cantidad) ? '' : transf.cantidad}
                    onChange={(e) => setTransf({ ...transf, cantidad: parseInt(e.target.value, 10) || 1 })}
                    required
                  />

                  {mismasSucursales && (
                    <p className="muted" style={{ color: '#dc2626', marginTop: '-0.25rem' }}>
                      Origen y destino deben ser sucursales distintas.
                    </p>
                  )}
                  {excedeStock && (
                    <p className="muted" style={{ color: '#dc2626', marginTop: '-0.25rem' }}>
                      Solo hay {stockOrigen} unidad(es) en la sucursal de origen.
                    </p>
                  )}

                  <button
                    className="btn"
                    style={{ width: '100%' }}
                    type="submit"
                    disabled={mismasSucursales || excedeStock}
                  >
                    Transferir Stock
                  </button>
                </form>
              </div>
            </div>
          );
        })()}

        {/* TAB 5: CUENTAS POR COBRAR Y ABONOS (HU 4 / Req 3) */}
        {tab === 'clientes' && (
          <div className="grid-2">
            <div className="card">
              <h3>Estado de Cuentas por Cobrar</h3>
              <table>
                <thead>
                  <tr>
                    <th>Cliente</th>
                    <th>Límite</th>
                    <th>Deuda Pendiente</th>
                  </tr>
                </thead>
                <tbody>
                  {clientes.map((c) => (
                    <tr key={c.id}>
                      <td><strong>{c.nombre}</strong></td>
                      <td>RD$ {c.limiteCredito.toFixed(2)}</td>
                      <td style={{ color: c.saldoPendiente > 0 ? '#dc2626' : '#059669', fontWeight: 700 }}>
                        RD$ {c.saldoPendiente.toFixed(2)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="card">
              <h3>Registrar Pago / Abono de Cliente</h3>
              <form onSubmit={handleAbonar}>
                <label>Cliente:</label>
                <select value={abono.clienteId} onChange={(e) => setAbono({ ...abono, clienteId: e.target.value })} required>
                  <option value="">Seleccionar cliente...</option>
                  {clientes.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.nombre} (Debe: RD$ {c.saldoPendiente.toFixed(2)})
                    </option>
                  ))}
                </select>

                <label>Monto a Abonar (RD$):</label>
                <input
                  type="number"
                  step="0.01"
                  value={abono.monto || ''}
                  onChange={(e) => setAbono({ ...abono, monto: parseFloat(e.target.value) })}
                  required
                />

                <label htmlFor="abono-metodo">Forma de pago:</label>
                <select id="abono-metodo" value={abono.metodoPago} onChange={(e) => setAbono({ ...abono, metodoPago: e.target.value })}>
                  <option value="Efectivo">Efectivo</option>
                  <option value="Transferencia">Transferencia</option>
                </select>

                <label>Nota:</label>
                <input value={abono.nota} onChange={(e) => setAbono({ ...abono, nota: e.target.value })} />

                <button className="btn" type="submit">Aplicar Abono</button>
              </form>
            </div>

            <div className="card ancho-grid">
              <h3>Abonos registrados en {sucursales.find((s) => s.id === sucursalActual)?.nombre ?? 'esta sucursal'}</h3>
              {abonos.length === 0 ? (
                <p className="muted">Todavía no hay abonos en esta sucursal.</p>
              ) : (
                <table>
                  <thead>
                    <tr>
                      <th>Fecha</th>
                      <th>Cliente</th>
                      <th>Monto</th>
                      <th>Forma de pago</th>
                      <th>Nota</th>
                    </tr>
                  </thead>
                  <tbody>
                    {abonos.map((a) => (
                      <tr key={a.id}>
                        <td>{new Date(a.fechaUtc).toLocaleString('es-DO', { dateStyle: 'short', timeStyle: 'short' })}</td>
                        <td><strong>{a.clienteNombre}</strong></td>
                        <td>RD$ {a.monto.toFixed(2)}</td>
                        <td>{a.metodoPago}</td>
                        <td>{a.nota || '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </div>
          </div>
        )}

        {/* TAB 6: PEDIDOS DE LA TIENDA WEB */}
        {tab === 'pedidos' && (
          <PedidosOnline
            pedidos={pedidosOnline}
            sucursales={sucursales}
            sucursalActual={sucursalActual}
            turnosCaja={turnosCaja}
            inventario={inventario}
            verTodas={verTodasSucursales}
            setVerTodas={setVerTodasSucursales}
            verCerrados={verPedidosCerrados}
            setVerCerrados={setVerPedidosCerrados}
            onCambio={async () => {
              await Promise.all([cargarTodo(), cargarTiendaWeb()]);
            }}
            setMensaje={setMensaje}
          />
        )}

        {/* ADMINISTRACIÓN DE LA TIENDA WEB (solo administradores) */}
        {tab === 'admin' && esAdmin && (
          <AdminPanel usuarioId={usuario.id} sucursales={sucursales} onCambioCatalogo={cargarTodo} setMensaje={setMensaje} />
        )}

        {/* TAB 7: CHAT CON CLIENTES (cuando piden un representante) */}
        {tab === 'chat' && (
          <ChatClientes
            conversaciones={conversaciones}
            representanteNombre={cajeroNombre}
            setRepresentanteNombre={setCajeroNombre}
            onCambio={cargarTiendaWeb}
            setMensaje={setMensaje}
          />
        )}
      </main>
    </div>
  );
}