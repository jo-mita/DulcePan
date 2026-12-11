import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { aplicarTema, temaInicial } from './tema';
import { Raiz } from './Raiz';
// Debe ir DESPUÉS de App.css (que se importa desde App.tsx vía Raiz) para poder sobrescribirlo.
import './tema-oscuro.css';

// Respaldo del script inline de index.html: asegura el tema antes del primer render.
aplicarTema(temaInicial());

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <Raiz />
  </StrictMode>
);
