import { useEffect, useState } from 'react';
import { borrador, rd, tiendaApi } from '../api';
import { Pedido } from '../types';

interface Props {
  pedido: Pedido;
  esPrueba: boolean;
  onTerminar: (pedido: Pedido) => void;
  onCancelar: (pedido: Pedido) => void;
}

/*
 * Formulario de pago con tarjeta.
 *
 * MODO DE PRUEBA: no se cobra nada. El número completo, la fecha y el CVV NUNCA salen del navegador;
 * al servidor solo llegan "aprobado o no", la marca y los últimos 4 dígitos.
 * Tarjetas de prueba:
 *   4242 4242 4242 4242  -> aprobada
 *   4000 0000 0000 0002  -> rechazada por el banco
 * Cualquier otra tarjeta con número válido también se aprueba.
 *
 * Cuando el negocio se afilie con AZUL o CardNet, este formulario se reemplaza por la
 * página segura de la procesadora (la tienda no debe recibir datos de tarjeta en producción).
 */

type Marca = 'Visa' | 'Mastercard' | 'Amex' | null;

const TARJETAS_RECHAZADAS = ['4000000000000002', '4000000000009995'];

function detectarMarca(numero: string): Marca {
  if (/^4/.test(numero)) return 'Visa';
  if (/^(5[1-5]|2(2[2-9]|[3-6]\d|7[01]|720))/.test(numero)) return 'Mastercard';
  if (/^3[47]/.test(numero)) return 'Amex';
  return null;
}

function luhnValido(numero: string) {
  let suma = 0;
  let doble = false;
  for (let i = numero.length - 1; i >= 0; i--) {
    let d = Number(numero[i]);
    if (doble) {
      d *= 2;
      if (d > 9) d -= 9;
    }
    suma += d;
    doble = !doble;
  }
  return numero.length >= 13 && suma % 10 === 0;
}

function formatearNumero(digitos: string, marca: Marca) {
  if (marca === 'Amex') return [digitos.slice(0, 4), digitos.slice(4, 10), digitos.slice(10, 15)].filter(Boolean).join(' ');
  return digitos.match(/.{1,4}/g)?.join(' ') ?? '';
}

