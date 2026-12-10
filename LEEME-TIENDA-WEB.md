# DulcePan — Tienda web, pedidos en línea y chat

## Cómo arrancarlo
Doble clic en `iniciar-dulcepan.bat`. Se abren:

| Qué | Dirección | Para quién |
|---|---|---|
| API (.NET 10) | http://localhost:5264 | Lo usan las dos páginas |
| POS | http://localhost:5173 | Empleados |
| Tienda web | http://localhost:5174 | Clientes |

La primera vez tarda más porque descarga los paquetes de NuGet y npm.

## Entrar al sistema interno (POS y administración)
El POS ahora pide usuario y contraseña. La primera vez:

- Usuario: `admin`
- Contraseña temporal: `DulcePan2026`

Al entrar te obliga a crear una contraseña propia (mínimo 8 caracteres, con letras y números).
Después, en **⚙️ Administración → Usuarios**, crea una cuenta para cada empleado:
- **Administrador**: todo, incluida la administración de la tienda web.
- **Cajero**: ventas, caja, pedidos online y chat. No ve la administración.

Cada usuario nuevo entra con una contraseña temporal y la cambia al primer inicio de sesión.
Si alguien la olvida, un administrador la restablece desde la misma pantalla.
Si el que olvidó la contraseña es el propio `admin`: crea un archivo vacío llamado `restablecer-admin.txt` dentro de `DulcePan.API` y reinicia el programa. El admin vuelve a la contraseña inicial (`DulcePan2026`) y debe cambiarla al entrar.

**Usuarios del equipo:** en cualquier computadora donde se abra DulcePan se crean solos `osuriel` (Osias Suriel, Admin),
`lmota` (Lissenny Mota, Admin), `jfeliz` (Jeramell Feliz, Admin) y `jmarte` (Josias Marte, Cajero).
Cada uno entra con la contraseña temporal que le pasó Jeremyh por privado (no está en GitHub) y el sistema le pide cambiarla.
Ojo: cada computadora tiene su propia base de datos, así que la contraseña nueva solo vale en la PC donde se cambió.

Seguridad: la sesión vive en una cookie que el navegador no deja leer a JavaScript, dura 12 h de uso,
y se cierra sola si el administrador desactiva al usuario o le cambia la contraseña.
Tras 8 intentos fallidos, el usuario queda bloqueado 10 minutos (reiniciar el programa lo desbloquea). Las contraseñas se guardan cifradas (PBKDF2).

> Para cambiar la contraseña temporal del primer administrador antes de instalarlo en otro equipo,
> cambia `Seguridad:ContrasenaAdminInicial` en `appsettings.json` (solo se usa si todavía no existe ningún usuario).

## Administración de la tienda web (⚙️ Administración, solo administradores)
- **Productos**: agregar y editar con foto, descripción, precio, categoría y stock por sucursal.
  Interruptor para mostrar u ocultar cada producto en la tienda sin borrarlo.
- **Categorías**: crear secciones nuevas del menú (Galletas, Desayunos…), con ícono, orden y on/off.
  No deja borrar una categoría que todavía tiene productos.
- **Apariencia**: foto del local para el fondo de la portada (si no subes ninguna, se usa la ilustración
  `DulcePan.Tienda/public/fachada-dulcepan.svg`) y **paletas de colores** con un interruptor:
  apagado, la tienda usa sus colores de siempre; encendido, usa la paleta elegida (Chocolate, Pistacho, Fresa, Noche o tus propios colores).
- **Datos del negocio**: teléfono, WhatsApp, correo, redes sociales y descripción.
  - **Horario de la semana**: cada día con su interruptor Abierto/Cerrado y sus horas. La tienda lo muestra en una tabla con el día de hoy resaltado.
  - **Estado de la tienda ahora**: *Según el horario*, *Abierta* o *Cerrada*. Cambia al instante el cartel de la puerta en la portada
    (la ilustración usa `fachada-dulcepan.svg` o `fachada-dulcepan-cerrado.svg`) y el aviso "Abierto ahora / Cerrado ahora".
- **Repartidores**: motorizados para los pedidos a domicilio. En *Pedidos* se elige uno disponible y el pedido pasa a "En camino".

Las fotos se guardan en `DulcePan.API/wwwroot/uploads`. Solo se aceptan JPG, PNG o WebP de hasta 5 MB,
y se revisa que el archivo sea realmente una imagen.

## Qué se agregó

