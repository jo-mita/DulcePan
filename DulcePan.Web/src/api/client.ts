import {
  Abono,
  Apariencia,
  NuevoPedidoDomicilio,
  Repartidor,
  CategoriaAdmin,
  Negocio,
  ProductoAdmin,
  UsuarioAdmin,
  UsuarioSesion,
  FaqItem,
  ChatEstado,
  Cliente,
  ConversacionResumen,
  EstadoPedido,
  PedidoOnline,
  CrearVentaRequest,
  InventarioItem,
  Producto,
  ReporteDiario,
  Sucursal,
  TurnoCaja,
  VentaResponse,
} from '../types/dulcepan';

export const API_ORIGIN = 'http://localhost:5264';
const API_URL = `${API_ORIGIN}/api`;

/** Dirección completa de una imagen subida (/uploads/...). */
export const urlImagen = (url: string | null | undefined) => (url ? `${API_ORIGIN}${url}` : null);

/** Avisa a la app que la sesión terminó (por ejemplo, si un admin desactivó al usuario). */
export const EVENTO_SESION_EXPIRADA = 'dulcepan:sesion-expirada';

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${API_URL}${path}`, {
      credentials: 'include', // envía la cookie de sesión
      headers: { 'Content-Type': 'application/json' },
      ...options,
    });
  } catch {
    throw new Error('No hay conexión con el servidor de DulcePan. Revisa que la ventana "DulcePan API" esté abierta.');
  }

  if (response.status === 401 && !path.startsWith('/auth/')) {
    window.dispatchEvent(new Event(EVENTO_SESION_EXPIRADA));
    throw new Error('Tu sesión terminó. Vuelve a iniciar sesión.');
  }
  if (response.status === 403) throw new Error('No tienes permiso para hacer esto.');

  if (!response.ok) {
    const err = await response.json().catch(() => ({ error: 'Error de conexión con la API' }));
    throw new Error(err.error || `Error HTTP ${response.status}`);
  }

  return response.json();
}

export const dulcePanApi = {
  getSucursales: () => request<Sucursal[]>('/sucursales'),
  getProductos: () => request<Producto[]>('/productos'),
  crearProducto: (data: Omit<Producto, 'id' | 'activo'>) =>
    request<Producto>('/productos', {
      method: 'POST',
      body: JSON.stringify({ ...data, activo: true }),
    }),
  getInventario: () => request<InventarioItem[]>('/inventario'),
  transferirInventario: (data: {
    sucursalOrigenId: string;
    sucursalDestinoId: string;
    productoId: string;
    cantidad: number;
  }) => request<{ mensaje: string }>('/inventario/transferir', { method: 'POST', body: JSON.stringify(data) }),

  getTurnosCaja: () => request<TurnoCaja[]>('/caja/turnos'),
  abrirCaja: (data: { sucursalId: string; cajeroNombre: string; montoInicial: number }) =>
    request<{ mensaje: string }>('/caja/abrir', { method: 'POST', body: JSON.stringify(data) }),
  cerrarCaja: (data: { turnoCajaId: string; efectivoContado: number }) =>
    request<{ mensaje: string }>('/caja/cerrar', { method: 'POST', body: JSON.stringify(data) }),

  getReporteDiario: () => request<ReporteDiario>('/reportes/diario'),

  getClientes: () => request<Cliente[]>('/clientes'),
  abonarCliente: (data: {
    clienteId: string;
    sucursalId: string;
    monto: number;
    metodoPago: string;
    nota: string;
  }) => request<{ mensaje: string }>('/clientes/abonar', { method: 'POST', body: JSON.stringify(data) }),

  getVentas: () => request<VentaResponse[]>('/ventas'),
  crearVenta: (data: CrearVentaRequest) =>
    request<VentaResponse>('/ventas', {
      method: 'POST',
      body: JSON.stringify(data),
    }),
  getPendientesSync: () => request<{ pendientes: number }>('/sync/pendientes'),
  ejecutarSync: () => request<{ sincronizados: number; mensaje: string }>('/sync/ejecutar', { method: 'POST' }),

  // ---------- Pedidos de la tienda web ----------
  getPedidos: (sucursalId?: string, incluirCerrados = false) => {
    const q = new URLSearchParams();
    if (sucursalId) q.set('sucursalId', sucursalId);
    if (incluirCerrados) q.set('incluirCerrados', 'true');
    return request<PedidoOnline[]>(`/pedidos?${q.toString()}`);
  },
  cambiarEstadoPedido: (id: string, estado: EstadoPedido) =>
    request<PedidoOnline>(`/pedidos/${id}/estado`, { method: 'POST', body: JSON.stringify({ estado }) }),
  crearPedidoDomicilio: (d: NuevoPedidoDomicilio) =>
    request<PedidoOnline>('/pedidos', { method: 'POST', body: JSON.stringify(d) }),
  asignarRepartidor: (pedidoId: string, repartidorId: string) =>
    request<PedidoOnline>(`/pedidos/${pedidoId}/asignar-repartidor`, { method: 'POST', body: JSON.stringify({ repartidorId }) }),
  getRepartidores: () => request<Repartidor[]>('/repartidores'),
  crearRepartidor: (d: { nombre: string; telefono: string; activo: boolean }) =>
    request<Repartidor>('/repartidores', { method: 'POST', body: JSON.stringify(d) }),
  actualizarRepartidor: (id: string, d: { nombre: string; telefono: string; activo: boolean }) =>
    request<Repartidor>(`/repartidores/${id}`, { method: 'PUT', body: JSON.stringify(d) }),
  getAbonos: (sucursalId?: string) =>
    request<Abono[]>(`/clientes/abonos${sucursalId ? `?sucursalId=${encodeURIComponent(sucursalId)}` : ''}`),
  facturarPedido: (id: string, metodoPagoEnTienda: 'Efectivo' | 'Tarjeta' | 'Transferencia' | null) =>
    request<{ mensaje: string; numeroFactura: string; total: number }>(`/pedidos/${id}/facturar`, {
      method: 'POST',
      body: JSON.stringify({ metodoPagoEnTienda }),
    }),

  // ---------- Chat con clientes ----------
  getConversaciones: (incluirCerradas = false) =>
    request<ConversacionResumen[]>(`/chat/conversaciones${incluirCerradas ? '?incluirCerradas=true' : ''}`),
  getConversacion: (id: string) => request<ChatEstado>(`/chat/conversaciones/${id}`),
  tomarChat: (id: string, representanteNombre: string) =>
    request<ChatEstado>(`/chat/conversaciones/${id}/tomar`, { method: 'POST', body: JSON.stringify({ representanteNombre }) }),
  responderChat: (id: string, representanteNombre: string, texto: string) =>
    request<ChatEstado>(`/chat/conversaciones/${id}/responder`, {
      method: 'POST',
      body: JSON.stringify({ representanteNombre, texto }),
    }),
  devolverChatAlAsistente: (id: string) =>
    request<ChatEstado>(`/chat/conversaciones/${id}/devolver-al-asistente`, { method: 'POST' }),
  cerrarChat: (id: string) => request<ChatEstado>(`/chat/conversaciones/${id}/cerrar`, { method: 'POST' }),
};

// ---------- Sesión ----------
export const authApi = {
  yo: () => request<UsuarioSesion>('/auth/yo'),
  login: (usuario: string, contrasena: string) =>
    request<UsuarioSesion>('/auth/login', { method: 'POST', body: JSON.stringify({ usuario, contrasena }) }),
  logout: () => request<{ mensaje: string }>('/auth/logout', { method: 'POST' }),
  cambiarContrasena: (contrasenaActual: string, contrasenaNueva: string) =>
    request<UsuarioSesion>('/auth/cambiar-contrasena', {
      method: 'POST',
      body: JSON.stringify({ contrasenaActual, contrasenaNueva }),
    }),
};

// ---------- Administración (solo administradores) ----------
type GuardarProducto = {
  codigo?: string;
  nombre: string;
  categoria: string;
  precio: number;
  descuentoPorcentaje: number;
  descripcion: string;
  imagenUrl: string | null;
  visibleEnTienda: boolean;
  activo: boolean;
  stock: { sucursalId: string; stock: number }[];
};

export const adminApi = {
  categorias: () => request<CategoriaAdmin[]>('/admin/categorias'),
  crearCategoria: (d: { nombre: string; icono: string; activa: boolean }) =>
    request<CategoriaAdmin>('/admin/categorias', { method: 'POST', body: JSON.stringify(d) }),
  actualizarCategoria: (id: string, d: { nombre: string; icono: string; activa: boolean }) =>
    request<CategoriaAdmin>(`/admin/categorias/${id}`, { method: 'PUT', body: JSON.stringify(d) }),
  eliminarCategoria: (id: string) => request<{ mensaje: string }>(`/admin/categorias/${id}`, { method: 'DELETE' }),
  ordenarCategorias: (ids: string[]) =>
    request<CategoriaAdmin[]>('/admin/categorias/orden', { method: 'POST', body: JSON.stringify({ ids }) }),

  productos: () => request<ProductoAdmin[]>('/admin/productos'),
  crearProducto: (d: GuardarProducto) => request<ProductoAdmin>('/admin/productos', { method: 'POST', body: JSON.stringify(d) }),
  actualizarProducto: (id: string, d: GuardarProducto) =>
    request<ProductoAdmin>(`/admin/productos/${id}`, { method: 'PUT', body: JSON.stringify(d) }),
  /** Aplica (o quita, con 0) el mismo descuento a todos los productos de una categoría. */
  descuentoCategoria: (categoria: string, porcentaje: number) =>
    request<{ cantidad: number; mensaje: string }>('/admin/productos/descuento-categoria', {
      method: 'POST',
      body: JSON.stringify({ categoria, porcentaje }),
    }),

  subirImagen: async (archivo: File) => {
    const datos = new FormData();
    datos.append('archivo', archivo);
    let r: Response;
    try {
      r = await fetch(`${API_URL}/admin/imagenes`, { method: 'POST', credentials: 'include', body: datos });
    } catch {
      throw new Error('No hay conexión con el servidor de DulcePan.');
    }
    if (r.status === 401) {
      window.dispatchEvent(new Event(EVENTO_SESION_EXPIRADA));
      throw new Error('Tu sesión terminó.');
    }
    const json = await r.json().catch(() => ({}));
    if (!r.ok) throw new Error(json.error ?? 'No se pudo subir la imagen.');
    return json as { url: string };
  },

  apariencia: () => request<Apariencia>('/admin/apariencia'),
  guardarApariencia: (a: Apariencia) => request<Apariencia>('/admin/apariencia', { method: 'PUT', body: JSON.stringify(a) }),
  negocio: () => request<Negocio>('/admin/negocio'),
  guardarNegocio: (n: Negocio) => request<Negocio>('/admin/negocio', { method: 'PUT', body: JSON.stringify(n) }),
  faq: () => request<FaqItem[]>('/admin/faq'),
  guardarFaq: (items: FaqItem[]) => request<FaqItem[]>('/admin/faq', { method: 'PUT', body: JSON.stringify({ items }) }),

  usuarios: () => request<UsuarioAdmin[]>('/admin/usuarios'),
  crearUsuario: (d: { nombreCompleto: string; nombreUsuario: string; rol: string; contrasenaTemporal: string }) =>
    request<UsuarioAdmin>('/admin/usuarios', { method: 'POST', body: JSON.stringify(d) }),
  actualizarUsuario: (id: string, d: { nombreCompleto: string; rol: string; activo: boolean }) =>
    request<UsuarioAdmin>(`/admin/usuarios/${id}`, { method: 'PUT', body: JSON.stringify(d) }),
  restablecerContrasena: (id: string, contrasenaTemporal: string) =>
    request<UsuarioAdmin>(`/admin/usuarios/${id}/restablecer-contrasena`, {
      method: 'POST',
      body: JSON.stringify({ contrasenaTemporal }),
    }),
};