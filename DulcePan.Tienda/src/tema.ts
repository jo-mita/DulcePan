import { useCallback, useEffect, useState } from 'react';
import { borrarCookie, guardarCookie, leerConsentimientoCookies, leerCookie } from './cookies';

export type Tema = 'claro' | 'oscuro';

/** Misma clave y formato que el helper `almacen` de api.ts (prefijo `dulcepan:` + JSON). */
const CLAVE = 'dulcepan:tema';
const COOKIE_TEMA = 'dulcepan_tema';
const DIAS_365 = 60 * 60 * 24 * 365;
/** Color de la barra del navegador (<meta name="theme-color">) en cada tema. */
const COLOR_BARRA: Record<Tema, string> = { claro: '#0E6E74', oscuro: '#17120f' };

const preferidoPorSistema = (): Tema =>
  typeof window !== 'undefined' && window.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'oscuro' : 'claro';

/** Tema que eligió el cliente, o null si todavía no eligió (entonces se sigue al sistema). */
export function temaGuardado(): Tema | null {
  try {
    const cookie = leerCookie(COOKIE_TEMA);
    const v = cookie ?? localStorage.getItem(CLAVE);
    const t = v ? (JSON.parse(v) as unknown) : null;
    return t === 'oscuro' || t === 'claro' ? t : null;
  } catch {
    return null;
  }
}

export function temaInicial(): Tema {
  return temaGuardado() ?? preferidoPorSistema();
}

/** Pone el tema en <html data-tema> y en <meta name="theme-color">. Es idempotente. */
export function aplicarTema(tema: Tema) {
  const raiz = document.documentElement;
  raiz.dataset.tema = tema;
  raiz.style.colorScheme = tema === 'oscuro' ? 'dark' : 'light';
  document.querySelector('meta[name="theme-color"]')?.setAttribute('content', COLOR_BARRA[tema]);
}

/** Estado del tema para React: sigue al sistema hasta que el cliente elige, y entonces lo recuerda. */
export function useTema() {
  const [tema, setTema] = useState<Tema>(temaInicial);

  useEffect(() => aplicarTema(tema), [tema]);

  useEffect(() => {
    const mq = window.matchMedia?.('(prefers-color-scheme: dark)');
    if (!mq) return;
    const alCambiar = () => {
      if (!temaGuardado()) setTema(mq.matches ? 'oscuro' : 'claro');
    };
    mq.addEventListener('change', alCambiar);
    return () => mq.removeEventListener('change', alCambiar);
  }, []);

  const alternar = useCallback(() => {
    setTema((actual) => {
      const nuevo: Tema = actual === 'oscuro' ? 'claro' : 'oscuro';
      try {
        const json = JSON.stringify(nuevo);
        const consentimiento = leerConsentimientoCookies();
        if (consentimiento === 'necesarias') {
          borrarCookie(COOKIE_TEMA);
          localStorage.removeItem(CLAVE);
        } else {
          localStorage.setItem(CLAVE, json);
          if (consentimiento === 'todas') guardarCookie(COOKIE_TEMA, json, DIAS_365);
        }
      } catch {
        /* navegador sin almacenamiento: el tema vale solo para esta visita */
      }
      return nuevo;
    });
  }, []);

  return { tema, alternar };
}
