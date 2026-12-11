export interface NegocioInfo {
  nombre: string;
  eslogan: string;
  descripcion: string;
  telefono: string;
  whatsApp: string;
  email: string;
  horario: string;
  redes: { instagram: string; facebook: string; tikTok: string };
  pasarela: { nombre: string; esSimulada: boolean };
  apariencia: Apariencia;
  delivery: DeliveryInfo;
  horarioSemanal: HorarioDia[];
  estadoTienda: 'auto' | 'abierto' | 'cerrado';
  abiertoAhora: boolean;
  /** 0 = domingo … 6 = sábado, en hora de República Dominicana */
  diaHoy: number;
}

export interface HorarioDia {
  dia: number;
  abierto: boolean;
  abre: string;
  cierra: string;
}

export interface DeliveryInfo {
  activo: boolean;
  costoEnvio: number;
  envioGratisDesde: number;
  pedidoMinimo: number;
  tiempoEstimado: string;
  zonas: string;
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

export interface Categoria {
  nombre: string;
  icono: string;
}

export interface Sucursal {
  id: string;
  codigo: string;
  nombre: string;
  direccion: string;
}

export interface Producto {
  id: string;
  codigo: string;
  nombre: string;
  categoria: string;
  precio: number;
  disponible: number;
  descripcion: string;
  imagenUrl: string | null;
}

export interface ItemCarrito {
  productoId: string;
  nombre: string;
  precio: number;
  cantidad: number;
}

export type FormaPago = 'EnLinea' | 'EnTienda';
export type TipoEntrega = 'Retiro' | 'Delivery';
export type EstadoPedido = 'Nuevo' | 'EnPreparacion' | 'Listo' | 'EnCamino' | 'Entregado' | 'Cancelado';

export interface Pedido {
  id: string;
  codigo: string;
  sucursalId: string;
  sucursalNombre: string;
  sucursalDireccion: string;
  clienteNombre: string;
  clienteTelefono: string;
  nota: string;
  formaPago: FormaPago;
  estadoPago: 'Pendiente' | 'Pagado' | 'Rechazado';
  referenciaPago: string | null;
  estado: EstadoPedido;
  total: number;
  creadoUtc: string;
  actualizadoUtc: string;
  numeroFactura: string | null;
  tipoEntrega: TipoEntrega;
  direccionEntrega: string;
  referenciaEntrega: string;
  costoEnvio: number;
  detalles: { productoId: string; nombre: string; cantidad: number; precioUnitario: number; subtotal: number }[];
}

export type EstadoChat = 'Bot' | 'EsperandoRepresentante' | 'ConRepresentante' | 'Cerrada';

export interface ChatMensaje {
  id: string;
  autor: 'Cliente' | 'Bot' | 'Representante' | 'Sistema';
  texto: string;
  fechaUtc: string;
}

export interface AccionCarrito {
  productoId: string;
  nombre: string;
  precio: number;
  cantidad: number;
}

export interface FaqItem {
  id: string;
  pregunta: string;
  respuesta: string;
  activa: boolean;
}