**Tienda web (`DulcePan.Tienda`, React + Vite)**
- Portada con información del negocio, sucursales, horario y redes sociales.
- Menú con los precios y la disponibilidad reales de la sucursal que elija el cliente.
- Carrito → datos del cliente → sucursal de retiro → forma de pago:
  - **Pagar en línea** (pasarela SIMULADA: no se cobra ni se piden datos de tarjeta).
  - **Pagar al retirar**, en efectivo o con tarjeta.
- Código de pedido (`WEB-XXXXXX`) y página para seguir el pedido.
- Chat flotante: asistente virtual que contesta, agrega productos al carrito y pasa a un representante.
  El botón "¡Lo quiero! Pregúntanos" de cada producto abre el chat.

**POS (`DulcePan.Web`)**
- Pestaña **6. Pedidos Online**: llegan solos (se actualiza cada 5 s). Empezar a preparar → Marcar listo → **Facturar y entregar**.
  Facturar crea una venta normal: descuenta inventario, cuenta en caja y sale en reportes (columna "En línea").
- Pestaña **7. Chat Clientes**: el empleado ve las conversaciones, atiende, responde, devuelve al asistente o cierra.

**API**
- Rutas públicas para la tienda: `/api/tienda/...` (catálogo, pedidos, pago, chat). Caja, inventario y reportes NO son públicos.
- Rutas del personal: `/api/pedidos/...` y `/api/chat/...`.
- Tablas nuevas: `Pedidos`, `DetallesPedido`, `ChatConversaciones`, `ChatMensajes`. Se crean solas al arrancar,
  sin borrar los datos que ya existen (`EsquemaTienda.cs`).
- El precio de cada pedido siempre se toma de la base de datos, nunca del navegador.
- Lo que está en pedidos web sin facturar queda **apartado**: la tienda no deja vender más de lo que hay.
- Arreglos: el número de factura ya no se repite si se facturan dos ventas en el mismo segundo,
  y el reporte diario usa la hora de República Dominicana (antes las ventas después de las 8:00 p.m. caían en el día siguiente).

## Delivery (tienda web)
En el carrito el cliente elige **🏪 Retiro en sucursal** o **🛵 Delivery a mi casa**. Con delivery escribe su dirección (y un punto de referencia opcional)
y elige la sucursal que prepara y despacha el pedido.

- **Costos y reglas** (en `DulcePan.API/appsettings.json`, sección `Delivery`; reinicia la API al cambiarlos):
  `CostoEnvio` (RD$ 150), `EnvioGratisDesde` (RD$ 1,500 en productos; 0 = nunca gratis), `PedidoMinimo` (RD$ 300; 0 = sin mínimo),
  `TiempoEstimado`, `Zonas` y `Activo` (en `false` la tienda vuelve a ser solo retiro).
- El envío se calcula **en el servidor**; el navegador solo lo muestra. El total del pedido incluye el envío.
- Pago: en línea (pasarela simulada) o **al recibir**.
- Seguimiento del cliente: Recibido → Preparándose → Listo para salir → **En camino** → Entregado.
- **POS → 6. Pedidos Online**: cada pedido muestra 🛵 Delivery o 🏪 Retiro, la dirección y la referencia. Botón **🛵 Sale el motorista**
  (estado En camino) y luego **Facturar y marcar entregado**. Un pedido en camino sigue apartando su stock hasta facturarse.
- Ojo contable: la factura del POS registra **solo los productos**; el envío queda en el pedido (el POS muestra cuánto cobrar en total).
- El chat (asistente básico y Claude) ya sabe explicar el delivery con estos mismos costos.
- Los pedidos que ya existían quedan como "Retiro"; las columnas nuevas se agregan solas al arrancar.

## Productos dominicanos
Al arrancar, la API agrega **31 productos dominicanos** una sola vez (no toca los que ya existen): quipe, catibía, pastelitos de pollo y de carne,
empanadas de pizza y de queso, yaniqueque, casabe, pan de coco, bizcocho dominicano de ron, quesillo, majarete, habichuelas con dulce,
dulce de leche cortada, coquitos, jugos de chinola y tamarindo, batidas de lechosa y zapote, avena fría, café colado y más.
Entran con descripción, stock por sucursal y las categorías ya existentes. Todos los productos traen **fotos reales**
(`DulcePan.API/wwwroot/catalogo/*.jpg`, 640×640). Al arrancar, la API se las pone una sola vez a los productos que no tienen foto
o que tenían la ilustración vieja; nunca reemplaza una foto subida desde **⚙️ Administración → Productos**. Precios y stock también se ajustan ahí.

