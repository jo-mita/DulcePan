import { useCallback, useEffect, useState } from 'react';

export type Tema = 'claro' | 'oscuro';

const CLAVE = 'dulcepan-web:tema';
const EVENTO = 'dulcepan-web:tema-cambiado';

function leerGuardado(): Tema | null {
  try {
    const v = localStorage.getItem(CLAVE);
    return v === 'oscuro' || v === 'claro' ? v : null;
  } catch {
    return null;
  }
}

/** Tema efectivo: la elección guardada o, si no hay, la preferencia del sistema. */
export function temaInicial(): Tema {
  const guardado = leerGuardado();
  if (guardado) return guardado;
  return typeof window !== 'undefined' && window.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'oscuro' : 'claro';
}

/** Aplica el tema al documento (data-tema y color-scheme en <html>). */
export function aplicarTema(tema: Tema) {
  const raiz = document.documentElement;
  raiz.dataset.tema = tema;
  raiz.style.colorScheme = tema === 'oscuro' ? 'dark' : 'light';
}

/** Guarda la elección, la aplica y avisa a los demás componentes que usan el hook. */
export function establecerTema(tema: Tema) {
  try {
    localStorage.setItem(CLAVE, tema);
  } catch {
    /* almacenamiento no disponible: el tema solo dura esta sesión */
  }
  aplicarTema(tema);
  window.dispatchEvent(new CustomEvent(EVENTO, { detail: tema }));
}

/** Hook: `[tema, alternar]`. Sincroniza varias instancias y respeta el cambio del sistema si no hay elección guardada. */
export function useTema(): [Tema, () => void] {
  const [tema, setTema] = useState<Tema>(() => (document.documentElement.dataset.tema as Tema | undefined) ?? temaInicial());

  useEffect(() => {
    const alCambiar = (e: Event) => setTema((e as CustomEvent<Tema>).detail);
    window.addEventListener(EVENTO, alCambiar);

    const mq = window.matchMedia?.('(prefers-color-scheme: dark)');
    const alCambiarSistema = () => {
      if (leerGuardado()) return;
      const t: Tema = mq.matches ? 'oscuro' : 'claro';
      aplicarTema(t);
      setTema(t);
    };
    mq?.addEventListener('change', alCambiarSistema);

    return () => {
      window.removeEventListener(EVENTO, alCambiar);
      mq?.removeEventListener('change', alCambiarSistema);
    };
  }, []);

  const alternar = useCallback(() => establecerTema(tema === 'oscuro' ? 'claro' : 'oscuro'), [tema]);
  return [tema, alternar];
}
