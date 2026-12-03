import { useEffect, useState } from 'react';
import { adminApi } from '../../api/client';
import { Rol, UsuarioAdmin } from '../../types/dulcepan';
import { SetMensaje } from './AdminPanel';

export function AdminUsuarios({ usuarioId, setMensaje }: { usuarioId: string; setMensaje: SetMensaje }) {
  const [usuarios, setUsuarios] = useState<UsuarioAdmin[]>([]);
  const [nuevo, setNuevo] = useState({ nombreCompleto: '', nombreUsuario: '', rol: 'Cajero' as Rol, contrasenaTemporal: '' });
  const [restablecer, setRestablecer] = useState<{ id: string; contrasena: string } | null>(null);

  const cargar = async () => {
    try {
      setUsuarios(await adminApi.usuarios());
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  useEffect(() => {
    cargar();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const accion = async (fn: () => Promise<unknown>, ok: string) => {
    try {
      await fn();
      setMensaje({ tipo: 'ok', texto: ok });
      await cargar();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  const crear = (e: React.FormEvent) => {
    e.preventDefault();
    accion(async () => {
      await adminApi.crearUsuario(nuevo);
      setNuevo({ nombreCompleto: '', nombreUsuario: '', rol: 'Cajero', contrasenaTemporal: '' });
    }, `Usuario creado. Pásale su usuario y la contraseña temporal: el sistema le pedirá cambiarla al entrar.`);
  };

  return (
    <div className="admin-dos-columnas">
      <div className="card">
        <h3>Usuarios del sistema</h3>
        <p className="muted">Administrador: todo, incluida esta sección. Cajero: ventas, caja, inventario, pedidos y chat.</p>
        <table className="tabla-admin">
          <thead>
            <tr><th>Persona</th><th>Rol</th><th>Estado</th><th>Último acceso</th><th></th></tr>
          </thead>
          <tbody>
            {usuarios.map((u) => (
              <tr key={u.id} className={u.activo ? '' : 'fila-inactiva'}>
                <td>
                  <strong>{u.nombreCompleto}</strong>{u.id === usuarioId && <span className="muted"> (tú)</span>}
                  <div className="muted">usuario: {u.nombreUsuario}</div>
                </td>
                <td>
                  <select value={u.rol} style={{ marginBottom: 0 }} disabled={u.id === usuarioId}
                    onChange={(e) => accion(() => adminApi.actualizarUsuario(u.id, { nombreCompleto: u.nombreCompleto, rol: e.target.value, activo: u.activo }), 'Rol actualizado.')}>
                    <option value="Cajero">Cajero</option>
                    <option value="Admin">Administrador</option>
                  </select>
                </td>
                <td>
                  {!u.activo ? 'Desactivado' : u.bloqueado ? '🔒 Bloqueado' : u.debeCambiarContrasena ? 'Contraseña temporal' : 'Activo'}
                </td>
                <td className="muted">{u.ultimoAccesoUtc ? new Date(u.ultimoAccesoUtc).toLocaleString('es-DO') : 'Nunca'}</td>
                <td className="acciones-usuario">
                  {u.id !== usuarioId && (
                    <button className="btn btn-secundario"
                      onClick={() => accion(() => adminApi.actualizarUsuario(u.id, { nombreCompleto: u.nombreCompleto, rol: u.rol, activo: !u.activo }),
                        u.activo ? `${u.nombreCompleto} ya no puede entrar.` : `${u.nombreCompleto} puede entrar otra vez.`)}>
                      {u.activo ? 'Desactivar' : 'Activar'}
                    </button>
                  )}
                  {restablecer?.id === u.id ? (
                    <span className="restablecer">
                      <input placeholder="Contraseña temporal" value={restablecer.contrasena} style={{ marginBottom: 0 }}
                        onChange={(e) => setRestablecer({ id: u.id, contrasena: e.target.value })} />
                      <button className="btn" onClick={() => accion(async () => {
                        await adminApi.restablecerContrasena(u.id, restablecer.contrasena);
                        setRestablecer(null);
                      }, 'Contraseña restablecida. Al entrar tendrá que cambiarla.')}>Guardar</button>
                      <button className="btn-link" onClick={() => setRestablecer(null)}>Cancelar</button>
                    </span>
                  ) : (
                    <button className="btn-link" onClick={() => setRestablecer({ id: u.id, contrasena: '' })}>Restablecer contraseña</button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <form className="card" onSubmit={crear}>
        <h3>Nuevo usuario</h3>
        <label>Nombre completo</label>
        <input value={nuevo.nombreCompleto} onChange={(e) => setNuevo({ ...nuevo, nombreCompleto: e.target.value })} required maxLength={80} />
        <label>Usuario para entrar</label>
        <input value={nuevo.nombreUsuario} onChange={(e) => setNuevo({ ...nuevo, nombreUsuario: e.target.value.toLowerCase() })} required placeholder="Ej.: mariela" maxLength={30} />
        <label>Rol</label>
        <select value={nuevo.rol} onChange={(e) => setNuevo({ ...nuevo, rol: e.target.value as Rol })}>
          <option value="Cajero">Cajero</option>
          <option value="Admin">Administrador</option>
        </select>
        <label>Contraseña temporal</label>
        <input value={nuevo.contrasenaTemporal} onChange={(e) => setNuevo({ ...nuevo, contrasenaTemporal: e.target.value })} required minLength={8} />
        <p className="muted">Mínimo 8 caracteres, con letras y números. La persona la cambia al entrar por primera vez.</p>
        <button className="btn btn-full" type="submit">Crear usuario</button>
      </form>
    </div>
  );
}
