/** Convierte a minúsculas y quita acentos para que "cafe" coincida con "Café". */
export const normalizarTexto = (s: string) =>
  s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
