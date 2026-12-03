import { VentaResponse } from '../types/dulcepan';

export const nombreMetodo = (v: Pick<VentaResponse, 'metodoPago' | 'ultimosDigitos'>) => {
  switch (v.metodoPago) {
    case 'Tarjeta':
      return v.ultimosDigitos ? `Tarjeta •••• ${v.ultimosDigitos}` : 'Tarjeta';
    case 'ApplePay':
      return 'Apple Pay';
    case 'Credito':
      return 'Crédito (fiado)';
    case 'Online':
      return 'En línea';
    default:
      return v.metodoPago;
  }
};

/** Historial de ventas de la app de escritorio, solo para administradores. */
export function HistorialVentas({ ventas }: { ventas: VentaResponse[] }) {
  const porMetodo = (m: string) => ventas.filter((v) => v.metodoPago === m).reduce((t, v) => t + v.total, 0);
  const total = ventas.reduce((t, v) => t + v.total, 0);
  const descuentos = ventas.reduce((t, v) => t + (v.descuentoTotal ?? 0), 0);

  return (
    <div>
      <div className="card resumen-historial">
        <strong>Ventas: {ventas.length}</strong>
        <span>Total: RD$ {total.toFixed(2)}</span>
        <span>Efectivo: RD$ {porMetodo('Efectivo').toFixed(2)}</span>
        <span>Tarjeta: RD$ {porMetodo('Tarjeta').toFixed(2)}</span>
        <span>Apple Pay: RD$ {porMetodo('ApplePay').toFixed(2)}</span>
        <span>Crédito: RD$ {porMetodo('Credito').toFixed(2)}</span>
        <span>En línea: RD$ {porMetodo('Online').toFixed(2)}</span>
        <span className="texto-ahorro">Descuentos: RD$ {descuentos.toFixed(2)}</span>
      </div>

      <div className="card">
        <h3>Historial de ventas</h3>
        <table>
          <thead>
            <tr>
              <th>Fecha</th>
              <th>Factura</th>
              <th>Sucursal</th>
              <th>Artículos</th>
              <th>Método de pago</th>
              <th>Descuento (RD$)</th>
              <th>Total (RD$)</th>
            </tr>
          </thead>
          <tbody>
            {ventas.map((v) => (
              <tr key={v.id}>
                <td>{new Date(v.fechaUtc).toLocaleString('es-DO')}</td>
                <td>{v.numeroFactura}</td>
                <td>{v.sucursalNombre}</td>
                <td>{v.articulos}</td>
                <td title={v.referenciaPago ? `Referencia: ${v.referenciaPago}` : undefined}>{nombreMetodo(v)}</td>
                <td className={v.descuentoTotal > 0 ? 'texto-descuento' : ''}>{v.descuentoTotal > 0 ? v.descuentoTotal.toFixed(2) : '—'}</td>
                <td><strong>{v.total.toFixed(2)}</strong></td>
              </tr>
            ))}
            {ventas.length === 0 && (
              <tr><td colSpan={7} className="empty">Todavía no hay ventas registradas.</td></tr>
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}
