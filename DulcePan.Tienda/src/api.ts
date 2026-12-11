import {
  borrarCookie,
  duracionCookiePorClave,
  esCookieOpcional,
  guardarCookie,
  leerConsentimientoCookies,
  leerCookie,
} from './cookies';
import { AccionCarrito, Categoria, ChatMensaje, EstadoChat, FaqItem, FormaPago, NegocioInfo, Pedido, Producto, Sucursal, TipoEntrega } from './types';

// Dirección de la API de DulcePan. Se puede cambiar con la variable VITE_API_URL al publicar.
const API_URL: string = import.meta.env.VITE_API_URL ?? 'http://localhost:5264/api';
const API_ORIGIN = API_URL.replace(/\/api\/?$/, '');

/** Dirección completa de una foto subida desde el admin (/uploads/...). */
export const urlImagen = (url: string | null | undefined) => (url ? `${API_ORIGIN}${url}` : null);

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${API_URL}${path}`, {
      headers: { 'Content-Type': 'application/json' },
      ...options,
    });
  } catch {
    throw new Error('No pudimos conectar con la tienda. Revisa tu internet e intenta de nuevo.');
  }

  if (!response.ok) {
    const err = await response.json().catch(() => null);
    throw new Error(err?.error ?? 'Algo salió mal. Intenta de nuevo en un momento.');
  }
  return response.json();
}

export const tiendaApi = {
  info: () => request<NegocioInfo>('/tienda/info'),
  sucursales: () => request<Sucursal[]>('/tienda/sucursales'),
  categorias: () => request<Categoria[]>('/tienda/categorias'),
  productos: (sucursalId?: string) =>
    request<Producto[]>(`/tienda/productos${sucursalId ? `?sucursalId=${sucursalId}` : ''}`),

  crearPedido: (data: {
    sucursalId: string;
    clienteNombre: string;
    clienteTelefono: string;
    nota: string;
    formaPago: FormaPago;
    tipoEntrega: TipoEntrega;
    direccionEntrega: string;
    referenciaEntrega: string;
    items: { productoId: string; cantidad: number }[];
  }) => request<Pedido>('/tienda/pedidos', { method: 'POST', body: JSON.stringify(data) }),

  pedido: (codigo: string) => request<Pedido>(`/tienda/pedidos/${encodeURIComponent(codigo.trim())}`),

  // Solo viajan la marca y los últimos 4 dígitos. El número completo, la fecha y el CVV se quedan en el navegador.
  pagoSimulado: (codigo: string, aprobar: boolean, marca?: string, ultimos4?: string) =>
    request<{ aprobado: boolean; mensaje: string; pedido: Pedido }>(`/tienda/pedidos/${codigo}/pago-simulado`, {
      method: 'POST',
      body: JSON.stringify({ aprobar, marca, ultimos4 }),
    }),

  pagarEnTienda: (codigo: string) => request<Pedido>(`/tienda/pedidos/${codigo}/pagar-en-tienda`, { method: 'POST' }),

  cancelarPago: (codigo: string) => request<Pedido>(`/tienda/pedidos/${codigo}/cancelar-pago`, { method: 'POST' }),

  enviarChat: (conversacionId: string | null, clienteNombre: string, mensaje: string) =>
    request<{ conversacionId: string; estado: EstadoChat; mensajes: ChatMensaje[]; accionesCarrito: AccionCarrito[] }>(
      '/tienda/chat',
      { method: 'POST', body: JSON.stringify({ conversacionId, clienteNombre, mensaje }) }
    ),

  conversacion: (id: string) =>
    request<{ conversacionId: string; estado: EstadoChat; representanteNombre: string | null; mensajes: ChatMensaje[] }>(
      `/tienda/chat/${id}`
    ),

  pedirRepresentante: (id: string) =>
    request<{ conversacionId: string; estado: EstadoChat; representanteNombre: string | null; mensajes: ChatMensaje[] }>(
      `/tienda/chat/${id}/representante`,
      { method: 'POST' }
    ),

  faq: () => request<FaqItem[]>('/tienda/faq'),
};

/** Guardar preferencias y estado en cookies reales (y localStorage como respaldo). */
export const almacen = {
  leer<T>(clave: string, porDefecto: T): T {
    try {
      if (clave !== 'carrito') {
        const cookie = leerCookie(`dulcepan_${clave}`);
        if (cookie !== null) return JSON.parse(cookie) as T;
      }
      const v = localStorage.getItem(`dulcepan:${clave}`);
      return v ? (JSON.parse(v) as T) : porDefecto;
    } catch {
      return porDefecto;
    }
  },
  guardar(clave: string, valor: unknown) {
    try {
      const json = JSON.stringify(valor);
      if (clave === 'carrito') {
        localStorage.setItem(`dulcepan:${clave}`, json);
        return;
      }

      const consentimiento = leerConsentimientoCookies();
      if (esCookieOpcional(clave) && consentimiento === 'necesarias') {
        borrarCookie(`dulcepan_${clave}`);
        localStorage.removeItem(`dulcepan:${clave}`);
        return;
      }

      localStorage.setItem(`dulcepan:${clave}`, json);
      if (!esCookieOpcional(clave) || consentimiento === 'todas') {
        guardarCookie(`dulcepan_${clave}`, json, duracionCookiePorClave(clave));
      }
    } catch {
      /* navegador sin almacenamiento: se ignora */
    }
  },
  borrar(clave: string) {
    try {
      borrarCookie(`dulcepan_${clave}`);
      localStorage.removeItem(`dulcepan:${clave}`);
    } catch {
      /* se ignora */
    }
  },
};

export const borrador = {
  leer<T>(clave: string, porDefecto: T): T {
    try {
      const v = sessionStorage.getItem(`dulcepan:borrador:${clave}`);
      return v ? (JSON.parse(v) as T) : porDefecto;
    } catch {
      return porDefecto;
    }
  },
  guardar(clave: string, valor: unknown) {
    try {
      sessionStorage.setItem(`dulcepan:borrador:${clave}`, JSON.stringify(valor));
    } catch {
      /* se ignora */
    }
  },
  borrar(clave: string) {
    try {
      sessionStorage.removeItem(`dulcepan:borrador:${clave}`);
    } catch {
      /* se ignora */
    }
  },
};

export const rd = (n: number) =>
  `RD$ ${n.toLocaleString('en-US', { minimumFractionDigits: n % 1 === 0 ? 0 : 2, maximumFractionDigits: 2 })}`;
