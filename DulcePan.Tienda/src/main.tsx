import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './App';
import './styles.css';
import './tema-oscuro.css';
import { aplicarTema, temaInicial } from './tema';

// Antes del primer render (index.html ya lo hizo con un script inline; aquí se asegura y se actualiza el meta).
aplicarTema(temaInicial());

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>
);
