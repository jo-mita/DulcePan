import { HorarioDia, NegocioInfo } from '../types';

const DIAS = ['Domingo', 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado'];
/** Lunes primero, domingo al final, como se lee un horario en RD. */
const ORDEN = [1, 2, 3, 4, 5, 6, 0];

export function hora12(hhmm: string) {
  const [h, m] = hhmm.split(':').map(Number);
  if (Number.isNaN(h)) return hhmm;
  const h12 = h % 12 === 0 ? 12 : h % 12;
  return `${h12}:${String(m).padStart(2, '0')} ${h < 12 ? 'a.m.' : 'p.m.'}`;
}

/** Hora actual en República Dominicana (UTC-4, no cambia la hora en el año). */
function ahoraRd() {
  const utc = Date.now() + new Date().getTimezoneOffset() * 60000;
  const rd = new Date(utc - 4 * 3600000);
  return { dia: rd.getDay(), minutos: rd.getHours() * 60 + rd.getMinutes() };
}

const aMinutos = (hhmm: string) => {
  const [h, m] = hhmm.split(':').map(Number);
  return h * 60 + m;
};

/** Texto corto para debajo de los botones de la portada: "Hoy hasta 9:00 p.m." o "Abre mañana a las 6:00 a.m." */
export function detalleEstado(info: NegocioInfo): string {
  const semana = info.horarioSemanal;
  if (!semana?.length) return '';
  const { dia, minutos } = ahoraRd();
  const hoy = semana.find((d) => d.dia === dia);

  if (info.abiertoAhora) {
    if (info.estadoTienda === 'auto' && hoy?.abierto) return `Hoy hasta las ${hora12(hoy.cierra)}`;
    return 'Te esperamos en la tienda';
  }
  if (info.estadoTienda === 'cerrado') return 'Cerrado por el momento';

  // Próxima apertura: hoy más tarde o en los próximos 7 días
  if (hoy?.abierto && minutos < aMinutos(hoy.abre)) return `Abre hoy a las ${hora12(hoy.abre)}`;
  for (let i = 1; i <= 7; i++) {
    const d = semana.find((x) => x.dia === (dia + i) % 7);
    if (d?.abierto) return `Abre ${i === 1 ? 'mañana' : `el ${DIAS[d.dia].toLowerCase()}`} a las ${hora12(d.abre)}`;
  }
  return '';
}

/** Etiqueta de la portada: punto verde/rojo + "Abierto ahora" / "Cerrado ahora". */
export function EstadoTienda({ info }: { info: NegocioInfo }) {
  const detalle = detalleEstado(info);
  return (
    <p className={`estado-tienda ${info.abiertoAhora ? 'abierta' : 'cerrada'}`} role="status">
      <span className="estado-punto" aria-hidden="true" />
      <strong>{info.abiertoAhora ? 'Abierto ahora' : 'Cerrado ahora'}</strong>
      {detalle && <span className="estado-detalle">{detalle}</span>}
    </p>
  );
}

/** Tabla del horario de la semana, con el día de hoy resaltado. */
export function HorarioSemana({ semana, diaHoy }: { semana: HorarioDia[]; diaHoy: number }) {
  const porDia = new Map(semana.map((d) => [d.dia, d]));
  return (
    <div className="horario-tarjeta">
      <h3>Horario</h3>
      <table className="horario-tabla">
        <tbody>
          {ORDEN.map((n) => {
            const d = porDia.get(n);
            const esHoy = n === diaHoy;
            return (
              <tr key={n} className={esHoy ? 'hoy' : ''} aria-current={esHoy ? 'date' : undefined}>
                <th scope="row">
                  {DIAS[n]}
                  {esHoy && <span className="horario-hoy">Hoy</span>}
                </th>
                <td>
                  {d?.abierto ? (
                    <span className="horario-horas">
                      {hora12(d.abre)} – {hora12(d.cierra)}
                    </span>
                  ) : (
                    <span className="horario-cerrado">Cerrado</span>
                  )}
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
