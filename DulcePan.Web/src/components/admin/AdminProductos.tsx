import { useEffect, useMemo, useRef, useState } from 'react';
import { adminApi, urlImagen } from '../../api/client';
import { normalizarTexto } from '../../lib/texto';
import { CategoriaAdmin, ProductoAdmin, Sucursal } from '../../types/dulcepan';
import { SetMensaje } from './AdminPanel';

interface Props {
  sucursales: Sucursal[];
  onCambio: () => Promise<void>;
  setMensaje: SetMensaje;
}

interface Formulario {
  id: string | null;
  codigo: string;
  nombre: string;
  categoria: string;
  precio: string;
  descuento: string;
  descripcion: string;
  imagenUrl: string | null;
  visibleEnTienda: boolean;
  activo: boolean;
  stock: Record<string, string>;
}

export function AdminProductos({ sucursales, onCambio, setMensaje }: Props) {
  const [productos, setProductos] = useState<ProductoAdmin[]>([]);
  const [categorias, setCategorias] = useState<CategoriaAdmin[]>([]);
  const [buscar, setBuscar] = useState('');
  const [filtroCategoria, setFiltroCategoria] = useState('');
  const [verInactivos, setVerInactivos] = useState(false);
  const [form, setForm] = useState<Formulario | null>(null);

  const cargar = async () => {
    try {
      const [p, c] = await Promise.all([adminApi.productos(), adminApi.categorias()]);
      setProductos(p);
      setCategorias(c);
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  useEffect(() => {
    cargar();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const termino = normalizarTexto(buscar.trim());
  const visibles = useMemo(
    () =>
      productos.filter(
        (p) =>
          (verInactivos || p.activo) &&
          (!filtroCategoria || p.categoria === filtroCategoria) &&
          (!termino || normalizarTexto(`${p.nombre} ${p.codigo}`).includes(termino))
      ),
    [productos, termino, filtroCategoria, verInactivos]
  );

  const nuevo = () =>
    setForm({
      id: null,
      codigo: '',
      nombre: '',
      categoria: categorias.find((c) => c.activa)?.nombre ?? '',
      precio: '',
      descuento: '0',
      descripcion: '',
      imagenUrl: null,
      visibleEnTienda: true,
      activo: true,
      stock: Object.fromEntries(sucursales.map((s) => [s.id, '0'])),
    });

  const editar = (p: ProductoAdmin) =>
    setForm({
      id: p.id,
      codigo: p.codigo,
      nombre: p.nombre,
      categoria: p.categoria,
      precio: String(p.precio),
      descuento: String(p.descuentoPorcentaje ?? 0),
      descripcion: p.descripcion,
      imagenUrl: p.imagenUrl,
      visibleEnTienda: p.visibleEnTienda,
      activo: p.activo,
      stock: Object.fromEntries(p.stock.map((s) => [s.sucursalId, String(s.stock)])),
    });

  const cambiarVisible = async (p: ProductoAdmin) => {
    try {
      await adminApi.actualizarProducto(p.id, {
        codigo: p.codigo,
        nombre: p.nombre,
        categoria: p.categoria,
        precio: p.precio,
        descuentoPorcentaje: p.descuentoPorcentaje ?? 0,
        descripcion: p.descripcion,
        imagenUrl: p.imagenUrl,
        visibleEnTienda: !p.visibleEnTienda,
        activo: p.activo,
        stock: [],
      });
      setMensaje({ tipo: 'ok', texto: `${p.nombre} ${p.visibleEnTienda ? 'ya no se muestra' : 'ahora se muestra'} en la tienda.` });
      await cargar();
    } catch (err: any) {
      setMensaje({ tipo: 'err', texto: err.message });
    }
  };

  return (
    <div>
      <div className="card toolbar">
        <div className="toolbar-controls">
          <input placeholder="Buscar por nombre o código…" value={buscar} onChange={(e) => setBuscar(e.target.value)} style={{ marginBottom: 0, minWidth: 240 }} />
          <select value={filtroCategoria} onChange={(e) => setFiltroCategoria(e.target.value)} style={{ marginBottom: 0, width: 'auto' }}>
            <option value="">Todas las categorías</option>
            {categorias.map((c) => (
              <option key={c.id} value={c.nombre}>{c.icono} {c.nombre}</option>
            ))}
          </select>
          <label className="check">
            <input type="checkbox" checked={verInactivos} onChange={(e) => setVerInactivos(e.target.checked)} /> Mostrar desactivados
          </label>
        </div>
        <button className="btn" onClick={nuevo}>+ Agregar producto</button>
      </div>

      <div className="card">
        <table className="tabla-admin">
          <thead>
            <tr>
              <th>Foto</th>
              <th>Producto</th>
              <th>Categoría</th>
              <th>Precio</th>
              <th>Stock</th>
              <th>En la tienda</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {visibles.map((p) => {
              const icono = categorias.find((c) => c.nombre === p.categoria)?.icono ?? '🍞';
              return (
                <tr key={p.id} className={p.activo ? '' : 'fila-inactiva'}>
                  <td>
                    {p.imagenUrl ? (
                      <img className="miniatura" src={urlImagen(p.imagenUrl)!} alt="" />
                    ) : (
                      <span className="miniatura miniatura-vacia" title="Sin foto">{icono}</span>
                    )}
                  </td>
                  <td>
                    <strong>{p.nombre}</strong>
                    <div className="muted">{p.codigo}{!p.activo && ' · desactivado'}</div>
                  </td>
                  <td>{icono} {p.categoria}</td>
                  <td>
                    {p.descuentoPorcentaje > 0 ? (
                      <>
                        <s className="precio-tachado">RD$ {p.precio.toFixed(2)}</s>
                        <strong>RD$ {p.precioFinal.toFixed(2)}</strong>
                        <span className="badge-descuento-mini">-{Number(p.descuentoPorcentaje).toFixed(0)}%</span>
                      </>
                    ) : (
                      <>RD$ {p.precio.toFixed(2)}</>
                    )}
                  </td>
                  <td title={p.stock.map((s) => `${s.sucursalNombre}: ${s.stock}`).join('\n')}>
                    {p.stock.reduce((t, s) => t + s.stock, 0)}
                  </td>
                  <td>
                    <button className={`interruptor ${p.visibleEnTienda ? 'on' : ''}`} onClick={() => cambiarVisible(p)} disabled={!p.activo}
                      aria-label={p.visibleEnTienda ? 'Ocultar de la tienda' : 'Mostrar en la tienda'}>
                      <span />
                    </button>
                  </td>
                  <td><button className="btn btn-secundario" onClick={() => editar(p)}>Editar</button></td>
                </tr>
              );
            })}
            {visibles.length === 0 && (
              <tr><td colSpan={7} className="empty">No hay productos con ese filtro.</td></tr>
            )}
          </tbody>
        </table>
      </div>

      {form && (
        <FormularioProducto
          form={form}
          setForm={setForm}
          categorias={categorias}
          sucursales={sucursales}
          onGuardado={async (texto) => {
            setForm(null);
            setMensaje({ tipo: 'ok', texto });
            await Promise.all([cargar(), onCambio()]);
          }}
        />
      )}
    </div>
  );
}

function FormularioProducto({
  form,
  setForm,
  categorias,
  sucursales,
  onGuardado,
}: {
  form: Formulario;
  setForm: (f: Formulario | null) => void;
  categorias: CategoriaAdmin[];
  sucursales: Sucursal[];
  onGuardado: (texto: string) => Promise<void>;
}) {
  const [subiendo, setSubiendo] = useState(false);
  const [guardando, setGuardando] = useState(false);
  const [aplicando, setAplicando] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const archivoRef = useRef<HTMLInputElement>(null);

  // Igual que «Aplicar % a la categoría» de la app de escritorio
  const aplicarACategoria = async () => {
    setError(null);
    const porcentaje = Number(form.descuento || 0);
    if (Number.isNaN(porcentaje) || porcentaje < 0 || porcentaje >= 100) {
      setError('El descuento debe estar entre 0 y 99.99 %.');
      return;
    }
    const pregunta =
      porcentaje === 0
        ? `¿Quitar el descuento a todos los productos de «${form.categoria}»?`
        : `¿Aplicar ${porcentaje} % de descuento a todos los productos de «${form.categoria}»?`;
    if (!window.confirm(pregunta)) return;

    setAplicando(true);
    try {
      const r = await adminApi.descuentoCategoria(form.categoria, porcentaje);
      await onGuardado(r.mensaje);
    } catch (err: any) {
      setError(err.message);
    } finally {
      setAplicando(false);
    }
  };

  const set = <K extends keyof Formulario>(k: K, v: Formulario[K]) => setForm({ ...form, [k]: v });

  const subir = async (archivo: File | undefined) => {
    if (!archivo) return;
    setError(null);
    setSubiendo(true);
    try {
      const { url } = await adminApi.subirImagen(archivo);
      set('imagenUrl', url);
    } catch (err: any) {
      setError(err.message);
    } finally {
      setSubiendo(false);
      if (archivoRef.current) archivoRef.current.value = '';
    }
  };

  const guardar = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    const precio = Number(form.precio);
    if (!precio || precio <= 0) {
      setError('Escribe un precio mayor que cero.');
      return;
    }
    const descuento = Number(form.descuento || 0);
    if (Number.isNaN(descuento) || descuento < 0 || descuento >= 100) {
      setError('El descuento debe estar entre 0 y 99.99 %.');
      return;
    }
    setGuardando(true);
    try {
      const datos = {
        codigo: form.codigo,
        nombre: form.nombre,
        categoria: form.categoria,
        precio,
        descuentoPorcentaje: descuento,
        descripcion: form.descripcion,
        imagenUrl: form.imagenUrl,
        visibleEnTienda: form.visibleEnTienda,
        activo: form.activo,
        stock: Object.entries(form.stock).map(([sucursalId, v]) => ({ sucursalId, stock: Math.max(0, Math.floor(Number(v) || 0)) })),
      };
      if (form.id) {
        await adminApi.actualizarProducto(form.id, datos);
        await onGuardado(`Se guardaron los cambios de ${form.nombre}.`);
      } else {
        await adminApi.crearProducto(datos);
        await onGuardado(`${form.nombre} se agregó al menú.`);
      }
    } catch (err: any) {
      setError(err.message);
    } finally {
      setGuardando(false);
    }
  };

  return (
    <div className="modal-fondo" role="dialog" aria-modal="true" onClick={() => setForm(null)}>
      <form className="modal-panel" onSubmit={guardar} onClick={(e) => e.stopPropagation()}>
        <div className="modal-head">
          <h3>{form.id ? `Editar ${form.nombre}` : 'Agregar producto'}</h3>
          <button type="button" className="btn-link" onClick={() => setForm(null)}>Cerrar</button>
        </div>

        <div className="form-producto">
          <div className="foto-producto">
            {form.imagenUrl ? (
              <img src={urlImagen(form.imagenUrl)!} alt="Foto del producto" />
            ) : (
              <div className="foto-vacia">Sin foto</div>
            )}
            <input ref={archivoRef} type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={(e) => subir(e.target.files?.[0])} />
            <button type="button" className="btn btn-secundario" disabled={subiendo} onClick={() => archivoRef.current?.click()}>
              {subiendo ? 'Subiendo…' : form.imagenUrl ? 'Cambiar foto' : 'Subir foto'}
            </button>
            {form.imagenUrl && (
              <button type="button" className="btn-link" onClick={() => set('imagenUrl', null)}>Quitar foto</button>
            )}
            <p className="muted">JPG, PNG o WEBP, hasta 5 MB. Mejor si es cuadrada.</p>
          </div>

          <div>
            <label htmlFor="prod-nombre">Nombre</label>
            <input id="prod-nombre" value={form.nombre} onChange={(e) => set('nombre', e.target.value)} required maxLength={80} />

            <div className="fila-2">
              <div>
                <label htmlFor="prod-categoria">Categoría</label>
                <select id="prod-categoria" value={form.categoria} onChange={(e) => set('categoria', e.target.value)} required>
                  <option value="" disabled>Elige una</option>
                  {categorias.map((c) => (
                    <option key={c.id} value={c.nombre}>{c.icono} {c.nombre}{c.activa ? '' : ' (apagada)'}</option>
                  ))}
                </select>
              </div>
              <div>
                <label htmlFor="prod-precio">Precio (RD$)</label>
                <input id="prod-precio" type="number" min="1" step="0.01" value={form.precio} onChange={(e) => set('precio', e.target.value)} required />
              </div>
            </div>

            <div className="fila-2">
              <div>
                <label htmlFor="prod-descuento">Descuento (%)</label>
                <input id="prod-descuento" type="number" min="0" max="99.99" step="0.01" value={form.descuento} onChange={(e) => set('descuento', e.target.value)} />
              </div>
              <div>
                <label>Precio final</label>
                <p className="precio-final">{precioFinalTexto(form.precio, form.descuento)}</p>
              </div>
            </div>
            <button
              type="button"
              className="btn btn-secundario"
              disabled={aplicando || !form.categoria}
              onClick={aplicarACategoria}
              title="Pone este mismo porcentaje a todos los productos de la categoría elegida (con 0 se quita el descuento)"
            >
              {aplicando ? 'Aplicando…' : `Aplicar ${form.descuento || 0} % a toda la categoría`}
            </button>

            <label htmlFor="prod-descripcion">Descripción <span className="muted">(se ve en la tienda)</span></label>
            <textarea id="prod-descripcion" rows={3} maxLength={500} value={form.descripcion} onChange={(e) => set('descripcion', e.target.value)}
              placeholder="Ej.: Pan suave y dulce, ideal para el desayuno." />

            <label htmlFor="prod-codigo">Código <span className="muted">(opcional, se crea solo si lo dejas vacío)</span></label>
            <input id="prod-codigo" value={form.codigo} onChange={(e) => set('codigo', e.target.value.toUpperCase())} maxLength={20} placeholder="Ej.: PAN-003" />

            <label>{form.id ? 'Stock por sucursal' : 'Stock inicial por sucursal'}</label>
            <div className="fila-stock">
              {sucursales.map((s) => (
                <div key={s.id}>
                  <span className="muted">{s.nombre}</span>
                  <input type="number" min="0" aria-label={`Stock en ${s.nombre}`} value={form.stock[s.id] ?? '0'}
                    onChange={(e) => setForm({ ...form, stock: { ...form.stock, [s.id]: e.target.value } })} />
                </div>
              ))}
            </div>

            <label className="check">
              <input type="checkbox" checked={form.visibleEnTienda} onChange={(e) => set('visibleEnTienda', e.target.checked)} />
              Mostrar en la tienda web
            </label>
            <label className="check">
              <input type="checkbox" checked={form.activo} onChange={(e) => set('activo', e.target.checked)} />
              Producto activo (si lo desactivas, deja de venderse también en el POS)
            </label>
          </div>
        </div>

        {error && <div className="alert alert-error" role="alert">{error}</div>}

        <div className="modal-acciones">
          <button type="button" className="btn btn-secundario" onClick={() => setForm(null)}>Cancelar</button>
          <button type="submit" className="btn" disabled={guardando || subiendo}>{guardando ? 'Guardando…' : 'Guardar producto'}</button>
        </div>
      </form>
    </div>
  );
}

function precioFinalTexto(precio: string, descuento: string) {
  const p = Number(precio) || 0;
  const d = Number(descuento) || 0;
  const final = Math.round(p * (100 - d)) / 100;
  return d > 0 ? `RD$ ${final.toFixed(2)} (antes RD$ ${p.toFixed(2)})` : `RD$ ${final.toFixed(2)}`;
}
