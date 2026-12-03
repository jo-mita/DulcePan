import { IdPaleta } from '../../types/dulcepan';

/** Paletas de la tienda web. Deben coincidir con las de DulcePan.Tienda/src/paletas.ts */
export const PALETAS: { id: Exclude<IdPaleta, 'personalizada'>; nombre: string; principal: string; acento: string; oscuro: string }[] = [
  { id: 'clasica', nombre: 'Vitrina (verde y marrón)', principal: '#0E6E74', acento: '#FFD447', oscuro: '#3A2415' },
  { id: 'chocolate', nombre: 'Chocolate', principal: '#6B4226', acento: '#F2C14E', oscuro: '#2B1A10' },
  { id: 'pistacho', nombre: 'Pistacho', principal: '#4F7A3A', acento: '#FFD447', oscuro: '#2F2A1F' },
  { id: 'fresa', nombre: 'Fresa', principal: '#B8456B', acento: '#FFD6A5', oscuro: '#3B1F2B' },
  { id: 'noche', nombre: 'Noche', principal: '#1F3A5F', acento: '#FFB703', oscuro: '#13202F' },
];
