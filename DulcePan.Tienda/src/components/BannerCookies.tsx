import { useState } from 'react';
import { ConsentimientoCookies, guardarConsentimientoCookies } from '../cookies';

interface Props {
  visible: boolean;
  consentimientoActual: ConsentimientoCookies | null;
  onCerrar: (eleccion: ConsentimientoCookies) => void;
}

export function BannerCookies({ visible, consentimientoActual, onCerrar }: Props) {
  const [verDetalle, setVerDetalle] = useState(false);

  if (!visible) return null;

  const elegir = (opcion: ConsentimientoCookies) => {
    guardarConsentimientoCookies(opcion);
    onCerrar(opcion);
  };

  return (
    <aside className="cookies-banner" role="dialog" aria-label="Preferencias de cookies">
      <div className="cookies-texto">
        <strong>🍪 Usamos cookies en DulcePan</strong>
        <p>
          Guardamos cookies para recordar tu sucursal, tu tema (claro/oscuro), tu conversación de chat (24 h) y tus datos para agilizar próximos pedidos.
        </p>
        {consentimientoActual && (
          <p className="muted">
            Configuración actual: <strong>{consentimientoActual === 'todas' ? 'Todas las cookies' : 'Solo necesarias'}</strong>.
          </p>
        )}
      </div>

      {verDetalle && (
        <ul className="cookies-detalle">
          <li><strong>Necesarias:</strong> consentimiento (<code>dulcepan_cookies</code>), sesión del chat por 24 h (<code>dulcepan_chatId</code>) y seguimiento del último pedido (<code>dulcepan_ultimoPedido</code>).</li>
          <li><strong>Preferencias:</strong> sucursal favorita (<code>dulcepan_sucursal</code>), tema claro/oscuro (<code>dulcepan_tema</code>) y tus datos del formulario de pedido (<code>dulcepan_cliente</code>, <code>dulcepan_carritoForm</code>).</li>
        </ul>
      )}

      <div className="cookies-acciones">
        <button type="button" className="btn-texto" onClick={() => setVerDetalle((v) => !v)}>
          {verDetalle ? 'Ocultar detalles' : 'Ver qué guardamos'}
        </button>
        <div className="cookies-botones">
          <button type="button" className="btn btn-claro" onClick={() => elegir('necesarias')}>
            Solo necesarias
          </button>
          <button type="button" className="btn" onClick={() => elegir('todas')}>
            Aceptar todas
          </button>
        </div>
      </div>
    </aside>
  );
}
