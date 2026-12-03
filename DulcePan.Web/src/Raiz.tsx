import { useEffect, useState } from 'react';
import { App } from './App';
import { authApi, EVENTO_SESION_EXPIRADA } from './api/client';
import { CambiarContrasena } from './components/CambiarContrasena';
import { Login } from './components/Login';
import { UsuarioSesion } from './types/dulcepan';

/** Decide qué se muestra: login, cambio de contraseña obligatorio o el sistema. */
export function Raiz() {
  const [usuario, setUsuario] = useState<UsuarioSesion | null>(null);
  const [cargando, setCargando] = useState(true);
  const [cambiandoContrasena, setCambiandoContrasena] = useState(false);

  useEffect(() => {
    authApi
      .yo()
      .then(setUsuario)
      .catch(() => setUsuario(null))
      .finally(() => setCargando(false));

    const expirada = () => setUsuario(null);
    window.addEventListener(EVENTO_SESION_EXPIRADA, expirada);
    return () => window.removeEventListener(EVENTO_SESION_EXPIRADA, expirada);
  }, []);

  const salir = async () => {
    await authApi.logout().catch(() => undefined);
    setUsuario(null);
  };

  if (cargando) return <div className="login-fondo"><p className="muted">Cargando…</p></div>;
  if (!usuario) return <Login onEntrar={setUsuario} />;
  if (usuario.debeCambiarContrasena || cambiandoContrasena)
    return (
      <CambiarContrasena
        obligatorio={usuario.debeCambiarContrasena}
        onListo={(u) => {
          setUsuario(u);
          setCambiandoContrasena(false);
        }}
        onCancelar={() => setCambiandoContrasena(false)}
      />
    );

  return <App usuario={usuario} onSalir={salir} onCambiarContrasena={() => setCambiandoContrasena(true)} />;
}
