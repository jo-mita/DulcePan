import { useState } from 'react';
import { authApi } from '../api/client';
import { UsuarioSesion } from '../types/dulcepan';

interface Props {
  obligatorio: boolean;
  onListo: (u: UsuarioSesion) => void;
  onCancelar?: () => void;
}

export function CambiarContrasena({ obligatorio, onListo, onCancelar }: Props) {
  const [actual, setActual] = useState('');
  const [nueva, setNueva] = useState('');
  const [repetir, setRepetir] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [guardando, setGuardando] = useState(false);

  const guardar = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    if (nueva !== repetir) {
      setError('Las dos contraseñas nuevas no son iguales.');
      return;
    }
    setGuardando(true);
    try {
      onListo(await authApi.cambiarContrasena(actual, nueva));
    } catch (err: any) {
      setError(err.message);
    } finally {
      setGuardando(false);
    }
  };

  return (
    <div className="login-fondo">
      <form className="login-tarjeta" onSubmit={guardar}>
        <h1>{obligatorio ? 'Crea tu contraseña' : 'Cambiar contraseña'}</h1>
        {obligatorio && (
          <p className="muted">Estás usando una contraseña temporal. Antes de seguir, escoge una propia que solo tú conozcas.</p>
        )}

        <label htmlFor="cc-actual">Contraseña actual</label>
        <input id="cc-actual" type="password" value={actual} onChange={(e) => setActual(e.target.value)} autoComplete="current-password" required />
        <label htmlFor="cc-nueva">Contraseña nueva</label>
        <input id="cc-nueva" type="password" value={nueva} onChange={(e) => setNueva(e.target.value)} autoComplete="new-password" required />
        <label htmlFor="cc-repetir">Repite la contraseña nueva</label>
        <input id="cc-repetir" type="password" value={repetir} onChange={(e) => setRepetir(e.target.value)} autoComplete="new-password" required />
        <p className="muted">Mínimo 8 caracteres, con letras y números.</p>

        {error && <div className="alert alert-error" role="alert">{error}</div>}

        <button className="btn btn-full" type="submit" disabled={guardando}>
          {guardando ? 'Guardando…' : 'Guardar contraseña'}
        </button>
        {!obligatorio && onCancelar && (
          <button type="button" className="btn-link" onClick={onCancelar}>Cancelar</button>
        )}
      </form>
    </div>
  );
}