export function Pasarela({ pedido, esPrueba, onTerminar, onCancelar }: Props) {
  const claveTitular = `pagoTitular:${pedido.codigo}`;
  const [titular, setTitular] = useState(() => borrador.leer(claveTitular, pedido.clienteNombre));
  const [numero, setNumero] = useState(''); // solo dígitos (no se guarda por seguridad)
  const [vence, setVence] = useState('');
  const [cvv, setCvv] = useState('');
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [procesando, setProcesando] = useState(false);
  const [rechazo, setRechazo] = useState<string | null>(null);
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null);

  useEffect(() => {
    borrador.guardar(claveTitular, titular);
  }, [claveTitular, titular]);

  const marca = detectarMarca(numero);
  const largoMax = marca === 'Amex' ? 15 : 16;
  const largoCvv = marca === 'Amex' ? 4 : 3;

  const validar = () => {
    const e: Record<string, string> = {};
    if (titular.trim().length < 3) e.titular = 'Escribe el nombre como aparece en la tarjeta.';
    if (!marca || numero.length < 13 || !luhnValido(numero)) e.numero = 'Revisa el número de la tarjeta.';
    const m = vence.match(/^(\d{2})\/(\d{2})$/);
    if (!m) e.vence = 'Usa el formato MM/AA.';
    else {
      const mes = Number(m[1]);
      const anio = 2000 + Number(m[2]);
      const ahora = new Date();
      if (mes < 1 || mes > 12) e.vence = 'El mes no es válido.';
      else if (anio < ahora.getFullYear() || (anio === ahora.getFullYear() && mes < ahora.getMonth() + 1)) e.vence = 'La tarjeta está vencida.';
    }
    if (cvv.length !== largoCvv) e.cvv = `Escribe los ${largoCvv} dígitos de seguridad.`;
    setErrores(e);
    return Object.keys(e).length === 0;
  };

  const pagar = async (ev: React.FormEvent) => {
    ev.preventDefault();
    setRechazo(null);
    setErrorGeneral(null);
    if (!validar()) return;

    setProcesando(true);
    try {
      const aprobar = !TARJETAS_RECHAZADAS.includes(numero);
      const r = await tiendaApi.pagoSimulado(pedido.codigo, aprobar, marca ?? undefined, numero.slice(-4));
      if (r.aprobado) {
        borrador.borrar(claveTitular);
        setNumero('');
        setCvv('');
        onTerminar(r.pedido);
      } else {
        setRechazo(r.mensaje);
      }
    } catch (err: any) {
      setErrorGeneral(err.message);
    } finally {
      setProcesando(false);
    }
  };

  const pagarAlRetirar = async () => {
    setProcesando(true);
    try {
      borrador.borrar(claveTitular);
      onTerminar(await tiendaApi.pagarEnTienda(pedido.codigo));
    } catch (err: any) {
      setErrorGeneral(err.message);
    } finally {
      setProcesando(false);
    }
  };

  const cancelarPago = async () => {
    setErrorGeneral(null);
    setProcesando(true);
    try {
      const cancelado = await tiendaApi.cancelarPago(pedido.codigo);
      borrador.borrar(claveTitular);
      setNumero('');
      setCvv('');
      onCancelar(cancelado);
    } catch (err: any) {
      setErrorGeneral(err.message);
    } finally {
      setProcesando(false);
    }
  };

  return (
    <div className="modal-fondo" role="dialog" aria-modal="true" aria-labelledby="titulo-pago">
      <form className="modal pago" onSubmit={pagar} noValidate>
        <div className="pago-encabezado">
          <span className="pago-candado" aria-hidden="true">🔒</span>
          <div>
            <h2 id="titulo-pago">Pago con tarjeta</h2>
            <span className="muted">Pedido {pedido.codigo}, {pedido.tipoEntrega === 'Delivery' ? 'con delivery a tu dirección' : `para retirar en ${pedido.sucursalNombre}`}</span>
          </div>
        </div>

        <div className="pago-total">
          <span>Total a pagar</span>
          <strong>{rd(pedido.total)}</strong>
        </div>

        <label>
          Nombre en la tarjeta
          <input value={titular} onChange={(e) => setTitular(e.target.value)} autoComplete="off" aria-invalid={!!errores.titular} />
          {errores.titular && <span className="error-campo">{errores.titular}</span>}
        </label>

        <label>
          Número de la tarjeta
          <div className="campo-tarjeta">
            <input
              value={formatearNumero(numero, marca)}
              onChange={(e) => {
                setRechazo(null);
                setNumero(e.target.value.replace(/\D/g, '').slice(0, largoMax));
              }}
              inputMode="numeric"
              autoComplete="off"
              placeholder="0000 0000 0000 0000"
              aria-invalid={!!errores.numero}
            />
            <span className={`marca-tarjeta ${marca ? 'visible' : ''}`}>{marca ?? ''}</span>
          </div>
          {errores.numero && <span className="error-campo">{errores.numero}</span>}
        </label>

        <div className="pago-fila">
          <label>
            Vence
            <input
              value={vence}
              onChange={(e) => {
                const d = e.target.value.replace(/\D/g, '').slice(0, 4);
                setVence(d.length > 2 ? `${d.slice(0, 2)}/${d.slice(2)}` : d);
              }}
              inputMode="numeric"
              autoComplete="off"
              placeholder="MM/AA"
              aria-invalid={!!errores.vence}
            />
            {errores.vence && <span className="error-campo">{errores.vence}</span>}
          </label>
          <label>
            CVV
            <input
              value={cvv}
              onChange={(e) => setCvv(e.target.value.replace(/\D/g, '').slice(0, largoCvv))}
              inputMode="numeric"
              autoComplete="off"
              placeholder={marca === 'Amex' ? '0000' : '000'}
              aria-invalid={!!errores.cvv}
            />
            {errores.cvv && <span className="error-campo">{errores.cvv}</span>}
          </label>
        </div>

        {rechazo && (
          <div className="pago-rechazo" role="alert">
            <strong>{rechazo}</strong>
            <button type="button" className="btn btn-claro" disabled={procesando} onClick={pagarAlRetirar}>
              {pedido.tipoEntrega === 'Delivery' ? 'Mejor pago al recibir' : 'Mejor pago al retirar'}
            </button>
          </div>
        )}
        {errorGeneral && <p className="error" role="alert">{errorGeneral}</p>}

        <div className="pago-acciones">
          <button type="button" className="btn btn-claro" disabled={procesando} onClick={cancelarPago}>
            Cancelar pago
          </button>
          <button className="btn btn-grande" type="submit" disabled={procesando}>
            {procesando ? 'Procesando pago…' : `Pagar ${rd(pedido.total)}`}
          </button>
        </div>

        {esPrueba && (
          <p className="pago-prueba">
            Modo de prueba: no se cobra dinero real. Usa la tarjeta 4242 4242 4242 4242, cualquier fecha futura y cualquier CVV.
          </p>
        )}
      </form>
    </div>
  );
}