## Activar la IA del chat
Sin clave, el chat funciona con un **asistente básico** por palabras clave.
Para usar IA (Claude):
1. Crea una clave en https://console.anthropic.com
2. Ponla en `DulcePan.API/appsettings.Development.json` (o con `dotnet user-secrets`), **no** en GitHub:
   ```json
   { "AsistenteIA": { "ApiKey": "tu-clave" } }
   ```
3. Reinicia la API. En la ventana de la API sale qué asistente está activo, y también en http://localhost:5264/api/health

Si la IA falla (sin internet o clave inválida), contesta el asistente básico automáticamente.

## Cobrar de verdad
`PasarelaSimulada` implementa `IPasarelaPago`. Cuando el negocio se afilie con AZUL o CardNet, se crea otra clase
con su página de pago y se cambia una línea en `Program.cs`. La tarjeta se escribe en la página del banco, nunca en DulcePan.

## Datos de ejemplo
Los datos del negocio (teléfono, correo, horario, redes) empiezan con valores **de ejemplo** de `appsettings.json`.
Cámbialos por los reales en **⚙️ Administración → Datos del negocio**.

## Pendiente para producción
- Usar HTTPS en el servidor (la cookie de sesión debe viajar cifrada).
- Subir la API y la base central a un servidor; la tienda debe hablar con la base central, no con la de una sucursal.
- El POS y la administración se publican como **otra página aparte** (por ejemplo `admin.dulcepan.com`), no dentro de la tienda.
  Aunque alguien encuentre esa dirección, sin usuario y contraseña la API no le entrega ningún dato.

## Lo que vino de la app de escritorio (ya está en el panel web)
Todo lo de la app de escritorio (DulcePan.Desktop) ahora vive en el POS y en la administración web, sin quitar nada de lo que ya había:

- **46 productos con foto y descuentos**: se agregan solos la primera vez que arranca la API (fotos en `DulcePan.API/wwwroot/catalogo`).
  No toca los productos que ya existían. Cada sucursal arranca con el stock que traía la app; se ajusta en **⚙️ Administración → Productos**.
  Las categorías de la app se unieron con las del sistema: Pan → Panadería, Pastel → Repostería, Bebida → Bebidas, Galleta → Galletas;
  Salado y Postres son nuevas. Se pueden renombrar en **Administración → Categorías**.
- **Descuentos**: cada producto tiene su % de descuento y su precio final. El botón **Aplicar % a toda la categoría** (con 0 se quita)
  está en el editor del producto. El POS, la tienda web, los pedidos y el chat cobran siempre el precio con descuento.
- **POS**: fotos, buscador y filtro por categoría, precio tachado con etiqueta de descuento, "Ahorras RD$ …" en la factura.
- **Cobro con Tarjeta o Apple Pay**: igual que la ventana de cobro de la app. La tarjeta se valida (Luhn, vencimiento MM/AA, CVV) y no se guarda;
  solo quedan los últimos 4 dígitos y una referencia. Es un cobro SIMULADO: no mueve dinero real.
- **🧾 Historial de Ventas** (solo administradores): fecha, artículos, método de pago, descuento y total, con el resumen por método.
- **Reportes diarios** y **Control de Caja** también cuentan Apple Pay.
- **Colores**: la paleta de la app (marrón, caramelo, crema, verde y rojo) en todo el panel.
- La contraseña de administrador de la app de escritorio la reemplaza el inicio de sesión con usuarios (Administrador / Cajero).

## Pedidos a domicilio tomados en el POS
En **6. Pedidos Online → + Nuevo pedido a domicilio** el personal registra pedidos que llegan por teléfono o WhatsApp:
nombre, teléfono, dirección exacta, punto de referencia, pago **contra entrega** o **transferencia**, y los productos.
La mercancía queda apartada al instante (ni la tienda web ni el mostrador la pueden vender).
Flujo: Nuevo → (preparando / listo) → **Asignar repartidor** (pasa a *En camino*) → **Facturar y marcar entregado** (guarda la hora de entrega)
o **Cancelar** (la mercancía vuelve a estar disponible).

## Si alguien olvida su contraseña
- Un administrador la restablece en **Administración → Usuarios**.
- Si es el `admin`: crea un archivo vacío `restablecer-admin.txt` dentro de `DulcePan.API` y reinicia el programa.
- Para varios usuarios a la vez: crea `restablecer-usuarios.txt` en `DulcePan.API` con una línea por usuario,
  `usuario=ContraseñaTemporal`, y reinicia. El archivo se borra solo y cada uno debe cambiar su contraseña al entrar.
