import { useTema } from '../tema';

/** Botón de la barra para alternar entre modo claro y oscuro. */
export function BotonTema() {
  const { tema, alternar } = useTema();
  const oscuro = tema === 'oscuro';
  const texto = oscuro ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro';
  return (
    <button type="button" className="tema-btn" onClick={alternar} aria-label={texto} title={texto}>
      <span aria-hidden="true">{oscuro ? '☀️' : '🌙'}</span>
    </button>
  );
}
