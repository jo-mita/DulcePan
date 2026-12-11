import { useState } from 'react';
import { authApi } from '../api/client';
import { UsuarioSesion } from '../types/dulcepan';
import { BotonTema } from './BotonTema';

export function Login({ onEntrar }: { onEntrar: (u: UsuarioSesion) => void }) {
  const [usuario, setUsuario] = useState('');
  const [contrasena, setContrasena] = useState('');
  const [verContrasena, setVerContrasena] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [entrando, setEntrando] = useState(false);

  const entrar = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setEntrando(true);
    try {
      onEntrar(await authApi.login(usuario, contrasena));
    } catch (err: any) {
      setError(err.message);
      setContrasena('');
    } finally {
      setEntrando(false);
    }
  };

  return (
    <div className="login-fondo">
      <BotonTema flotante />
      <form className="login-tarjeta" onSubmit={entrar}>
        <img className="login-logo" src="/logo-dulcepan.png" alt="DulcePan" />
        <h1>DulcePan</h1>
        <p className="muted">Sistema interno: ventas, caja, pedidos y administración.</p>

        <label htmlFor="login-usuario">Usuario</label>
        <input id="login-usuario" value={usuario} onChange={(e) => setUsuario(e.target.value)} autoComplete="username" autoFocus required />

        <label htmlFor="login-contrasena">Contraseña</label>
        <div className="campo-contrasena">
          <input id="login-contrasena"
            type={verContrasena ? 'text' : 'password'}
            value={contrasena}
            onChange={(e) => setContrasena(e.target.value)}
            autoComplete="current-password"
            required
          />
          <button type="button" className="btn-link" onClick={() => setVerContrasena(!verContrasena)}>
            {verContrasena ? 'Ocultar' : 'Ver'}
          </button>
        </div>

        {error && <div className="alert alert-error" role="alert">{error}</div>}

        <button className="btn btn-full" type="submit" disabled={entrando}>
          {entrando ? 'Entrando…' : 'Iniciar sesión'}
        </button>
        <p className="muted login-nota">Solo personal autorizado. Si olvidaste tu contraseña, pídele a un administrador que la restablezca.</p>
      </form>
    </div>
  );
}
