import { useCallback, useEffect, useMemo, useState } from 'react';
import { EstadoTienda, HorarioSemana } from './components/Horario';
import { almacen, borrador, rd, tiendaApi, urlImagen } from './api';
import { BotonTema } from './components/BotonTema';
import { BannerCookies } from './components/BannerCookies';
import { Carrito } from './components/Carrito';
import { ChatWidget } from './components/ChatWidget';
import { EstadoPedido } from './components/EstadoPedido';
import { Pasarela } from './components/Pasarela';
import { ConsentimientoCookies, leerConsentimientoCookies } from './cookies';
import { aplicarApariencia } from './paletas';
import { normalizarTexto } from './texto';
import { AccionCarrito, Categoria, ItemCarrito, NegocioInfo, Pedido, Producto, Sucursal } from './types';

// La ilustración del local: el cartel de la puerta dice "Abierto" o "Cerrado" según el estado de la tienda
const PORTADA_ABIERTO = '/fachada-dulcepan.svg';
const PORTADA_CERRADO = '/fachada-dulcepan-cerrado.svg';

export function App() {
  const [info, setInfo] = useState<NegocioInfo | null>(null);
  const [sucursales, setSucursales] = useState<Sucursal[]>([]);
  const [productos, setProductos] = useState<Producto[]>([]);
  const [listaCategorias, setListaCategorias] = useState<Categoria[]>([]);
  const [sucursalId, setSucursalIdState] = useState<string>(almacen.leer('sucursal', ''));
  const [categoria, setCategoria] = useState<string>('Todo');
  const [busqueda, setBusqueda] = useState<string>('');
  const [carrito, setCarrito] = useState<ItemCarrito[]>(almacen.leer('carrito', []));
  const [carritoAbierto, setCarritoAbierto] = useState<boolean>(() => borrador.leer('carritoAbierto', false));
  const [chatAbierto, setChatAbierto] = useState<boolean>(() => borrador.leer('chatAbierto', false));
  const [semillaChat, setSemillaChat] = useState<string | null>(null);
  const [pedidoPorPagar, setPedidoPorPagar] = useState<Pedido | null>(null);
  const [estadoVisible, setEstadoVisible] = useState<{ pedido: Pedido | null; nuevo: boolean } | null>(null);
  const [aviso, setAviso] = useState<string | null>(null);
  const [errorCarga, setErrorCarga] = useState<string | null>(null);
  const [consentimientoCookies, setConsentimientoCookies] = useState<ConsentimientoCookies | null>(leerConsentimientoCookies);
  const [bannerCookiesAbierto, setBannerCookiesAbierto] = useState<boolean>(() => leerConsentimientoCookies() === null);

  const setSucursalId = (id: string) => {
    setSucursalIdState(id);
    almacen.guardar('sucursal', id);
  };

  // Datos iniciales
  useEffect(() => {
    Promise.all([tiendaApi.info(), tiendaApi.sucursales(), tiendaApi.categorias()])
      .then(([i, s, c]) => {
        setInfo(i);
        aplicarApariencia(i.apariencia);
        setSucursales(s);
        setListaCategorias(c);
        if (!s.some((x) => x.id === sucursalId) && s.length > 0) setSucursalId(s[0].id);
      })
      .catch((e) => setErrorCarga(e.message));

    const pagoPendiente = borrador.leer<string | null>('pedidoPorPagarCodigo', null);
    if (pagoPendiente) {
      tiendaApi
        .pedido(pagoPendiente)
        .then((p) => {
          if (p.estado === 'Nuevo' && p.formaPago === 'EnLinea' && p.estadoPago !== 'Pagado') {
            setPedidoPorPagar(p);
          } else {
            borrador.borrar('pedidoPorPagarCodigo');
          }
        })
        .catch(() => borrador.borrar('pedidoPorPagarCodigo'));
    }
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  // Si el admin abre o cierra la tienda (o llega la hora), la portada y el cartel se actualizan solos
  useEffect(() => {
    const t = setInterval(() => {
      tiendaApi.info().then(setInfo).catch(() => undefined);
    }, 60_000);
    return () => clearInterval(t);
  }, []);

  // Productos con la disponibilidad de la sucursal elegida
  const cargarProductos = useCallback(async () => {
    if (!sucursalId) return;
    try {
      setProductos(await tiendaApi.productos(sucursalId));
      setErrorCarga(null);
    } catch (e: any) {
      setErrorCarga(e.message);
    }
  }, [sucursalId]);

  useEffect(() => {
    cargarProductos();
  }, [cargarProductos]);

  useEffect(() => almacen.guardar('carrito', carrito), [carrito]);
  useEffect(() => borrador.guardar('carritoAbierto', carritoAbierto), [carritoAbierto]);
  useEffect(() => borrador.guardar('chatAbierto', chatAbierto), [chatAbierto]);
  useEffect(() => {
    if (pedidoPorPagar) borrador.guardar('pedidoPorPagarCodigo', pedidoPorPagar.codigo);
    else borrador.borrar('pedidoPorPagarCodigo');
  }, [pedidoPorPagar]);

  useEffect(() => {
    if (!aviso) return;
    const t = setTimeout(() => setAviso(null), 4500);
    return () => clearTimeout(t);
  }, [aviso]);

  // Categorías en el orden del admin; solo las que tienen productos en el menú
  const iconoDe = useMemo(() => {
    const mapa = new Map(listaCategorias.map((c) => [c.nombre, c.icono]));
    return (nombre: string) => mapa.get(nombre) || '🍞';
  }, [listaCategorias]);
  const categorias = useMemo(() => {
    const conProductos = new Set(productos.map((p) => p.categoria));
    const ordenadas = listaCategorias.map((c) => c.nombre).filter((n) => conProductos.has(n));
    const sueltas = Array.from(conProductos).filter((n) => !ordenadas.includes(n));
    return ['Todo', ...ordenadas, ...sueltas];
  }, [productos, listaCategorias]);
  useEffect(() => {
    if (categoria !== 'Todo' && !categorias.includes(categoria)) setCategoria('Todo');
  }, [categorias, categoria]);

  const portada =
    urlImagen(info?.apariencia?.portadaImagenUrl) ?? (info && !info.abiertoAhora ? PORTADA_CERRADO : PORTADA_ABIERTO);
  const termino = normalizarTexto(busqueda.trim());
  const visibles = useMemo(
    () =>
      productos.filter((p) => {
        if (categoria !== 'Todo' && p.categoria !== categoria) return false;
        if (!termino) return true;
        return normalizarTexto(`${p.nombre} ${p.categoria} ${p.descripcion}`).includes(termino);
      }),
    [productos, categoria, termino]
  );

  const etiquetasVitrina = useMemo(
    () => [...productos].filter((p) => p.disponible > 0).sort((a, b) => a.precio - b.precio).slice(0, 3),
    [productos]
  );

  const sucursalActual = sucursales.find((s) => s.id === sucursalId);
  const unidades = carrito.reduce((n, i) => n + i.cantidad, 0);
  const total = carrito.reduce((t, i) => t + i.precio * i.cantidad, 0);

  const cantidadEnCarrito = (id: string) => carrito.find((i) => i.productoId === id)?.cantidad ?? 0;

  const cambiarCantidad = (productoId: string, cantidad: number) => {
    setCarrito((prev) => {
      if (cantidad <= 0) return prev.filter((i) => i.productoId !== productoId);
      return prev.map((i) => (i.productoId === productoId ? { ...i, cantidad: Math.min(cantidad, 50) } : i));
    });
  };

  const agregar = (p: { id: string; nombre: string; precio: number }, cantidad = 1) => {
    setCarrito((prev) => {
      const existe = prev.find((i) => i.productoId === p.id);
      if (existe) return prev.map((i) => (i.productoId === p.id ? { ...i, cantidad: Math.min(i.cantidad + cantidad, 50) } : i));
      return [...prev, { productoId: p.id, nombre: p.nombre, precio: p.precio, cantidad: Math.min(cantidad, 50) }];
    });
  };

  const recibirAccionesChat = (acciones: AccionCarrito[]) => {
    acciones.forEach((a) => agregar({ id: a.productoId, nombre: a.nombre, precio: a.precio }, a.cantidad));
    setAviso(
      acciones.length === 1
        ? `Agregamos ${acciones[0].cantidad} × ${acciones[0].nombre} a tu pedido.`
        : `Agregamos ${acciones.length} productos a tu pedido.`
    );
  };

  const loQuiero = (p: Producto) => {
    setSemillaChat(`Hola, me interesa ${p.nombre}.`);
    setChatAbierto(true);
  };

  const pedidoCreado = (pedido: Pedido) => {
    setCarrito([]);
    setCarritoAbierto(false);
    almacen.guardar('ultimoPedido', pedido.codigo);
    cargarProductos();
    if (pedido.formaPago === 'EnLinea') setPedidoPorPagar(pedido);
    else setEstadoVisible({ pedido, nuevo: true });
  };

  return (
    <>
      <a className="saltar" href="#menu">Saltar al menú</a>

      <header className="barra">
        <a className="marca" href="#inicio">
          <img className="marca-logo" src="/logo-dulcepan.png" alt="" aria-hidden="true" />
          {info?.nombre ?? 'DulcePan'}
        </a>
        <nav className="barra-nav" aria-label="Principal">
          <a href="#menu">Menú</a>
          <a href="#sucursales">Sucursales</a>
          <button className="link-btn" onClick={() => setEstadoVisible({ pedido: null, nuevo: false })}>Seguir mi pedido</button>
        </nav>
        <BotonTema />
        <button className="carrito-btn" onClick={() => setCarritoAbierto(true)} aria-label={`Ver pedido, ${unidades} artículos`}>
          <span aria-hidden="true">🛍️</span>
          <span className="carrito-btn-texto">{unidades > 0 ? rd(total) : 'Tu pedido'}</span>
          {unidades > 0 && <span className="carrito-contador">{unidades}</span>}
        </button>
      </header>

      <main>
        {/* ---------- Portada ---------- */}
        <section className="portada" id="inicio" style={{ ['--portada-img' as string]: `url("${portada}")` }}>
          <div className="portada-texto">
            <img className="portada-logo" src="/logo-dulcepan.png" alt="Logo DulcePan" />
            <h1>{info?.delivery.activo ? 'Pan caliente, en tu mesa.' : 'Pan caliente, listo para recoger.'}</h1>
            <p>
              {info?.descripcion ||
                (info?.delivery.activo
                  ? 'Escoge en el menú, paga en línea o al recibir, y pásalo a buscar o pídelo a domicilio.'
                  : 'Escoge en el menú, paga en línea o al llegar, y pásalo a buscar a la sucursal que te quede cerca.')}
            </p>
            <div className="portada-botones">
              <a className="btn btn-amarillo btn-grande" href="#menu">Ver el menú</a>
              <button className="btn btn-borde" onClick={() => setChatAbierto(true)}>Escríbenos</button>
            </div>
            {info?.horarioSemanal?.length ? <EstadoTienda info={info} /> : null}
          </div>

          {etiquetasVitrina.length > 0 && (
            <ul className="etiquetas-colgantes" aria-label="Algunos precios de hoy">
              {etiquetasVitrina.map((p, i) => (
                <li key={p.id} className={`etiqueta etiqueta-${i}`}>
                  <span className="etiqueta-icono" aria-hidden="true">{iconoDe(p.categoria)}</span>
                  <span className="etiqueta-nombre">{p.nombre}</span>
                  <span className="etiqueta-precio">{rd(p.precio)}</span>
                </li>
              ))}
            </ul>
          )}
        </section>

        {/* ---------- Menú ---------- */}
        <section className="menu" id="menu" aria-labelledby="titulo-menu">
          {info?.delivery.activo && (
            <p className="banner-delivery">
              <span aria-hidden="true">🛵</span>
              <span>
                <strong>Delivery disponible</strong> · envío {rd(info.delivery.costoEnvio)}
                {info.delivery.envioGratisDesde > 0 && <> (gratis desde {rd(info.delivery.envioGratisDesde)})</>}
                {' · '}{info.delivery.tiempoEstimado}. Lo eliges al confirmar tu pedido.
              </span>
            </p>
          )}
          <div className="menu-encabezado">
            <h2 id="titulo-menu">El menú de hoy</h2>
            <div className="selector-sucursal" role="radiogroup" aria-label="Sucursal que prepara tu pedido">
              <span>{info?.delivery.activo ? 'Sucursal' : 'Retiras en'}</span>
              {sucursales.map((s) => (
                <button
                  key={s.id}
                  role="radio"
                  aria-checked={s.id === sucursalId}
                  className={s.id === sucursalId ? 'activo' : ''}
                  onClick={() => setSucursalId(s.id)}
                >
                  {s.nombre}
                </button>
              ))}
            </div>
          </div>

          <div className="menu-buscador">
            <span className="menu-buscador-icono" aria-hidden="true">🔍</span>
            <input
              type="search"
              value={busqueda}
              onChange={(e) => setBusqueda(e.target.value)}
              placeholder="Buscar producto o ingrediente (ej. pan sobao, bizcocho, coco)…"
              aria-label="Buscar producto en el menú"
            />
            {busqueda && (
              <button
                type="button"
                className="menu-buscador-limpiar"
                onClick={() => setBusqueda('')}
                aria-label="Limpiar búsqueda"
              >
                ✕
              </button>
            )}
          </div>

          <div className="categorias" role="tablist" aria-label="Categorías">
            {categorias.map((c) => (
              <button key={c} role="tab" aria-selected={c === categoria} className={c === categoria ? 'activa' : ''} onClick={() => setCategoria(c)}>
                {c !== 'Todo' && <span aria-hidden="true">{iconoDe(c)} </span>}
                {c}
              </button>
            ))}
          </div>

          {errorCarga && (
            <div className="error-carga" role="alert">
              <p>{errorCarga}</p>
              <button className="btn" onClick={cargarProductos}>Intentar de nuevo</button>
            </div>
          )}

          {termino && (
            <p className="menu-busqueda-estado muted">
              Mostrando {visibles.length} {visibles.length === 1 ? 'producto' : 'productos'} para «{busqueda.trim()}»
              {categoria !== 'Todo' && (
                <>
                  {' '}en {categoria} ·{' '}
                  <button type="button" className="btn-texto" onClick={() => setCategoria('Todo')}>
                    Buscar en Todo
                  </button>
                </>
              )}
            </p>
          )}

          {visibles.length === 0 && !errorCarga ? (
            <div className="menu-vacio">
              <p>No encontramos productos que coincidan{termino ? ` con «${busqueda.trim()}»` : ''}.</p>
              <div className="menu-vacio-acciones">
                {busqueda && (
                  <button type="button" className="btn" onClick={() => setBusqueda('')}>
                    Limpiar búsqueda
                  </button>
                )}
                {categoria !== 'Todo' && (
                  <button type="button" className="btn btn-claro" onClick={() => setCategoria('Todo')}>
                    Ver todas las categorías
                  </button>
                )}
              </div>
            </div>
          ) : (
            <ul className="estante-productos">
            {visibles.map((p) => {
              const enCarrito = cantidadEnCarrito(p.id);
              const agotado = p.disponible <= 0;
              const foto = urlImagen(p.imagenUrl);
              return (
                <li key={p.id} className={`producto ${agotado ? 'agotado' : ''} ${foto ? 'con-foto' : ''}`}>
                  {foto ? (
                    <img className="producto-foto" src={foto} alt={p.nombre} loading="lazy" />
                  ) : (
                    <div className="producto-icono" aria-hidden="true">{iconoDe(p.categoria)}</div>
                  )}
                  <div className="producto-info">
                    <span className="producto-categoria">{p.categoria}</span>
                    <h3>{p.nombre}</h3>
                    {p.descripcion && <p className="producto-descripcion">{p.descripcion}</p>}
                    <p className="producto-stock">
                      {agotado
                        ? `Agotado en ${sucursalActual?.nombre ?? 'esta sucursal'}`
                        : p.disponible <= 10
                          ? `Quedan ${p.disponible} en ${sucursalActual?.nombre}`
                          : `Disponible en ${sucursalActual?.nombre}`}
                    </p>
                  </div>
                  <div className="producto-compra">
                  <span className="precio-tag">{rd(p.precio)}</span>
                    {enCarrito > 0 ? (
                      <div className="cantidad">
                        <button onClick={() => cambiarCantidad(p.id, enCarrito - 1)} aria-label={`Quitar un ${p.nombre}`}>−</button>
                        <span aria-live="polite">{enCarrito}</span>
                        <button
                          onClick={() => cambiarCantidad(p.id, enCarrito + 1)}
                          disabled={enCarrito >= Math.min(50, p.disponible)}
                          aria-label={`Agregar otro ${p.nombre}`}
                        >
                          +
                        </button>
                      </div>
                    ) : (
                      <button className="btn" disabled={agotado} onClick={() => agregar(p)}>Agregar</button>
                    )}
                  </div>
                  <button className="btn-texto producto-loquiero" onClick={() => loQuiero(p)}>¡Lo quiero! Pregúntanos</button>
                </li>
              );
            })}
          </ul>
          )}
        </section>

        {/* ---------- Sucursales ---------- */}
        <section className="sucursales" id="sucursales" aria-labelledby="titulo-sucursales">
          <h2 id="titulo-sucursales">{info?.delivery.activo ? 'Nuestras sucursales' : 'Dónde recoger tu pedido'}</h2>
          <ul>
            {sucursales.map((s) => (
              <li key={s.id}>
                <h3>{s.nombre}</h3>
                <p>{s.direccion}</p>
                <a href={`https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(`DulcePan ${s.direccion}, República Dominicana`)}`} target="_blank" rel="noreferrer">
                  Ver en el mapa
                </a>
              </li>
            ))}
          </ul>
          {info?.horarioSemanal?.length ? <HorarioSemana semana={info.horarioSemanal} diaHoy={info.diaHoy} /> : null}
        </section>
      </main>

      <footer className="pie">
        <div className="pie-marca-fila">
          <img className="pie-logo" src="/logo-dulcepan.png" alt="" aria-hidden="true" />
          <div>
            <strong className="pie-marca">{info?.nombre ?? 'DulcePan'}</strong>
            <p>{info?.eslogan}</p>
          </div>
        </div>
        <div className="pie-contacto">
          {info?.telefono && <a href={`tel:${info.telefono}`}>{info.telefono}</a>}
          {info?.whatsApp && <a href={`https://wa.me/${info.whatsApp}`} target="_blank" rel="noreferrer">WhatsApp</a>}
          {info?.email && <a href={`mailto:${info.email}`}>{info.email}</a>}
        </div>
        <div className="pie-redes" aria-label="Redes sociales">
          {info?.redes.instagram && <a href={info.redes.instagram} target="_blank" rel="noreferrer">Instagram</a>}
          {info?.redes.facebook && <a href={info.redes.facebook} target="_blank" rel="noreferrer">Facebook</a>}
          {info?.redes.tikTok && <a href={info.redes.tikTok} target="_blank" rel="noreferrer">TikTok</a>}
        </div>
        <p className="pie-legal">
          © {new Date().getFullYear()} {info?.nombre ?? 'DulcePan'}. Nunca te pediremos los datos de tu tarjeta por chat.
          {' · '}
          <button type="button" className="pie-cookies-btn" onClick={() => setBannerCookiesAbierto(true)}>
            Preferencias de cookies
          </button>
        </p>
      </footer>

      <Carrito
        abierto={carritoAbierto}
        onCerrar={() => setCarritoAbierto(false)}
        items={carrito}
        productos={productos}
        sucursales={sucursales}
        sucursalId={sucursalId}
        setSucursalId={setSucursalId}
        cambiarCantidad={cambiarCantidad}
        pasarelaSimulada={info?.pasarela.esSimulada ?? true}
        delivery={info?.delivery}
        onPedidoCreado={pedidoCreado}
      />

      {pedidoPorPagar && (
        <Pasarela
          pedido={pedidoPorPagar}
          esPrueba={info?.pasarela.esSimulada ?? true}
          onTerminar={(p) => {
            setPedidoPorPagar(null);
            setEstadoVisible({ pedido: p, nuevo: true });
          }}
          onCancelar={(p) => {
            setPedidoPorPagar(null);
            setCarrito((actual) =>
              actual.length > 0
                ? actual
                : p.detalles.map((d) => ({
                    productoId: d.productoId,
                    nombre: d.nombre,
                    precio: d.precioUnitario,
                    cantidad: d.cantidad,
                  }))
            );
            almacen.borrar('ultimoPedido');
            cargarProductos();
            setAviso('Pago cancelado. Tus productos siguen en tu pedido.');
          }}
        />
      )}

      {estadoVisible && (
        <EstadoPedido
          pedidoInicial={estadoVisible.pedido}
          recienCreado={estadoVisible.nuevo}
          onCerrar={() => setEstadoVisible(null)}
        />
      )}

      {aviso && (
        <div className="aviso" role="status">
          {aviso}
          <button onClick={() => { setAviso(null); setCarritoAbierto(true); }}>Ver pedido</button>
        </div>
      )}

      <ChatWidget
        abierto={chatAbierto}
        setAbierto={setChatAbierto}
        semilla={semillaChat}
        limpiarSemilla={() => setSemillaChat(null)}
        onAcciones={recibirAccionesChat}
        nombreNegocio={info?.nombre ?? 'DulcePan'}
      />

      <BannerCookies
        visible={bannerCookiesAbierto}
        consentimientoActual={consentimientoCookies}
        onCerrar={(eleccion) => {
          setConsentimientoCookies(eleccion);
          setBannerCookiesAbierto(false);
        }}
      />
    </>
  );
}
