/** Validación de tarjeta, igual que la de la app de escritorio (ValidadorTarjeta.cs). Los datos no se guardan. */

export const limpiarNumero = (numero: string) => numero.replace(/\D/g, '');

export const ultimos4 = (numero: string) => {
  const n = limpiarNumero(numero);
  return n.length <= 4 ? n : n.slice(-4);
};

/** Algoritmo de Luhn: detecta números de tarjeta mal escritos. */
export function luhnValido(numero: string): boolean {
  const n = limpiarNumero(numero);
  if (n.length < 13 || n.length > 19) return false;
  let suma = 0;
  let doblar = false;
  for (let i = n.length - 1; i >= 0; i--) {
    let d = n.charCodeAt(i) - 48;
    if (doblar) {
      d *= 2;
      if (d > 9) d -= 9;
    }
    suma += d;
    doblar = !doblar;
  }
  return suma % 10 === 0;
}

/** Devuelve el mensaje de error, o null si los datos son válidos. */
export function validarTarjeta(numero: string, vencimiento: string, cvv: string, titular: string, hoy = new Date()): string | null {
  if (!titular.trim()) return 'Escribe el nombre del titular de la tarjeta.';
  if (!luhnValido(numero)) return 'El número de tarjeta no es válido.';

  const m = /^(\d{2})\s*\/?\s*(\d{2})$/.exec(vencimiento.trim());
  if (!m) return 'La fecha de vencimiento debe tener el formato MM/AA.';
  const mes = parseInt(m[1], 10);
  const anio = 2000 + parseInt(m[2], 10);
  if (mes < 1 || mes > 12) return 'El mes de vencimiento no es válido.';
  if (new Date(anio, mes, 1) <= new Date(hoy.getFullYear(), hoy.getMonth(), 1)) return 'La tarjeta está vencida.';

  const codigo = cvv.trim();
  if (codigo.length < 3 || codigo.length > 4 || !/^\d+$/.test(codigo)) return 'El CVV debe tener 3 o 4 dígitos.';
  return null;
}

/** Agrupa el número de 4 en 4 mientras se escribe. */
export const formatearNumero = (valor: string) =>
  limpiarNumero(valor).slice(0, 19).replace(/(.{4})/g, '$1 ').trim();
