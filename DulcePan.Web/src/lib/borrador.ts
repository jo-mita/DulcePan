/** Guarda borradores de formularios en sessionStorage para que sobrevivan al recargar la página. */
export const borrador = {
  leer<T>(clave: string, porDefecto: T): T {
    try {
      const v = sessionStorage.getItem(`dulcepan-web:borrador:${clave}`);
      return v ? (JSON.parse(v) as T) : porDefecto;
    } catch {
      return porDefecto;
    }
  },
  guardar(clave: string, valor: unknown) {
    try {
      sessionStorage.setItem(`dulcepan-web:borrador:${clave}`, JSON.stringify(valor));
    } catch {
      /* se ignora */
    }
  },
  borrar(clave: string) {
    try {
      sessionStorage.removeItem(`dulcepan-web:borrador:${clave}`);
    } catch {
      /* se ignora */
    }
  },
};
