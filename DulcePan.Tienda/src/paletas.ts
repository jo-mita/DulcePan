import { Apariencia } from './types';

/** Deben coincidir con las del admin (DulcePan.Web/src/components/admin/paletas.ts). */
const PALETAS: Record<string, { principal: string; acento: string; oscuro: string }> = {
  clasica: { principal: '#0E6E74', acento: '#FFD447', oscuro: '#3A2415' },
  chocolate: { principal: '#6B4226', acento: '#F2C14E', oscuro: '#2B1A10' },
  pistacho: { principal: '#4F7A3A', acento: '#FFD447', oscuro: '#2F2A1F' },
  fresa: { principal: '#B8456B', acento: '#FFD6A5', oscuro: '#3B1F2B' },
  noche: { principal: '#1F3A5F', acento: '#FFB703', oscuro: '#13202F' },
};

const hexARgb = (hex: string) => {
  const n = parseInt(hex.replace('#', ''), 16);
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
};

const oscurecer = (hex: string, cuanto: number) =>
  '#' + hexARgb(hex).map((c) => Math.round(c * (1 - cuanto)).toString(16).padStart(2, '0')).join('');

/** Aplica la paleta elegida en el admin. Si las paletas están apagadas, se quedan los colores de siempre. */
export function aplicarApariencia(a: Apariencia | undefined) {
  const raiz = document.documentElement.style;
  const variables = ['--azulejo', '--azulejo-osc', '--mantequilla', '--corteza', '--corteza-rgb', '--azulejo-rgb'];
  if (!a || !a.paletaActiva) {
    variables.forEach((v) => raiz.removeProperty(v));
    return;
  }
  const p = a.paleta === 'personalizada' ? { principal: a.colorPrincipal, acento: a.colorAcento, oscuro: a.colorOscuro } : PALETAS[a.paleta] ?? PALETAS.clasica;
  raiz.setProperty('--azulejo', p.principal);
  raiz.setProperty('--azulejo-osc', oscurecer(p.principal, 0.25));
  raiz.setProperty('--azulejo-rgb', hexARgb(p.principal).join(', '));
  raiz.setProperty('--mantequilla', p.acento);
  raiz.setProperty('--corteza', p.oscuro);
  raiz.setProperty('--corteza-rgb', hexARgb(p.oscuro).join(', '));
}
