export interface Sucursal {
  id: string;
  codigo: string;
  nombre: string;
  direccion: string;
  activa: boolean;
}

export interface Producto {
  id: string;
  codigo: string;
  nombre: string;
  categoria: string;
  precio: number;
  descuentoPorcentaje: number;
  precioFinal: number;
  imagenUrl: string | null;
  stockActual: number;
  activo: boolean;
}

export interface InventarioItem {
  id: string;
  sucursalId: string;
  sucursalNombre: string;
  productoId: string;
  productoCodigo: string;
  productoNombre: string;
  categoria: string;
  imagenUrl: string | null;
  /** Lo que se cobra (ya con el descuento aplicado). */
  precio: number;
  precioOriginal: number;
  descuentoPorcentaje: number;
  stock: number;
}

export interface TurnoCaja {
  id: string;
  sucursalId: string;
  sucursalNombre: string;
  cajeroNombre: string;
  aperturaUtc: string;
  cierreUtc: string | null;
  montoInicial: number;
  ventasEfectivoSistema: number;
  ventasTarjetaSistema: number;
  ventasCreditoSistema: number;
  efectivoEsperado: number;
  efectivoContadoCierre: number;
  diferencia: number;
  abierta: boolean;
}

export interface ReporteDiario {
  fecha: string;
  consolidado: {
    totalGeneral: number;
    totalEfectivo: number;
    totalTarjeta: number;
    totalApplePay: number;
    totalCredito: number;
    totalOnline: number;
    cantidadFacturas: number;
  };
  porSucursal: {
    sucursal: string;
    cantidadVentas: number;
    efectivo: number;
    tarjeta: number;
    applePay: number;
    credito: number;
    online: number;
    total: number;
  }[];
}

export interface Cliente {
  id: string;
  nombre: string;
  telefono: string;
  limiteCredito: number;
  saldoPendiente: number;
}

export interface VentaResponse {
  id: string;
  numeroFactura: string;
  sucursalNombre: string;
  clienteNombre: string;
  metodoPago: string;
  total: number;
  sincronizada: boolean;
  fechaUtc: string;
  descuentoTotal: number;
  articulos: number;
  ultimosDigitos: string | null;
  referenciaPago: string | null;
}

export type MetodoPagoPos = 'Efectivo' | 'Tarjeta' | 'ApplePay' | 'Credito';

export interface CrearVentaRequest {
  sucursalId: string;
  clienteId: string | null;
  metodoPago: MetodoPagoPos;
  items: { productoId: string; cantidad: number }[];
  // Solo para pagos con tarjeta: se validan en el servidor y no se guardan (solo los últimos 4 dígitos)
  titular?: string;
  numeroTarjeta?: string;
  vencimiento?: string;
  cvv?: string;
}

// ---------- Tienda web: pedidos y chat ----------

export type EstadoPedido = 'Nuevo' | 'EnPreparacion' | 'Listo' | 'EnCamino' | 'Entregado' | 'Cancelado';

export interface DetallePedido {
  productoId: string;
  nombre: string;
  cantidad: number;
  precioUnitario: number;
  subtotal: number;
}

export interface PedidoOnline {
  id: string;
  codigo: string;
  sucursalId: string;
  sucursalNombre: string;
  sucursalDireccion: string;
  clienteNombre: string;
  clienteTelefono: string;
  nota: string;
  formaPago: 'EnLinea' | 'EnTienda';
  estadoPago: 'Pendiente' | 'Pagado' | 'Rechazado';
  referenciaPago: string | null;
  estado: EstadoPedido;
  total: number;
  creadoUtc: string;
  actualizadoUtc: string;
  numeroFactura: string | null;
  tipoEntrega: 'Retiro' | 'Delivery';
  direccionEntrega: string;
  referenciaEntrega: string;
  costoEnvio: number;
  detalles: DetallePedido[];
}

export type EstadoChat = 'Bot' | 'EsperandoRepresentante' | 'ConRepresentante' | 'Cerrada';

export interface ChatMensaje {
  id: string;
  autor: 'Cliente' | 'Bot' | 'Representante' | 'Sistema';
  texto: string;
  fechaUtc: string;
}

export interface ConversacionResumen {
  id: string;
  clienteNombre: string;
  estado: EstadoChat;
  representanteNombre: string | null;
  ultimoMensajeUtc: string;
  ultimoMensaje: string;
  totalMensajes: number;
}

export interface ChatEstado {
  conversacionId: string;
  estado: EstadoChat;
  representanteNombre: string | null;
  mensajes: ChatMensaje[];
}


// ---------- Sesión y administración ----------

export type Rol = 'Admin' | 'Cajero';

export interface UsuarioSesion {
  id: string;
  nombreCompleto: string;
  nombreUsuario: string;
  rol: Rol;
  debeCambiarContrasena: boolean;
}

export interface UsuarioAdmin {
  id: string;
  nombreCompleto: string;
  nombreUsuario: string;
  rol: Rol;
  activo: boolean;
  debeCambiarContrasena: boolean;
  bloqueado: boolean;
  ultimoAccesoUtc: string | null;
}

export interface CategoriaAdmin {
  id: string;
  nombre: string;
  icono: string;
  orden: number;
  activa: boolean;
  cantidadProductos: number;
}

export interface ProductoAdmin {
  id: string;
  codigo: string;
  nombre: string;
  categoria: string;
  precio: number;
  descuentoPorcentaje: number;
  precioFinal: number;
  descripcion: string;
  imagenUrl: string | null;
  activo: boolean;
  visibleEnTienda: boolean;
  stock: { sucursalId: string; sucursalNombre: string; stock: number }[];
}

export type IdPaleta = 'clasica' | 'chocolate' | 'pistacho' | 'fresa' | 'noche' | 'personalizada';

export interface Apariencia {
  portadaImagenUrl: string | null;
  paletaActiva: boolean;
  paleta: IdPaleta;
  colorPrincipal: string;
  colorAcento: string;
  colorOscuro: string;
}

export interface Negocio {
  nombre: string;
  eslogan: string;
  descripcion: string;
  telefono: string;
  whatsApp: string;
  email: string;
  horario: string;
  instagram: string;
  facebook: string;
  tikTok: string;
}
