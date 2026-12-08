using System.Text.Json;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Application.Services;

public class VentaService(IDulcePanDbContext db)
{
    /// <param name="cargoEnvio">Costo del delivery de un pedido web; se suma al total de la venta.</param>
    /// <param name="preciosPactados">Precio por producto que el cliente ya aceptó (o pagó) en su pedido web.</param>
    public async Task<VentaResponseDto> RegistrarVentaAsync(
        CrearVentaRequest request,
        decimal cargoEnvio = 0,
        IReadOnlyDictionary<Guid, decimal>? preciosPactados = null,
        Guid? pedidoId = null)
    {
        if (request.Items == null || request.Items.Count == 0)
            throw new InvalidOperationException("La venta debe tener al menos un producto.");

        // "Online" = pedido de la tienda web ya cobrado por la pasarela (no entra efectivo a la gaveta)
        // "Transferencia" = pedido a domicilio pagado por transferencia bancaria (tampoco entra a la gaveta)
        string[] metodosValidos = ["Efectivo", "Tarjeta", "ApplePay", "Credito", "Online", "Transferencia"];
        if (!metodosValidos.Contains(request.MetodoPago))
            throw new InvalidOperationException("Método de pago no válido.");

        // Cobro con tarjeta (igual que la app de escritorio): se validan los datos antes de tocar el inventario.
        // Los datos de la tarjeta NO se guardan; solo los últimos 4 dígitos y una referencia.
        string? ultimosDigitos = null;
        string? referenciaPago = null;
        if (request.MetodoPago == "Tarjeta")
        {
            // El POS web siempre manda los datos de la tarjeta y se validan (Luhn, vencimiento, CVV).
            // Si no llegan (p. ej. al facturar un pedido web que se pagó con el terminal de la tienda), se registra sin ellos.
            var traeDatosTarjeta = !string.IsNullOrWhiteSpace(request.NumeroTarjeta)
                                   || !string.IsNullOrWhiteSpace(request.Vencimiento)
                                   || !string.IsNullOrWhiteSpace(request.Cvv)
                                   || !string.IsNullOrWhiteSpace(request.Titular);
            if (traeDatosTarjeta)
            {
                var errorTarjeta = ValidadorTarjeta.Validar(request.NumeroTarjeta, request.Vencimiento, request.Cvv, request.Titular);
                if (errorTarjeta is not null)
                    throw new InvalidOperationException(errorTarjeta);
                ultimosDigitos = ValidadorTarjeta.Ultimos4(request.NumeroTarjeta!);
            }
            referenciaPago = NuevaReferencia("TRJ");
        }
        else if (request.MetodoPago == "ApplePay")
        {
            referenciaPago = NuevaReferencia("APL");
        }

        var sucursal = await db.Sucursales.FindAsync(request.SucursalId)
            ?? throw new InvalidOperationException("Sucursal no encontrada.");

        // Validar que haya una caja abierta en esa sucursal
        var cajaAbierta = await db.TurnosCaja
            .FirstOrDefaultAsync(t => t.SucursalId == sucursal.Id && t.Abierta)
            ?? throw new InvalidOperationException($"Debe abrir caja en la sucursal {sucursal.Nombre} antes de facturar.");

        Cliente? cliente = null;
        if (request.ClienteId.HasValue)
        {
            cliente = await db.Clientes.FindAsync(request.ClienteId.Value)
                ?? throw new InvalidOperationException("Cliente no encontrado.");
        }

        if (request.MetodoPago == "Credito" && cliente is null)
            throw new InvalidOperationException("Las ventas a crédito requieren seleccionar un cliente.");

        var venta = new Venta
        {
            NumeroFactura = $"DP-{sucursal.Codigo}-{DateTime.UtcNow:yyyyMMddHHmmssfff}",
            SucursalId = sucursal.Id,
            ClienteId = cliente?.Id,
            MetodoPago = request.MetodoPago,
            UltimosDigitos = ultimosDigitos,
            ReferenciaPago = referenciaPago,
            FechaUtc = DateTime.UtcNow,
            Sincronizada = false
        };

        decimal total = 0;

        // Mercancía apartada para pedidos (web o a domicilio) que todavía no se han facturado.
        // No se puede vender en mostrador lo que ya está comprometido con un cliente.
        // Al facturar un pedido, lo suyo no cuenta como apartado (pedidoId).
        var pedidosAbiertos = await db.Pedidos
            .Include(p => p.Detalles)
            .Where(p => p.SucursalId == sucursal.Id && p.VentaId == null && CatalogoTiendaService.EstadosQueReservan.Contains(p.Estado))
            .ToListAsync();
        var apartado = pedidosAbiertos
            .Where(p => p.Id != pedidoId)
            .SelectMany(p => p.Detalles)
            .GroupBy(d => d.ProductoId)
            .ToDictionary(g => g.Key, g => g.Sum(d => d.Cantidad));

        foreach (var item in request.Items)
        {
            var producto = await db.Productos.FindAsync(item.ProductoId)
                ?? throw new InvalidOperationException($"Producto {item.ProductoId} no existe.");

            var invSucursal = await db.InventariosSucursal
                .FirstOrDefaultAsync(i => i.SucursalId == sucursal.Id && i.ProductoId == producto.Id)
                ?? throw new InvalidOperationException($"El producto {producto.Nombre} no tiene inventario en {sucursal.Nombre}.");

            var reservado = apartado.TryGetValue(producto.Id, out var r) ? r : 0;
            var disponible = Math.Max(0, invSucursal.Stock - reservado);
            if (disponible < item.Cantidad)
                throw new InvalidOperationException(reservado > 0
                    ? $"Stock insuficiente de {producto.Nombre} en {sucursal.Nombre}: hay {invSucursal.Stock}, pero {reservado} están apartados para pedidos (disponible: {disponible})."
                    : $"Stock insuficiente de {producto.Nombre} en {sucursal.Nombre} (Disponible: {invSucursal.Stock}).");

            invSucursal.Stock -= item.Cantidad;
            invSucursal.UpdatedAtUtc = DateTime.UtcNow;

            var detalle = new DetalleVenta
            {
                VentaId = venta.Id,
                ProductoId = producto.Id,
                Cantidad = item.Cantidad,
                // El precio sale de la base de datos (nunca de la pantalla). En un pedido web se respeta
                // el precio con el que el cliente lo pidió, aunque luego cambie el precio o el descuento.
                PrecioUnitario = preciosPactados != null && preciosPactados.TryGetValue(producto.Id, out var pactado)
                    ? pactado
                    : producto.PrecioFinal,
                PrecioOriginal = producto.Precio,
                DescuentoPorcentaje = producto.DescuentoPorcentaje
            };

            total += detalle.Subtotal;
            venta.Detalles.Add(detalle);
        }

        if (cargoEnvio < 0) throw new InvalidOperationException("El costo de envío no es válido.");
        total += cargoEnvio;
        venta.Total = total;

        // Actualizar totales de caja según método de pago
        if (request.MetodoPago == "Efectivo") cajaAbierta.VentasEfectivoSistema += total;
        else if (request.MetodoPago == "Tarjeta" || request.MetodoPago == "ApplePay") cajaAbierta.VentasTarjetaSistema += total;
        else if (request.MetodoPago == "Credito" && cliente is not null)
        {
            if (cliente.SaldoPendiente + total > cliente.LimiteCredito)
                throw new InvalidOperationException($"El cliente excede su límite de crédito (RD$ {cliente.LimiteCredito:N2}).");

            cliente.SaldoPendiente += total;
            cajaAbierta.VentasCreditoSistema += total;
        }

        db.Ventas.Add(venta);

        db.SyncRegistros.Add(new SyncRegistro
        {
            Entidad = "Venta",
            EntidadId = venta.Id,
            Accion = "CREATE",
            PayloadJson = JsonSerializer.Serialize(new { venta.Id, venta.NumeroFactura, venta.Total, sucursal.Nombre })
        });

        await db.SaveChangesAsync();

        return new VentaResponseDto(
            venta.Id,
            venta.NumeroFactura,
            sucursal.Nombre,
            cliente?.Nombre ?? "Consumidor Final",
            venta.MetodoPago,
            venta.Total,
            venta.Sincronizada,
            venta.FechaUtc,
            venta.Detalles.Sum(d => d.DescuentoTotal),
            venta.Detalles.Sum(d => d.Cantidad),
            venta.UltimosDigitos,
            venta.ReferenciaPago
        );
    }

    private static string NuevaReferencia(string prefijo) =>
        $"{prefijo}-{DateTime.Now:yyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}";

    public async Task<List<VentaResponseDto>> ObtenerVentasAsync()
    {
        var ventas = await db.Ventas
            .Include(v => v.Sucursal)
            .Include(v => v.Cliente)
            .Include(v => v.Detalles)
            .OrderByDescending(v => v.FechaUtc)
            .ToListAsync();

        return ventas
            .Select(v => new VentaResponseDto(
                v.Id,
                v.NumeroFactura,
                v.Sucursal != null ? v.Sucursal.Nombre : "N/A",
                v.Cliente != null ? v.Cliente.Nombre : "Consumidor Final",
                v.MetodoPago,
                v.Total,
                v.Sincronizada,
                v.FechaUtc,
                v.Detalles.Sum(d => d.DescuentoTotal),
                v.Detalles.Sum(d => d.Cantidad),
                v.UltimosDigitos,
                v.ReferenciaPago
            ))
            .ToList();
    }
}