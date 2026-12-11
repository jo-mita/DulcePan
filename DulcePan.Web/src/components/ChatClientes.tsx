import { useEffect, useRef, useState } from 'react';
import { dulcePanApi } from '../api/client';
import { borrador } from '../lib/borrador';
import { ChatEstado, ConversacionResumen, EstadoChat } from '../types/dulcepan';

interface Props {
  conversaciones: ConversacionResumen[];
  representanteNombre: string;
  setRepresentanteNombre: (n: string) => void;
  onCambio: () => Promise<void>;
  setMensaje: (m: { tipo: 'ok' | 'err'; texto: string } | null) => void;
}

const ETIQUETA: Record<EstadoChat, string> = {
  Bot: '🤖 Asistente',
  EsperandoRepresentante: '🔔 Espera representante',
  ConRepresentante: '🧑 Con representante',
  Cerrada: 'Cerrada',
};

function hora(fechaUtc: string) {
  return new Date(fechaUtc).toLocaleTimeString('es-DO', { hour: 'numeric', minute: '2-digit' });
}

export function ChatClientes({ conversaciones, representanteNombre, setRepresentanteNombre, onCambio, setMensaje }: Props) {
  const [seleccionada, setSeleccionada] = useState<string | null>(() => borrador.leer<string | null>('chatSeleccionada', null));
  const [detalle, setDetalle] = useState<ChatEstado | null>(null);
  const [texto, setTexto] = useState(() => {
    const sel = borrador.leer<string | null>('chatSeleccionada', null);
    return sel ? borrador.leer(`chatResp:${sel}`, '') : '';
  });
  const [enviando, setEnviando] = useState(false);
  const finRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    borrador.guardar('chatSeleccionada', seleccionada);
    setTexto(seleccionada ? borrador.leer(`chatResp:${seleccionada}`, '') : '');
  }, [seleccionada]);

  useEffect(() => {
    if (seleccionada) borrador.guardar(`chatResp:${seleccionada}`, texto);
  }, [seleccionada, texto]);

  // Seleccionar automáticamente la primera que espera representante o limpiar si expiró
  useEffect(() => {
    if (seleccionada && !conversaciones.some((c) => c.id === seleccionada)) {
      setSeleccionada(null);
      setDetalle(null);
    }
    if (!seleccionada && conversaciones.length > 0) {
      const espera = conversaciones.find((c) => c.estado === 'EsperandoRepresentante');
      setSeleccionada((espera ?? conversaciones[0]).id);
    }
  }, [conversaciones, seleccionada]);

  // Actualizar la conversación abierta cada 3 segundos
  useEffect(() => {
    if (!seleccionada) return;
    let activo = true;
    const cargar = async () => {
      try {
        const d = await dulcePanApi.getConversacion(seleccionada);
        if (activo) setDetalle(d);
      } catch {
        /* se reintenta en el próximo ciclo */
      }
    };
    cargar();
    const t = setInterval(cargar, 3000);
    return () => {
      activo = false;
      clearInterval(t);
    };
  }, [seleccionada]);

  useEffect(() => {
    finRef.current?.scrollIntoView({ block: 'end' });
  }, [detalle?.mensajes.length]);

  const accion = async (fn: () => Promise<ChatEstado>) => {
    setEnviando(true);
    try {
      setDetalle(await fn());
      await onCambio();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    } finally {
      setEnviando(false);
    }
  };

  const responder = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!seleccionada || !texto.trim()) return;
    const t = texto;
    setTexto('');
    borrador.borrar(`chatResp:${seleccionada}`);
    await accion(() => dulcePanApi.responderChat(seleccionada, representanteNombre, t));
  };

  return (
    <div className="chat-admin">
      <div className="card chat-lista">
        <h3>Conversaciones</h3>
        <p className="muted" style={{ marginTop: '-0.25rem' }}>Se borran automáticamente tras 24 h sin actividad.</p>
        <label>Tu nombre (así te ve el cliente):</label>
        <input value={representanteNombre} onChange={(e) => setRepresentanteNombre(e.target.value)} />
        {conversaciones.length === 0 && <p className="muted">Todavía no hay conversaciones abiertas.</p>}
        {conversaciones.map((c) => (
          <button
            key={c.id}
            className={`chat-item ${c.id === seleccionada ? 'activa' : ''} ${c.estado === 'EsperandoRepresentante' ? 'urgente' : ''}`}
            onClick={() => setSeleccionada(c.id)}
          >
            <div className="chat-item-top">
              <strong>{c.clienteNombre}</strong>
              <span className="muted">{hora(c.ultimoMensajeUtc)}</span>
            </div>
            <div className="chat-item-estado">{ETIQUETA[c.estado]}</div>
            <div className="chat-item-ultimo">{c.ultimoMensaje}</div>
          </button>
        ))}
      </div>

      <div className="card chat-detalle">
        {!detalle ? (
          <p className="muted">Selecciona una conversación.</p>
        ) : (
          <>
            <div className="chat-detalle-head">
              <div>
                <h3 style={{ margin: 0 }}>{conversaciones.find((c) => c.id === detalle.conversacionId)?.clienteNombre ?? 'Cliente'}</h3>
                <span className="muted">
                  {ETIQUETA[detalle.estado]}
                  {detalle.representanteNombre ? ` · ${detalle.representanteNombre}` : ''}
                </span>
              </div>
              <div className="chat-detalle-acciones">
                {detalle.estado !== 'ConRepresentante' && detalle.estado !== 'Cerrada' && (
                  <button className="btn" disabled={enviando} onClick={() => accion(() => dulcePanApi.tomarChat(detalle.conversacionId, representanteNombre))}>
                    Atender yo
                  </button>
                )}
                {detalle.estado !== 'Bot' && detalle.estado !== 'Cerrada' && (
                  <button className="btn btn-secundario" disabled={enviando} onClick={() => accion(() => dulcePanApi.devolverChatAlAsistente(detalle.conversacionId))}>
                    Devolver al asistente
                  </button>
                )}
                {detalle.estado !== 'Cerrada' && (
                  <button className="btn btn-link" disabled={enviando} onClick={() => accion(() => dulcePanApi.cerrarChat(detalle.conversacionId))}>
                    Cerrar chat
                  </button>
                )}
              </div>
            </div>

            <div className="chat-mensajes">
              {detalle.mensajes.map((m) => (
                <div key={m.id} className={`burbuja burbuja-${m.autor}`}>
                  {m.autor !== 'Sistema' && (
                    <div className="burbuja-autor">
                      {m.autor === 'Cliente' ? 'Cliente' : m.autor === 'Bot' ? 'Asistente' : 'Representante'} · {hora(m.fechaUtc)}
                    </div>
                  )}
                  <div className="burbuja-texto">{m.texto}</div>
                </div>
              ))}
              <div ref={finRef} />
            </div>

            {detalle.estado !== 'Cerrada' && (
              <form className="chat-form" onSubmit={responder}>
                <input
                  placeholder={detalle.estado === 'Bot' ? 'Escribe para atender tú (el asistente deja de responder)…' : 'Escribe tu respuesta…'}
                  value={texto}
                  onChange={(e) => setTexto(e.target.value)}
                  style={{ marginBottom: 0 }}
                />
                <button className="btn" type="submit" disabled={enviando || !texto.trim()}>
                  Enviar
                </button>
              </form>
            )}
          </>
        )}
      </div>
    </div>
  );
}
