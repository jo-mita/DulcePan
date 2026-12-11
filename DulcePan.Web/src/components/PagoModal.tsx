import { useEffect, useState } from 'react';
import { borrador } from '../lib/borrador';
import { validarTarjeta, formatearNumero } from '../lib/tarjeta';

export interface DatosTarjeta {
  titular: string;
  numeroTarjeta: string;
  vencimiento: string;
  cvv: string;
}

interface Props {
  metodo: 'Tarjeta' | 'ApplePay';
  total: number;
  procesando: boolean;
  onCancelar: () => void;
  /** Para Apple Pay no llegan datos de tarjeta. */
  onCobrar: (tarjeta?: DatosTarjeta) => void;
}

/** Ventana de cobro de la app de escritorio (FormPago): Tarjeta o Apple Pay. */
export function PagoModal({ metodo, total, procesando, onCancelar, onCobrar }: Props) {
  const [titular, setTitular] = useState(() => borrador.leer('pagoModalTitular', ''));
  const [numero, setNumero] = useState('');
  const [vence, setVence] = useState('');
  const [cvv, setCvv] = useState('');
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    borrador.guardar('pagoModalTitular', titular);
  }, [titular]);

  const cancelar = () => {
    borrador.borrar('pagoModalTitular');
    onCancelar();
  };

  const cobrar = (e: React.FormEvent) => {
    e.preventDefault();
    if (metodo === 'ApplePay') {
      onCobrar();
      return;
    }
    const mensaje = validarTarjeta(numero, vence, cvv, titular);
    if (mensaje) {
      setError(mensaje);
      return;
    }
    setError(null);
    onCobrar({ titular: titular.trim(), numeroTarjeta: numero, vencimiento: vence.trim(), cvv });
  };

  return (
    <div className="modal-fondo" role="dialog" aria-modal="true" onClick={cancelar}>
      <form className="modal-panel pago-modal" onSubmit={cobrar} onClick={(e) => e.stopPropagation()} autoComplete="off">
        <h3 className="pago-total">Total a cobrar: RD$ {total.toFixed(2)}</h3>
        <p className="muted">{metodo === 'Tarjeta' ? '💳 Pago con tarjeta' : '🍎 Pago con Apple Pay'}</p>

        {metodo === 'Tarjeta' ? (
          <>
            <label htmlFor="pago-titular">Nombre del titular</label>
            <input id="pago-titular" value={titular} onChange={(e) => setTitular(e.target.value)} placeholder="Como aparece en la tarjeta" autoFocus />

            <label htmlFor="pago-numero">Número de tarjeta</label>
            <input
              id="pago-numero"
              inputMode="numeric"
              maxLength={23}
              value={numero}
              onChange={(e) => setNumero(formatearNumero(e.target.value))}
              placeholder="1234 5678 9012 3456"
            />

            <div className="fila-2">
              <div>
                <label htmlFor="pago-vence">Vence</label>
                <input id="pago-vence" maxLength={5} value={vence} onChange={(e) => setVence(e.target.value)} placeholder="MM/AA" />
              </div>
              <div>
                <label htmlFor="pago-cvv">CVV</label>
                <input id="pago-cvv" type="password" inputMode="numeric" maxLength={4} value={cvv} onChange={(e) => setCvv(e.target.value.replace(/\D/g, ''))} />
              </div>
            </div>

            <p className="muted">
              Los datos de la tarjeta solo se envían al procesador de pago. En el historial únicamente se conservan los últimos 4 dígitos.
            </p>
          </>
        ) : (
          <p className="pago-apple">
            Pide al cliente que acerque su iPhone o Apple Watch al terminal de pago y autorice con Face ID, Touch ID o su código.
            <br />
            <br />
            Cuando el pago aparezca aprobado en el dispositivo, pulsa «Cobrar» para registrar la venta.
          </p>
        )}

        {error && <div className="alert" role="alert">{error}</div>}

        <div className="modal-acciones">
          <button type="button" className="btn btn-secundario" onClick={cancelar} disabled={procesando}>Cancelar</button>
          <button type="submit" className="btn btn-ok" disabled={procesando}>
            {procesando ? 'Cobrando…' : `Cobrar RD$ ${total.toFixed(2)}`}
          </button>
        </div>
      </form>
    </div>
  );
}
