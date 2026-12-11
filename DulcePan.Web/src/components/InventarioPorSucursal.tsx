import { Fragment, useMemo, useState } from 'react';
import { normalizarTexto } from '../lib/texto';
import { InventarioItem, Sucursal } from '../types/dulcepan';

const STOCK_BAJO = 10;

interface Props {
  inventario: InventarioItem[];
  sucursales: Sucursal[];
  /** Sucursal elegida arriba en la barra; se abre en esa por defecto. */
  sucursalInicial: string;
  /** Prellena el panel de transferencia al hacer clic en un producto. */
  onTransferirProducto?: (productoId: string, origenId?: string, destinoId?: string) => void;
}

interface FilaComparativa {
  productoId: string;
  codigo: string;
  nombre: string;
  categoria: string;
  precio: number;
  porSucursal: Record<string, number>;
  total: number;
  tieneBajo: boolean;
}

/** Inventario por sucursal con vista comparativa compacta en "Todas", filtro por categoría y acceso rápido a transferir. */
export default function InventarioPorSucursal({ inventario, sucursales, sucursalInicial, onTransferirProducto }: Props) {
  const [verSucursal, setVerSucursal] = useState<string>(sucursalInicial || 'todas');
  const [categoriaFiltro, setCategoriaFiltro] = useState<string>('');
  const [buscar, setBuscar] = useState('');
  const [soloBajo, setSoloBajo] = useState(false);
  const [colapsadas, setColapsadas] = useState<Record<string, boolean>>({});

  const resumen = useMemo(
    () =>
      sucursales.map((s) => {
        const items = inventario.filter((i) => i.sucursalId === s.id);
        return {
          sucursal: s,
          productos: items.length,
          unidades: items.reduce((t, i) => t + i.stock, 0),
          bajos: items.filter((i) => i.stock < STOCK_BAJO).length,
        };
      }),
    [inventario, sucursales],
  );

  const categoriasDisponibles = useMemo(
    () => Array.from(new Set(inventario.map((i) => i.categoria).filter(Boolean))).sort((a, b) => a.localeCompare(b)),
    [inventario],
  );

  const texto = normalizarTexto(buscar.trim());

  // Vista "Todas": 1 fila por producto comparando las sucursales en columnas (evita 3 tablas gigantes seguidas)
  const comparativaPorCategoria = useMemo(() => {
    if (verSucursal !== 'todas') return [];

    const mapa = new Map<string, FilaComparativa>();
    for (const item of inventario) {
      let fila = mapa.get(item.productoId);
      if (!fila) {
        fila = {
          productoId: item.productoId,
          codigo: item.productoCodigo,
          nombre: item.productoNombre,
          categoria: item.categoria,
          precio: item.precio,
          porSucursal: {},
          total: 0,
          tieneBajo: false,
        };
        mapa.set(item.productoId, fila);
      }
      fila.porSucursal[item.sucursalId] = item.stock;
      fila.total += item.stock;
    }

    const filas = Array.from(mapa.values())
      .map((f) => ({
        ...f,
        tieneBajo: sucursales.some((s) => (f.porSucursal[s.id] ?? 0) < STOCK_BAJO),
      }))
      .filter((f) => (!categoriaFiltro || f.categoria === categoriaFiltro))
      .filter((f) => (!soloBajo || f.tieneBajo))
      .filter((f) => !texto || normalizarTexto(`${f.nombre} ${f.categoria} ${f.codigo}`).includes(texto))
      .sort((a, b) => a.categoria.localeCompare(b.categoria) || a.nombre.localeCompare(b.nombre));

    const porCategoria = new Map<string, FilaComparativa[]>();
    for (const f of filas) {
      porCategoria.set(f.categoria, [...(porCategoria.get(f.categoria) ?? []), f]);
    }
    return Array.from(porCategoria.entries());
  }, [inventario, sucursales, verSucursal, categoriaFiltro, soloBajo, texto]);

  // Vista de una sucursal específica
  const sucursalActiva = useMemo(() => {
    if (verSucursal === 'todas') return null;
    const s = sucursales.find((x) => x.id === verSucursal);
    if (!s) return null;

    const items = inventario
      .filter((i) => i.sucursalId === s.id)
      .filter((i) => (!categoriaFiltro || i.categoria === categoriaFiltro))
      .filter((i) => !soloBajo || i.stock < STOCK_BAJO)
      .filter((i) => !texto || normalizarTexto(`${i.productoNombre} ${i.categoria} ${i.productoCodigo}`).includes(texto))
      .sort((a, b) => a.categoria.localeCompare(b.categoria) || a.productoNombre.localeCompare(b.productoNombre));

    const porCategoria = new Map<string, InventarioItem[]>();
    items.forEach((i) => porCategoria.set(i.categoria, [...(porCategoria.get(i.categoria) ?? []), i]));
    return { sucursal: s, total: items.length, categorias: Array.from(porCategoria.entries()) };
  }, [inventario, sucursales, verSucursal, categoriaFiltro, soloBajo, texto]);

  const totalProductosVisibles =
    verSucursal === 'todas'
      ? comparativaPorCategoria.reduce((n, [, filas]) => n + filas.length, 0)
      : sucursalActiva?.total ?? 0;

  const prepararTransferenciaComparativa = (f: FilaComparativa) => {
    if (!onTransferirProducto || sucursales.length === 0) return;
    const ordenadas = [...sucursales].sort((a, b) => (f.porSucursal[b.id] ?? 0) - (f.porSucursal[a.id] ?? 0));
    const origen = ordenadas[0]?.id;
    const destino = ordenadas.length > 1 ? ordenadas[ordenadas.length - 1]?.id : undefined;
    onTransferirProducto(f.productoId, origen, destino);
  };

  const toggleCategoria = (cat: string) =>
    setColapsadas((prev) => ({ ...prev, [cat]: !prev[cat] }));

  const categoriasActuales =
    verSucursal === 'todas'
      ? comparativaPorCategoria.map(([c]) => c)
      : (sucursalActiva?.categorias.map(([c]) => c) ?? []);
  const hayColapsadas = categoriasActuales.some((c) => colapsadas[c]);
  const alternarTodasCategorias = () => {
    if (hayColapsadas) {
      setColapsadas({});
    } else {
      const mapa: Record<string, boolean> = {};
      categoriasActuales.forEach((c) => { mapa[c] = true; });
      setColapsadas(mapa);
    }
  };

  return (
    <div className="card inv-sucursales">
      <div className="inv-header">
        <div>
          <h3 style={{ margin: 0 }}>Inventario por sucursal</h3>
          <p className="muted" style={{ margin: '0.2rem 0 0' }}>
            {verSucursal === 'todas'
              ? 'Vista comparativa: 1 fila por producto con el stock de todas las sucursales.'
              : `Mostrando stock de ${sucursalActiva?.sucursal.nombre ?? ''}.`}
          </p>
        </div>
        {categoriasActuales.length > 1 && (
          <button type="button" className="btn-link" onClick={alternarTodasCategorias}>
            {hayColapsadas ? 'Expandir categorías' : 'Contraer categorías'}
          </button>
        )}
      </div>

      <div className="inv-resumen">
        {resumen.map((r) => (
          <button
            key={r.sucursal.id}
            type="button"
            className={`inv-resumen-tarjeta ${verSucursal === r.sucursal.id ? 'activa' : ''}`}
            onClick={() => setVerSucursal(verSucursal === r.sucursal.id ? 'todas' : r.sucursal.id)}
            title={verSucursal === r.sucursal.id ? 'Clic para ver todas las sucursales' : `Filtrar por ${r.sucursal.nombre}`}
          >
            <strong>{r.sucursal.nombre}</strong>
            <span>{r.productos} productos · {r.unidades} u.</span>
            {r.bajos > 0 ? <span className="badge badge-danger">{r.bajos} con stock bajo</span> : <span className="badge badge-ok">Stock al día</span>}
          </button>
        ))}
      </div>

      <div className="inv-filtros">
        <div className="inv-pestanas" role="tablist" aria-label="Sucursal">
          <button type="button" role="tab" aria-selected={verSucursal === 'todas'} className={verSucursal === 'todas' ? 'activa' : ''} onClick={() => setVerSucursal('todas')}>
            Todas
          </button>
          {sucursales.map((s) => (
            <button key={s.id} type="button" role="tab" aria-selected={verSucursal === s.id} className={verSucursal === s.id ? 'activa' : ''} onClick={() => setVerSucursal(s.id)}>
              {s.nombre}
            </button>
          ))}
        </div>

        <input type="search" placeholder="Buscar producto, código o categoría…" value={buscar} onChange={(e) => setBuscar(e.target.value)} aria-label="Buscar en el inventario" />

        <select value={categoriaFiltro} onChange={(e) => setCategoriaFiltro(e.target.value)} aria-label="Filtrar por categoría" className="inv-select-cat">
          <option value="">Todas las categorías</option>
          {categoriasDisponibles.map((c) => (
            <option key={c} value={c}>{c}</option>
          ))}
        </select>

        <label className="inv-check">
          <input type="checkbox" checked={soloBajo} onChange={(e) => setSoloBajo(e.target.checked)} /> Solo stock bajo (&lt; {STOCK_BAJO})
        </label>
      </div>

      <div className="inv-meta muted">
        Mostrando {totalProductosVisibles} producto(s){categoriaFiltro ? ` en ${categoriaFiltro}` : ''}.
      </div>

      {totalProductosVisibles === 0 ? (
        <p className="inv-vacio">No hay productos que coincidan con los filtros actuales.</p>
      ) : (
        <div className="inv-tabla-scroll">
          {verSucursal === 'todas' ? (
            <table className="inv-tabla">
              <thead>
                <tr>
                  <th>Código</th>
                  <th>Producto</th>
                  <th>Precio</th>
                  {sucursales.map((s) => (
                    <th key={s.id}>{s.nombre}</th>
                  ))}
                  <th>Total</th>
                  {onTransferirProducto && <th />}
                </tr>
              </thead>
              <tbody>
                {comparativaPorCategoria.map(([categoria, filas]) => {
                  const cerrada = !!colapsadas[categoria];
                  return (
                    <Fragment key={`comp-${categoria}`}>
                      <tr className="inv-categoria">
                        <td colSpan={4 + sucursales.length + (onTransferirProducto ? 1 : 0)}>
                          <button type="button" className="inv-cat-toggle" onClick={() => toggleCategoria(categoria)} aria-expanded={!cerrada}>
                            <span>{cerrada ? '▸' : '▾'} {categoria}</span>
                            <small>{filas.length} producto(s)</small>
                          </button>
                        </td>
                      </tr>
                      {!cerrada &&
                        filas.map((f) => (
                          <tr key={f.productoId}>
                            <td className="inv-codigo">{f.codigo}</td>
                            <td><strong>{f.nombre}</strong></td>
                            <td className="inv-precio">RD$ {f.precio.toFixed(2)}</td>
                            {sucursales.map((s) => {
                              const qty = f.porSucursal[s.id] ?? 0;
                              return (
                                <td key={s.id}>
                                  <span className={qty < STOCK_BAJO ? 'badge badge-danger' : 'badge badge-ok'}>{qty} u.</span>
                                </td>
                              );
                            })}
                            <td><strong>{f.total} u.</strong></td>
                            {onTransferirProducto && (
                              <td>
                                <button
                                  type="button"
                                  className="btn-link inv-btn-transf"
                                  title="Preparar transferencia de este producto"
                                  onClick={() => prepararTransferenciaComparativa(f)}
                                >
                                  ⇄
                                </button>
                              </td>
                            )}
                          </tr>
                        ))}
                    </Fragment>
                  );
                })}
              </tbody>
            </table>
          ) : (
            sucursalActiva && (
              <table className="inv-tabla">
                <thead>
                  <tr>
                    <th>Código</th>
                    <th>Producto</th>
                    <th>Precio</th>
                    <th>Stock</th>
                    {onTransferirProducto && <th />}
                  </tr>
                </thead>
                <tbody>
                  {sucursalActiva.categorias.map(([categoria, items]) => {
                    const cerrada = !!colapsadas[categoria];
                    return (
                      <Fragment key={`${sucursalActiva.sucursal.id}-${categoria}`}>
                        <tr className="inv-categoria">
                          <td colSpan={onTransferirProducto ? 5 : 4}>
                            <button type="button" className="inv-cat-toggle" onClick={() => toggleCategoria(categoria)} aria-expanded={!cerrada}>
                              <span>{cerrada ? '▸' : '▾'} {categoria}</span>
                              <small>{items.length} producto(s)</small>
                            </button>
                          </td>
                        </tr>
                        {!cerrada &&
                          items.map((i) => (
                            <tr key={i.id}>
                              <td className="inv-codigo">{i.productoCodigo}</td>
                              <td><strong>{i.productoNombre}</strong></td>
                              <td className="inv-precio">RD$ {i.precio.toFixed(2)}</td>
                              <td>
                                <span className={i.stock < STOCK_BAJO ? 'badge badge-danger' : 'badge badge-ok'}>{i.stock} u.</span>
                              </td>
                              {onTransferirProducto && (
                                <td>
                                  <button
                                    type="button"
                                    className="btn-link inv-btn-transf"
                                    title={`Transferir ${i.productoNombre} desde ${sucursalActiva.sucursal.nombre}`}
                                    onClick={() => onTransferirProducto(i.productoId, sucursalActiva.sucursal.id)}
                                  >
                                    ⇄
                                  </button>
                                </td>
                              )}
                            </tr>
                          ))}
                      </Fragment>
                    );
                  })}
                </tbody>
              </table>
            )
          )}
        </div>
      )}
    </div>
  );
}
