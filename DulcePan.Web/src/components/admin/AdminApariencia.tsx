import { useEffect, useRef, useState } from 'react';
import { adminApi, urlImagen } from '../../api/client';
import { Apariencia, IdPaleta } from '../../types/dulcepan';
import { SetMensaje } from './AdminPanel';
import { PALETAS } from './paletas';

const PORTADA_POR_DEFECTO = 'http://localhost:5174/fachada-dulcepan.svg';

export function AdminApariencia({ setMensaje }: { setMensaje: SetMensaje }) {
  const [a, setA] = useState<Apariencia | null>(null);
  const [subiendo, setSubiendo] = useState(false);
  const [guardando, setGuardando] = useState(false);
  const archivoRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    adminApi.apariencia().then(setA).catch((err) => setMensaje({ tipo: 'err', texto: err.message }));
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  if (!a) return <div className="card"><p className="muted">Cargando…</p></div>;

  // Colores que se verán según lo elegido
  const elegida = PALETAS.find((p) => p.id === a.paleta);
  const colores = !a.paletaActiva
    ? PALETAS[0]
    : a.paleta === 'personalizada' || !elegida
      ? { principal: a.colorPrincipal, acento: a.colorAcento, oscuro: a.colorOscuro }
      : elegida;

  const elegirPaleta = (id: IdPaleta) => {
    const p = PALETAS.find((x) => x.id === id);
    setA(p ? { ...a, paleta: id, colorPrincipal: p.principal, colorAcento: p.acento, colorOscuro: p.oscuro } : { ...a, paleta: id });
  };

  const subir = async (archivo?: File) => {
    if (!archivo) return;
    setSubiendo(true);
    try {
      const { url } = await adminApi.subirImagen(archivo);
      setA({ ...a, portadaImagenUrl: url });
      setMensaje({ tipo: 'ok', texto: 'Imagen lista. Dale a "Guardar apariencia" para publicarla.' });
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    } finally {
      setSubiendo(false);
      if (archivoRef.current) archivoRef.current.value = '';
    }
  };

  const guardar = async () => {
    setGuardando(true);
    try {
      setA(await adminApi.guardarApariencia(a));
      setMensaje({ tipo: 'ok', texto: 'Apariencia guardada. Recarga la tienda para ver los cambios.' });
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    } finally {
      setGuardando(false);
    }
  };

  return (
    <div className="admin-dos-columnas">
      <div className="card">
        <h3>Imagen de portada</h3>
        <p className="muted">Es el fondo de la parte de arriba de la tienda. Lo ideal es una foto del local, horizontal (por ejemplo 1600 × 900).</p>
        <div className="portada-preview">
          <img src={a.portadaImagenUrl ? urlImagen(a.portadaImagenUrl)! : PORTADA_POR_DEFECTO} alt="Portada actual" />
          <span className="portada-etiqueta">{a.portadaImagenUrl ? 'Foto subida' : 'Ilustración de DulcePan'}</span>
        </div>
        <input ref={archivoRef} type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={(e) => subir(e.target.files?.[0])} />
        <div className="fila-botones">
          <button className="btn btn-secundario" disabled={subiendo} onClick={() => archivoRef.current?.click()}>
            {subiendo ? 'Subiendo…' : 'Subir foto del local'}
          </button>
          {a.portadaImagenUrl && (
            <button className="btn-link" onClick={() => setA({ ...a, portadaImagenUrl: null })}>Volver a la ilustración</button>
          )}
        </div>
      </div>

      <div className="card">
        <div className="fila-titulo">
          <h3>Paleta de colores</h3>
          <button className={`interruptor ${a.paletaActiva ? 'on' : ''}`} onClick={() => setA({ ...a, paletaActiva: !a.paletaActiva })}
            aria-label={a.paletaActiva ? 'Apagar paletas' : 'Encender paletas'}>
            <span />
          </button>
        </div>
        <p className="muted">
          {a.paletaActiva
            ? 'Encendida: la tienda usa la paleta que elijas abajo.'
            : 'Apagada: la tienda se queda con sus colores de siempre (verde vitrina y marrón).'}
        </p>

        <div className={`paletas ${a.paletaActiva ? '' : 'deshabilitadas'}`}>
          {PALETAS.map((p) => (
            <button key={p.id} disabled={!a.paletaActiva} className={a.paleta === p.id ? 'activa' : ''} onClick={() => elegirPaleta(p.id)}>
              <span className="muestras">
                <i style={{ background: p.principal }} /><i style={{ background: p.acento }} /><i style={{ background: p.oscuro }} />
              </span>
              {p.nombre}
            </button>
          ))}
          <button disabled={!a.paletaActiva} className={a.paleta === 'personalizada' ? 'activa' : ''} onClick={() => elegirPaleta('personalizada')}>
            <span className="muestras">
              <i style={{ background: a.colorPrincipal }} /><i style={{ background: a.colorAcento }} /><i style={{ background: a.colorOscuro }} />
            </span>
            Personalizada
          </button>
        </div>

        {a.paletaActiva && a.paleta === 'personalizada' && (
          <div className="colores-personalizados">
            <label>Principal<input type="color" value={a.colorPrincipal} onChange={(e) => setA({ ...a, colorPrincipal: e.target.value })} /></label>
            <label>Etiquetas<input type="color" value={a.colorAcento} onChange={(e) => setA({ ...a, colorAcento: e.target.value })} /></label>
            <label>Textos y pie<input type="color" value={a.colorOscuro} onChange={(e) => setA({ ...a, colorOscuro: e.target.value })} /></label>
          </div>
        )}

        <div className="vista-previa" style={{ background: colores.principal }}>
          <span className="vp-titulo">Pan caliente, listo para recoger.</span>
          <span className="vp-etiqueta" style={{ background: colores.acento, color: colores.oscuro }}>RD$ 25</span>
          <span className="vp-pie" style={{ background: colores.oscuro }}>Vista previa</span>
        </div>

        <button className="btn btn-full" onClick={guardar} disabled={guardando}>{guardando ? 'Guardando…' : 'Guardar apariencia'}</button>
      </div>
    </div>
  );
}
