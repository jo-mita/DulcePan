import { useTema } from '../tema';

/** Botón para alternar entre modo claro y oscuro. `flotante` lo fija en una esquina (pantalla de login). */
export function BotonTema({ flotante = false }: { flotante?: boolean }) {
  const [tema, alternar] = useTema();
  const oscuro = tema === 'oscuro';
  const texto = oscuro ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro';
  return (
    <button
      type="button"
      className={flotante ? 'btn-nav btn-tema btn-tema-flotante' : 'btn-nav btn-tema'}
      onClick={alternar}
      aria-label={texto}
      title={texto}
      aria-pressed={oscuro}
    >
      {oscuro ? '☀️' : '🌙'}
    </button>
  );
}
