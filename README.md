# DulcePan 🥐

Sistema para la panadería DulcePan (3 sucursales: Naco, Charles y Los Alcarrizos).
Proyecto de Ingeniería en Software — UNAD.

- **POS y administración** (cajeros y administradores): ventas, caja, reportes, inventario por sucursal,
  transferencias, cuentas por cobrar, pedidos online, chat con clientes e historial de ventas.
- **Tienda web** (clientes): menú con fotos y precios, carrito, retiro en sucursal o delivery,
  pago en línea (modo de prueba) o en tienda, seguimiento del pedido y chat.

## Tecnologías
- Backend: ASP.NET Core (.NET 10), Clean Architecture (Domain / Application / Infrastructure / API), EF Core + SQLite.
- Frontend: React + TypeScript + Vite (`DulcePan.Web` = POS, `DulcePan.Tienda` = tienda web).

## Cómo correrlo (Windows)
1. Instala **.NET SDK 10 o más nuevo** (https://dotnet.microsoft.com/download) y **Node.js LTS** (https://nodejs.org).
2. **Reinicia la PC** después de instalarlos.
3. Clona o descarga este repositorio (botón verde **Code → Download ZIP**) y descomprímelo.
4. Doble clic en **`iniciar-dulcepan.bat`**. No cierres las ventanas negras. La primera vez tarda unos minutos.
5. Abre:
   - Tienda: http://localhost:5174
   - POS / Admin: http://localhost:5173 — usuario `admin`, contraseña `DulcePan2026` (te pide cambiarla al entrar).

La base de datos (`DulcePan.API/dulcepan_sucursal.db`) se crea sola la primera vez, con las sucursales y el catálogo.
Cada persona tiene la suya; no se sube a GitHub.

Más detalles en [LEEME-TIENDA-WEB.md](LEEME-TIENDA-WEB.md).

## Trabajar en equipo
```bash
git clone https://github.com/jo-mita/DulcePan.git
git pull            # antes de empezar, para bajar lo último
git add . && git commit -m "Qué cambiaste"
git push            # para subir tus cambios
```
