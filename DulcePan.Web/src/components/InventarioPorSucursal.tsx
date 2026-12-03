import { Fragment, useMemo, useState } from 'react';
import { InventarioItem, Sucursal } from '../types/dulcepan';

const STOCK_BAJO = 10;

interface Props {
  inventario: InventarioItem[];
  sucursales: Sucursal[];
  /** Sucursal elegida arriba en la barra; se abre en esa por defecto. */
  sucursalInicial: string;
}

/** Inventario de las 3 sucursales, separado por sucursal y ordenado por categoría. */
export default function InventarioPorSucursal({ inventario, sucursales, sucursalInicial }: Props) {
  const [verSucursal, setVerSucursal] = useState<string>(sucursalInicial || 'todas');
  const [buscar, setBuscar] = useState('');
  const [soloBajo, setSoloBajo] = useState(false);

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

  const texto = buscar.trim().toLowerCase();
  const grupos = useMemo(() => {
    const visibles = sucursales.filter((s) => verSucursal === 'todas' || s.id === verSucursal);
    return visibles.map((s) => {
      const items = inventario
        .filter((i) => i.sucursalId === s.id)
        .filter((i) => !soloBajo || i.stock < STOCK_BAJO)
        .filter(
          (i) =>
            !texto ||
            i.productoNombre.toLowerCase().includes(texto) ||
            i.categoria.toLowerCase().includes(texto) ||
            i.productoCodigo.toLowerCase().includes(texto),
        )
        .sort((a, b) => a.categoria.localeCompare(b.categoria) || a.productoNombre.localeCompare(b.productoNombre));
      // Agrupar por categoría dentro de la sucursal
      const porCategoria = new Map<string, InventarioItem[]>();
      items.forEach((i) => porCategoria.set(i.categoria, [...(porCategoria.get(i.categoria) ?? []), i]));
      return { sucursal: s, total: items.length, categorias: Array.from(porCategoria.entries()) };
    });
  }, [inventario, sucursales, verSucursal, soloBajo, texto]);

  return (
    <div className="card inv-sucursales">
      <h3>Inventario por sucursal</h3>

      <div className="inv-resumen">
        {resumen.map((r) => (
          <button
            key={r.sucursal.id}
            type="button"
            className={`inv-resumen-tarjeta ${verSucursal === r.sucursal.id ? 'activa' : ''}`}
            onClick={() => setVerSucursal(r.sucursal.id)}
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
        <input type="search" placeholder="Buscar producto, código o categoría" value={buscar} onChange={(e) => setBuscar(e.target.value)} aria-label="Buscar en el inventario" />
        <label className="inv-check">
          <input type="checkbox" checked={soloBajo} onChange={(e) => setSoloBajo(e.target.checked)} /> Solo stock bajo (menos de {STOCK_BAJO})
        </label>
      </div>

      {grupos.map((g) => (
        <section key={g.sucursal.id} className="inv-grupo">
          <h4>
            {g.sucursal.nombre} <small>{g.total} producto(s)</small>
          </h4>
          {g.total === 0 ? (
            <p className="inv-vacio">No hay productos que coincidan.</p>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Código</th>
                  <th>Producto</th>
                  <th>Precio</th>
                  <th>Stock</th>
                </tr>
              </thead>
              <tbody>
                {g.categorias.map(([categoria, items]) => (
                  <Fragment key={`${g.sucursal.id}-${categoria}`}>
                    <tr className="inv-categoria">
                      <td colSpan={4}>{categoria}</td>
                    </tr>
                    {items.map((i) => (
                      <tr key={i.id}>
                        <td className="inv-codigo">{i.productoCodigo}</td>
                        <td>{i.productoNombre}</td>
                        <td>RD$ {i.precio.toFixed(2)}</td>
                        <td>
                          <span className={i.stock < STOCK_BAJO ? 'badge badge-danger' : 'badge badge-ok'}>{i.stock} u.</span>
                        </td>
                      </tr>
                    ))}
                  </Fragment>
                ))}
              </tbody>
            </table>
          )}
        </section>
      ))}
    </div>
  );
}
