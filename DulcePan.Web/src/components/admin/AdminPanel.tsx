import { useState } from 'react';
import { Sucursal } from '../../types/dulcepan';
import { AdminApariencia } from './AdminApariencia';
import { AdminCategorias } from './AdminCategorias';
import { AdminNegocio } from './AdminNegocio';
import { AdminFaq } from './AdminFaq';
import { AdminProductos } from './AdminProductos';
import { AdminUsuarios } from './AdminUsuarios';
import { AdminRepartidores } from './AdminRepartidores';

export type SetMensaje = (m: { tipo: 'ok' | 'err'; texto: string } | null) => void;

interface Props {
  usuarioId: string;
  sucursales: Sucursal[];
  onCambioCatalogo: () => Promise<void>;
  setMensaje: SetMensaje;
}

const SECCIONES = [
  { id: 'productos', nombre: 'Productos' },
  { id: 'categorias', nombre: 'Categorías' },
  { id: 'apariencia', nombre: 'Apariencia de la tienda' },
  { id: 'negocio', nombre: 'Datos del negocio' },
  { id: 'faq', nombre: 'Preguntas frecuentes' },
  { id: 'repartidores', nombre: 'Repartidores' },
  { id: 'usuarios', nombre: 'Usuarios' },
] as const;

export function AdminPanel({ usuarioId, sucursales, onCambioCatalogo, setMensaje }: Props) {
  const [seccion, setSeccion] = useState<(typeof SECCIONES)[number]['id']>('productos');

  return (
    <div className="admin">
      <div className="admin-encabezado">
        <div>
          <h2>Administración de la tienda web</h2>
          <p className="muted">Lo que cambies aquí se ve en la tienda de los clientes al recargar la página.</p>
        </div>
        <a className="btn btn-secundario" href="http://localhost:5174" target="_blank" rel="noreferrer">Ver la tienda</a>
      </div>

      <nav className="admin-secciones" aria-label="Secciones de administración">
        {SECCIONES.map((s) => (
          <button key={s.id} className={seccion === s.id ? 'activa' : ''} onClick={() => { setMensaje(null); setSeccion(s.id); }}>
            {s.nombre}
          </button>
        ))}
      </nav>

      {seccion === 'productos' && <AdminProductos sucursales={sucursales} onCambio={onCambioCatalogo} setMensaje={setMensaje} />}
      {seccion === 'categorias' && <AdminCategorias onCambio={onCambioCatalogo} setMensaje={setMensaje} />}
      {seccion === 'apariencia' && <AdminApariencia setMensaje={setMensaje} />}
      {seccion === 'negocio' && <AdminNegocio setMensaje={setMensaje} />}
      {seccion === 'faq' && <AdminFaq setMensaje={setMensaje} />}
      {seccion === 'repartidores' && <AdminRepartidores setMensaje={setMensaje} />}
      {seccion === 'usuarios' && <AdminUsuarios usuarioId={usuarioId} setMensaje={setMensaje} />}
    </div>
  );
}
