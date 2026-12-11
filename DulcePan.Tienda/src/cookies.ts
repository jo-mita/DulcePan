export type ConsentimientoCookies = 'todas' | 'necesarias';

const CLAVE_CONSENTIMIENTO = 'dulcepan_cookies';
const EVENTO_CONSENTIMIENTO = 'dulcepan:cookies-cambiado';
const DIAS_30 = 60 * 60 * 24 * 30;
const DIAS_180 = 60 * 60 * 24 * 180;
const HORAS_24 = 60 * 60 * 24;

export const COOKIES_OPCIONALES = ['sucursal', 'cliente', 'carritoForm', 'tema'] as const;

export function leerCookie(nombre: string): string | null {
  try {
    const prefijo = `${encodeURIComponent(nombre)}=`;
    for (const parte of document.cookie.split(';')) {
      const limpia = parte.trim();
      if (limpia.startsWith(prefijo)) return decodeURIComponent(limpia.slice(prefijo.length));
    }
    return null;
  } catch {
    return null;
  }
}

export function guardarCookie(nombre: string, valor: string, maxAgeSegundos = DIAS_30) {
  try {
    const segura = typeof location !== 'undefined' && location.protocol === 'https:' ? '; Secure' : '';
    document.cookie = `${encodeURIComponent(nombre)}=${encodeURIComponent(valor)}; Max-Age=${maxAgeSegundos}; Path=/; SameSite=Lax${segura}`;
  } catch {
    /* navegador sin cookies */
  }
}

export function borrarCookie(nombre: string) {
  try {
    document.cookie = `${encodeURIComponent(nombre)}=; Max-Age=0; Path=/; SameSite=Lax`;
  } catch {
    /* se ignora */
  }
}

export function leerConsentimientoCookies(): ConsentimientoCookies | null {
  const v = leerCookie(CLAVE_CONSENTIMIENTO);
  return v === 'todas' || v === 'necesarias' ? v : null;
}

export function guardarConsentimientoCookies(opcion: ConsentimientoCookies) {
  guardarCookie(CLAVE_CONSENTIMIENTO, opcion, DIAS_180);

  if (opcion === 'necesarias') {
    for (const c of COOKIES_OPCIONALES) {
      borrarCookie(`dulcepan_${c}`);
      try {
        localStorage.removeItem(`dulcepan:${c}`);
      } catch {
        /* se ignora */
      }
    }
  } else {
    // Promover preferencias ya elegidas en esta visita a cookies reales
    for (const c of COOKIES_OPCIONALES) {
      try {
        const previo = localStorage.getItem(`dulcepan:${c}`);
        if (previo !== null) guardarCookie(`dulcepan_${c}`, previo, DIAS_30);
      } catch {
        /* se ignora */
      }
    }
  }

  window.dispatchEvent(new CustomEvent(EVENTO_CONSENTIMIENTO, { detail: opcion }));
}

export function duracionCookiePorClave(clave: string): number {
  if (clave === 'chatId') return HORAS_24;
  if (clave === 'ultimoPedido') return 60 * 60 * 24 * 7;
  return DIAS_30;
}

export function esCookieOpcional(clave: string): boolean {
  return (COOKIES_OPCIONALES as readonly string[]).includes(clave);
}

export { EVENTO_CONSENTIMIENTO };
