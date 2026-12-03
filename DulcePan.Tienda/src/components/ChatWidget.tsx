import { useEffect, useRef, useState } from 'react';
import { almacen, tiendaApi } from '../api';
import { AccionCarrito, ChatMensaje, EstadoChat } from '../types';

interface Props {
  abierto: boolean;
  setAbierto: (v: boolean) => void;
  /** Mensaje que se envía solo al abrir (por ejemplo desde "¡Lo quiero!") */
  semilla: string | null;
  limpiarSemilla: () => void;
  onAcciones: (acciones: AccionCarrito[]) => void;
  nombreNegocio: string;
}

const SUGERENCIAS = ['¿Qué tienen hoy?', '¿Dónde están y a qué hora abren?', '¿Cómo puedo pagar?', 'Hablar con una persona'];

export function ChatWidget({ abierto, setAbierto, semilla, limpiarSemilla, onAcciones, nombreNegocio }: Props) {
  const [conversacionId, setConversacionId] = useState<string | null>(almacen.leer<string | null>('chatId', null));
  const [mensajes, setMensajes] = useState<ChatMensaje[]>([]);
  const [estado, setEstado] = useState<EstadoChat>('Bot');
  const [representante, setRepresentante] = useState<string | null>(null);
  const [texto, setTexto] = useState('');
  const [escribiendo, setEscribiendo] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [noLeidos, setNoLeidos] = useState(0);
  const finRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  // Recuperar la conversación anterior
  useEffect(() => {
    if (!conversacionId) return;
    tiendaApi
      .conversacion(conversacionId)
      .then((c) => {
        setMensajes(c.mensajes);
        setEstado(c.estado);
        setRepresentante(c.representanteNombre);
      })
      .catch(() => {
        setConversacionId(null);
        almacen.borrar('chatId');
      });
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  // Cuando atiende una persona, revisar mensajes nuevos cada 3 segundos
  useEffect(() => {
    if (!conversacionId || (estado !== 'EsperandoRepresentante' && estado !== 'ConRepresentante')) return;
    const t = setInterval(async () => {
      try {
        const c = await tiendaApi.conversacion(conversacionId);
        setMensajes((prev) => {
          if (c.mensajes.length > prev.length && !abierto) setNoLeidos((n) => n + (c.mensajes.length - prev.length));
          return c.mensajes;
        });
        setEstado(c.estado);
        setRepresentante(c.representanteNombre);
      } catch {
        /* se reintenta */
      }
    }, 3000);
    return () => clearInterval(t);
  }, [conversacionId, estado, abierto]);

  useEffect(() => {
    if (abierto) {
      setNoLeidos(0);
      setTimeout(() => inputRef.current?.focus(), 50);
    }
  }, [abierto]);

  useEffect(() => {
    finRef.current?.scrollIntoView({ block: 'end' });
  }, [mensajes.length, escribiendo, abierto]);

  const enviar = async (contenido: string) => {
    const limpio = contenido.trim();
    if (!limpio || escribiendo) return;
    setError(null);

    if (limpio === 'Hablar con una persona' && conversacionId) {
      await pedirPersona();
      return;
    }

    // Mostrar el mensaje del cliente de una vez
    const temporal: ChatMensaje = { id: `tmp-${Date.now()}`, autor: 'Cliente', texto: limpio, fechaUtc: new Date().toISOString() };
    setMensajes((m) => [...m, temporal]);
    setTexto('');
    setEscribiendo(estado === 'Bot' || estado === 'Cerrada');

    try {
      const nombre = almacen.leer('cliente', { nombre: '', telefono: '' }).nombre;
      const r = await tiendaApi.enviarChat(conversacionId, nombre, limpio);
      if (r.conversacionId !== conversacionId) {
        setConversacionId(r.conversacionId);
        almacen.guardar('chatId', r.conversacionId);
      }
      setMensajes((m) => [...m.filter((x) => x.id !== temporal.id), ...r.mensajes]);
      setEstado(r.estado);
      if (r.accionesCarrito.length > 0) onAcciones(r.accionesCarrito);
    } catch (err: any) {
      setMensajes((m) => m.filter((x) => x.id !== temporal.id));
      setTexto(limpio);
      setError(err.message);
    } finally {
      setEscribiendo(false);
    }
  };

  const pedirPersona = async () => {
    if (!conversacionId) {
      await enviar('Quiero hablar con un representante');
      return;
    }
    try {
      const c = await tiendaApi.pedirRepresentante(conversacionId);
      setMensajes(c.mensajes);
      setEstado(c.estado);
    } catch (err: any) {
      setError(err.message);
    }
  };

  // Mensaje automático desde "¡Lo quiero!"
  useEffect(() => {
    if (abierto && semilla) {
      enviar(semilla);
      limpiarSemilla();
    }
  }, [abierto, semilla]); // eslint-disable-line react-hooks/exhaustive-deps

  const subtitulo =
    estado === 'ConRepresentante'
      ? `Te atiende ${representante ?? 'una persona del equipo'}`
      : estado === 'EsperandoRepresentante'
        ? 'Esperando a una persona del equipo…'
        : 'Asistente virtual';

  return (
    <>
      <button
        className={`chat-lanzador ${abierto ? 'oculto' : ''}`}
        onClick={() => setAbierto(true)}
        aria-label="Abrir chat con DulcePan"
      >
        <span aria-hidden="true">💬</span> ¿Te ayudamos?
        {noLeidos > 0 && <span className="chat-noleidos">{noLeidos}</span>}
      </button>

      {abierto && (
        <section className="chat-panel" aria-label="Chat con DulcePan">
          <header className="chat-head">
            <div>
              <strong>{nombreNegocio}</strong>
              <span>{subtitulo}</span>
            </div>
            <button className="icon-btn" onClick={() => setAbierto(false)} aria-label="Minimizar chat">✕</button>
          </header>

          <div className="chat-cuerpo" aria-live="polite">
            {mensajes.length === 0 && (
              <div className="chat-bienvenida">
                <p>¡Hola! Pregúntame por precios, sucursales u horarios, o dime qué se te antoja y te lo pongo en el carrito.</p>
              </div>
            )}
            {mensajes.map((m) => (
              <div key={m.id} className={`msg msg-${m.autor}`}>
                {m.autor === 'Representante' && <span className="msg-autor">{representante ?? 'Equipo DulcePan'}</span>}
                {m.texto}
              </div>
            ))}
            {escribiendo && (
              <div className="msg msg-Bot escribiendo" aria-label="El asistente está escribiendo">
                <span /> <span /> <span />
              </div>
            )}
            <div ref={finRef} />
          </div>

          {mensajes.length < 2 && (
            <div className="chat-sugerencias">
              {SUGERENCIAS.map((s) => (
                <button key={s} onClick={() => (s === 'Hablar con una persona' ? pedirPersona() : enviar(s))}>
                  {s}
                </button>
              ))}
            </div>
          )}

          {error && <p className="error chat-error" role="alert">{error}</p>}

          <form
            className="chat-form"
            onSubmit={(e) => {
              e.preventDefault();
              enviar(texto);
            }}
          >
            <input
              ref={inputRef}
              value={texto}
              onChange={(e) => setTexto(e.target.value)}
              placeholder="Escribe tu mensaje…"
              aria-label="Mensaje"
              maxLength={1000}
            />
            <button className="btn" type="submit" disabled={!texto.trim() || escribiendo}>Enviar</button>
          </form>
          {estado === 'Bot' && mensajes.length >= 2 && (
            <button className="chat-persona" onClick={pedirPersona}>Prefiero hablar con una persona</button>
          )}
        </section>
      )}
    </>
  );
}
