import { useEffect, useMemo, useRef, useState } from 'react';
import { Producto } from '../types/dulcepan';

interface Props {
  productos: Producto[];
  value: string; // id del producto seleccionado ('' si no hay)
  onChange: (productoId: string) => void;
  /** Stock opcional por producto (por ejemplo, en la sucursal de origen). */
  stockPorProducto?: Map<string, number>;
  placeholder?: string;
}

const MAX_RESULTADOS = 30;

const normalizar = (t: string) =>
  t.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');

/** Campo de búsqueda con sugerencias para elegir un producto por nombre, código o categoría. */
export default function BuscadorProducto({ productos, value, onChange, stockPorProducto, placeholder }: Props) {
  const seleccionado = productos.find((p) => p.id === value);
  const [texto, setTexto] = useState(seleccionado?.nombre ?? '');
  const [abierto, setAbierto] = useState(false);
  const [activo, setActivo] = useState(0);
  const contenedor = useRef<HTMLDivElement>(null);

  // Si el valor cambia desde fuera (p. ej. se limpia el formulario), sincroniza el texto.
  useEffect(() => {
    setTexto(seleccionado?.nombre ?? '');
  }, [value]); // eslint-disable-line react-hooks/exhaustive-deps

  // Cierra la lista al hacer clic fuera.
  useEffect(() => {
    const cerrar = (e: MouseEvent) => {
      if (contenedor.current && !contenedor.current.contains(e.target as Node)) {
        setAbierto(false);
        setTexto(seleccionado?.nombre ?? '');
      }
    };
    document.addEventListener('mousedown', cerrar);
    return () => document.removeEventListener('mousedown', cerrar);
  }, [seleccionado]);

  const resultados = useMemo(() => {
    const q = normalizar(texto.trim());
    const lista = q
      ? productos.filter((p) => normalizar(`${p.nombre} ${p.codigo} ${p.categoria}`).includes(q))
      : productos;
    return [...lista].sort((a, b) => a.nombre.localeCompare(b.nombre)).slice(0, MAX_RESULTADOS);
  }, [productos, texto]);

  const elegir = (p: Producto) => {
    onChange(p.id);
    setTexto(p.nombre);
    setAbierto(false);
  };

  const onKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'ArrowDown') {
      e.preventDefault();
      setAbierto(true);
      setActivo((i) => Math.min(i + 1, resultados.length - 1));
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setActivo((i) => Math.max(i - 1, 0));
    } else if (e.key === 'Enter' && abierto) {
      e.preventDefault();
      if (resultados[activo]) elegir(resultados[activo]);
    } else if (e.key === 'Escape') {
      setAbierto(false);
    }
  };

  return (
    <div className="buscador-producto" ref={contenedor}>
      <input
        type="search"
        value={texto}
        placeholder={placeholder ?? 'Buscar producto por nombre, código o categoría...'}
        aria-label="Buscar producto"
        autoComplete="off"
        onFocus={() => setAbierto(true)}
        onKeyDown={onKeyDown}
        onChange={(e) => {
          setTexto(e.target.value);
          setAbierto(true);
          setActivo(0);
          if (value) onChange(''); // al escribir se descarta la selección anterior
        }}
      />
      {abierto && (
        <ul className="buscador-producto-lista" role="listbox">
          {resultados.length === 0 && <li className="buscador-producto-vacio">No se encontraron productos.</li>}
          {resultados.map((p, i) => {
            const stock = stockPorProducto?.get(p.id);
            return (
              <li
                key={p.id}
                role="option"
                aria-selected={p.id === value}
                className={i === activo ? 'activo' : ''}
                onMouseEnter={() => setActivo(i)}
                onMouseDown={(e) => {
                  e.preventDefault();
                  elegir(p);
                }}
              >
                <span className="buscador-producto-nombre">{p.nombre}</span>
                <span className="buscador-producto-meta">
                  {p.codigo} · {p.categoria}
                  {stock !== undefined && ` · Stock: ${stock}`}
                </span>
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}
