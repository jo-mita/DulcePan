using System.Security.Cryptography;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Application.Services;

/// <summary>
/// Pedidos de la tienda web: crearlos, cobrarlos en línea (pasarela), moverlos de estado
/// y facturarlos en el POS (se convierten en una Venta normal).
/// </summary>
public class PedidoService(
    IDulcePanDbContext db,
    CatalogoTiendaService catalogo,
    VentaService ventaService,
    IPasarelaPago pasarela,
    DeliveryOptions delivery)
{
    private const int MaxUnidadesPorProducto = 50;

    // ---------------- Cliente (tienda web) ----------------

    /// <param name="origen">Web = desde la tienda; POS = pedido a domicilio que toma el personal (teléfono/WhatsApp).</param>
    public async Task<PedidoDto> CrearPedidoAsync(CrearPedidoRequest req, string origen = OrigenesPedido.Web)
    {
        var desdePos = origen == OrigenesPedido.Pos;
        var nombre = (req.ClienteNombre ?? string.Empty).Trim();
        var telefono = (req.ClienteTelefono ?? string.Empty).Trim();
        var digitos = new string(telefono.Where(char.IsDigit).ToArray());

        if (nombre.Length < 2 || nombre.Length > 80)
            throw new InvalidOperationException("Escribe tu nombre (entre 2 y 80 letras).");
        if (digitos.Length < 10 || digitos.Length > 15)
            throw new InvalidOperationException("Escribe un teléfono válido (por ejemplo 809-555-1234).");
        string[] formasPago = desdePos
            ? [FormasPagoPedido.EnTienda, FormasPagoPedido.Transferencia]   // contra entrega o transferencia
            : [FormasPagoPedido.EnLinea, FormasPagoPedido.EnTienda, FormasPagoPedido.Transferencia];
        if (!formasPago.Contains(req.FormaPago))
            throw new InvalidOperationException(desdePos
                ? "Elige cómo paga el cliente: contra entrega o por transferencia."
                : "Elige cómo vas a pagar: en línea o en la tienda.");
        if (req.Items == null || req.Items.Count == 0)
            throw new InvalidOperationException("Tu carrito está vacío.");

        // Retiro en sucursal (por defecto) o delivery a la dirección del cliente
        var tipoEntrega = string.IsNullOrWhiteSpace(req.TipoEntrega) ? TiposEntrega.Retiro : req.TipoEntrega.Trim();
        if (tipoEntrega != TiposEntrega.Retiro && tipoEntrega != TiposEntrega.Delivery)
            throw new InvalidOperationException("Elige si retiras en la sucursal o si quieres delivery.");
        var esDelivery = tipoEntrega == TiposEntrega.Delivery;

        var direccion = (req.DireccionEntrega ?? string.Empty).Trim();
        var referencia = (req.ReferenciaEntrega ?? string.Empty).Trim();
        if (esDelivery)
        {
            if (!delivery.Activo)
                throw new InvalidOperationException("Por ahora no tenemos delivery. Puedes retirar tu pedido en la sucursal.");
            if (direccion.Length < 10 || direccion.Length > 200)
                throw new InvalidOperationException("Escribe la dirección de entrega completa (calle, número y sector).");
            if (referencia.Length > 150) referencia = referencia[..150];
        }
        else
        {
            direccion = string.Empty;
            referencia = string.Empty;
        }

        var sucursal = await db.Sucursales.FirstOrDefaultAsync(s => s.Id == req.SucursalId && s.Activa)
            ?? throw new InvalidOperationException(esDelivery
                ? "Elige la sucursal que va a preparar y despachar tu pedido."
                : "Elige una sucursal válida para retirar tu pedido.");

        // Juntar productos repetidos
        var items = req.Items
            .GroupBy(i => i.ProductoId)
            .Select(g => new { ProductoId = g.Key, Cantidad = g.Sum(x => x.Cantidad) })
            .ToList();

        var disponibles = await catalogo.CalcularDisponiblesAsync(sucursal.Id);

        var pedido = new Pedido
        {
            Codigo = await GenerarCodigoUnicoAsync(desdePos ? "DOM-" : "WEB-"),
            Origen = desdePos ? OrigenesPedido.Pos : OrigenesPedido.Web,
            SucursalId = sucursal.Id,
            ClienteNombre = nombre,
            ClienteTelefono = telefono,
            Nota = (req.Nota ?? string.Empty).Trim(),
            FormaPago = req.FormaPago,
            EstadoPago = EstadosPagoPedido.Pendiente,
            Estado = EstadosPedido.Nuevo,
            TipoEntrega = tipoEntrega,
            DireccionEntrega = direccion,
            ReferenciaEntrega = referencia
        };
        if (pedido.Nota.Length > 300) pedido.Nota = pedido.Nota[..300];

        foreach (var item in items)
        {
            if (item.Cantidad <= 0 || item.Cantidad > MaxUnidadesPorProducto)
                throw new InvalidOperationException($"La cantidad de cada producto debe estar entre 1 y {MaxUnidadesPorProducto}.");

            var producto = await db.Productos.FirstOrDefaultAsync(p => p.Id == item.ProductoId && p.Activo && (desdePos || p.VisibleEnTienda))
                ?? throw new InvalidOperationException("Uno de los productos ya no está disponible.");

            var disponible = disponibles.TryGetValue(producto.Id, out var d) ? d : 0;
            if (item.Cantidad > disponible)
                throw new InvalidOperationException(
                    disponible <= 0
                        ? $"{producto.Nombre} está agotado en {sucursal.Nombre}."
                        : $"Solo quedan {disponible} de {producto.Nombre} en {sucursal.Nombre}.");

            // El precio SIEMPRE sale de la base de datos, nunca del navegador.
            pedido.Detalles.Add(new DetallePedido
            {
                PedidoId = pedido.Id,
                ProductoId = producto.Id,
                NombreProducto = producto.Nombre,
                Cantidad = item.Cantidad,
                PrecioUnitario = producto.PrecioFinal
            });
        }

        var subtotal = pedido.Detalles.Sum(d => d.Subtotal);
        if (esDelivery)
        {
            if (delivery.PedidoMinimo > 0 && subtotal < delivery.PedidoMinimo)
                throw new InvalidOperationException(
                    $"Para delivery el pedido mínimo es RD$ {delivery.PedidoMinimo:N2} en productos. Agrega algo más o retira en la sucursal.");
            pedido.CostoEnvio = CalcularEnvio(subtotal, delivery);
        }
        pedido.Total = subtotal + pedido.CostoEnvio;

        db.Pedidos.Add(pedido);
        await db.SaveChangesAsync();

        pedido.Sucursal = sucursal;
        return MapearPedido(pedido);
    }

    public async Task<PedidoDto?> ObtenerPorCodigoAsync(string codigo)
    {
        var pedido = await BuscarPorCodigoAsync(codigo);
        return pedido is null ? null : MapearPedido(pedido);
    }

    /// <summary>Cobro en línea. Con la pasarela simulada, "aprobar" decide si la tarjeta pasa o no.</summary>
    public async Task<PagoPedidoResponse> PagarEnLineaAsync(string codigo, bool aprobar, string? marca = null, string? ultimos4 = null)
    {
        var pedido = await BuscarPorCodigoAsync(codigo)
            ?? throw new KeyNotFoundException("No encontramos ese pedido.");

        if (pedido.Estado == EstadosPedido.Cancelado)
            throw new InvalidOperationException("Este pedido fue cancelado.");
        if (pedido.EstadoPago == EstadosPagoPedido.Pagado)
            throw new InvalidOperationException("Este pedido ya está pagado.");
        if (pedido.VentaId != null)
            throw new InvalidOperationException("Este pedido ya fue facturado en la tienda.");

        var resultado = await pasarela.ProcesarAsync(
            new SolicitudPago(pedido.Codigo, pedido.Total, "DOP", aprobar));

        pedido.FormaPago = FormasPagoPedido.EnLinea;
        pedido.EstadoPago = resultado.Aprobado ? EstadosPagoPedido.Pagado : EstadosPagoPedido.Rechazado;
        pedido.ReferenciaPago = resultado.Referencia + DescribirTarjeta(marca, ultimos4);
        pedido.ActualizadoUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return new PagoPedidoResponse(resultado.Aprobado, resultado.Mensaje, MapearPedido(pedido));
    }

    /// <summary>Si el pago en línea no pasó, el cliente puede decidir pagar al retirar.</summary>
    public async Task<PedidoDto> CambiarAPagoEnTiendaAsync(string codigo)
    {
        var pedido = await BuscarPorCodigoAsync(codigo)
            ?? throw new KeyNotFoundException("No encontramos ese pedido.");

        if (pedido.EstadoPago == EstadosPagoPedido.Pagado)
            throw new InvalidOperationException("Este pedido ya está pagado en línea.");
        if (pedido.Estado is EstadosPedido.Cancelado or EstadosPedido.Entregado)
            throw new InvalidOperationException("Este pedido ya no se puede cambiar.");

        pedido.FormaPago = FormasPagoPedido.EnTienda;
        pedido.EstadoPago = EstadosPagoPedido.Pendiente;
        pedido.ActualizadoUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return MapearPedido(pedido);
    }

    /// <summary>Si el cliente cancela el pago en línea antes de completarlo, se cancela el pedido pendiente para liberar el inventario.</summary>
    public async Task<PedidoDto> CancelarPagoEnLineaAsync(string codigo)
    {
        var pedido = await BuscarPorCodigoAsync(codigo)
            ?? throw new KeyNotFoundException("No encontramos ese pedido.");

        if (pedido.Estado == EstadosPedido.Cancelado)
            return MapearPedido(pedido);
        if (pedido.EstadoPago == EstadosPagoPedido.Pagado || pedido.VentaId != null)
            throw new InvalidOperationException("Este pedido ya fue pagado y no se puede cancelar desde aquí.");
        if (pedido.Estado != EstadosPedido.Nuevo)
            throw new InvalidOperationException("Este pedido ya está en preparación.");

        pedido.Estado = EstadosPedido.Cancelado;
        pedido.ActualizadoUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return MapearPedido(pedido);
    }

    // ---------------- Personal (POS) ----------------

    public async Task<List<PedidoDto>> ListarAsync(Guid? sucursalId, bool incluirCerrados)
    {
        var query = db.Pedidos
            .Include(p => p.Sucursal)
            .Include(p => p.Detalles)
            .AsQueryable();

        if (sucursalId.HasValue)
            query = query.Where(p => p.SucursalId == sucursalId.Value);

        if (!incluirCerrados)
            query = query.Where(p => p.Estado != EstadosPedido.Entregado && p.Estado != EstadosPedido.Cancelado);

        var pedidos = await query.OrderByDescending(p => p.CreadoUtc).Take(200).ToListAsync();
        return pedidos.Select(MapearPedido).ToList();
    }

    public async Task<PedidoDto> CambiarEstadoAsync(Guid id, string nuevoEstado)
    {
        var pedido = await BuscarPorIdAsync(id)
            ?? throw new KeyNotFoundException("Pedido no encontrado.");

        if (nuevoEstado == EstadosPedido.Entregado)
            throw new InvalidOperationException("Para entregar un pedido usa \"Facturar y entregar\".");
        if (!EstadosPedido.Todos.Contains(nuevoEstado))
            throw new InvalidOperationException("Estado no válido.");
        if (nuevoEstado == EstadosPedido.EnCamino && pedido.TipoEntrega != TiposEntrega.Delivery)
            throw new InvalidOperationException("Solo los pedidos con delivery pueden ir \"En camino\". Este se retira en la sucursal.");
        if (nuevoEstado == EstadosPedido.EnCamino && pedido.RepartidorId is null)
            throw new InvalidOperationException("Asigna un repartidor para enviar el pedido.");
        if (pedido.Estado is EstadosPedido.Entregado or EstadosPedido.Cancelado)
            throw new InvalidOperationException("Este pedido ya está cerrado.");

        pedido.Estado = nuevoEstado;
        pedido.ActualizadoUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return MapearPedido(pedido);
    }

    /// <summary>
    /// Asigna un motorizado disponible al pedido a domicilio y lo pone "En camino" (RF-16).
    /// Un repartidor está ocupado mientras tenga otro pedido en camino.
    /// </summary>
    public async Task<PedidoDto> AsignarRepartidorAsync(Guid id, Guid repartidorId)
    {
        var pedido = await BuscarPorIdAsync(id)
            ?? throw new KeyNotFoundException("Pedido no encontrado.");
        if (pedido.TipoEntrega != TiposEntrega.Delivery)
            throw new InvalidOperationException("Este pedido se retira en la sucursal; no lleva repartidor.");
        if (pedido.Estado is EstadosPedido.Entregado or EstadosPedido.Cancelado)
            throw new InvalidOperationException("Este pedido ya está cerrado.");

        var repartidor = await db.Repartidores.FirstOrDefaultAsync(r => r.Id == repartidorId && r.Activo)
            ?? throw new InvalidOperationException("Ese repartidor no existe o está inactivo.");
        var ocupado = await db.Pedidos.AnyAsync(p => p.Id != pedido.Id && p.RepartidorId == repartidor.Id && p.Estado == EstadosPedido.EnCamino);
        if (ocupado)
            throw new InvalidOperationException($"{repartidor.Nombre} está entregando otro pedido. Elige otro repartidor.");

        pedido.RepartidorId = repartidor.Id;
        pedido.RepartidorNombre = repartidor.Nombre;
        pedido.Estado = EstadosPedido.EnCamino;
        pedido.ActualizadoUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return MapearPedido(pedido);
    }

    /// <summary>
    /// Convierte el pedido en una Venta (descuenta inventario, suma a caja y queda en reportes)
    /// y lo marca como entregado.
    /// </summary>
    public async Task<FacturarPedidoResponse> FacturarAsync(Guid id, string? metodoPagoEnTienda)
    {
        var pedido = await BuscarPorIdAsync(id)
            ?? throw new KeyNotFoundException("Pedido no encontrado.");

        if (pedido.VentaId != null || pedido.Estado == EstadosPedido.Entregado)
            throw new InvalidOperationException("Este pedido ya fue facturado.");
        if (pedido.Estado == EstadosPedido.Cancelado)
            throw new InvalidOperationException("Este pedido está cancelado.");

        string metodoVenta;
        if (pedido.EstadoPago == EstadosPagoPedido.Pagado)
        {
            metodoVenta = "Online";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(metodoPagoEnTienda) && pedido.FormaPago == FormasPagoPedido.Transferencia)
                metodoPagoEnTienda = "Transferencia";
            if (metodoPagoEnTienda is not ("Efectivo" or "Tarjeta" or "Transferencia"))
                throw new InvalidOperationException("Este pedido no está pagado. Indica si el cliente paga en Efectivo, con Tarjeta o por Transferencia.");
            metodoVenta = metodoPagoEnTienda;
        }

        var venta = await ventaService.RegistrarVentaAsync(new CrearVentaRequest(
            pedido.SucursalId,
            null,
            metodoVenta,
            pedido.Detalles.Select(d => new CrearVentaItemDto(d.ProductoId, d.Cantidad)).ToList()),
            cargoEnvio: pedido.CostoEnvio,
            preciosPactados: pedido.Detalles
                .GroupBy(d => d.ProductoId)
                .ToDictionary(g => g.Key, g => g.First().PrecioUnitario),
            pedidoId: pedido.Id);

        pedido.VentaId = venta.Id;
        pedido.NumeroFactura = venta.NumeroFactura;
        pedido.Estado = EstadosPedido.Entregado;
        pedido.EntregadoUtc = DateTime.UtcNow;   // hora de entrega (RF-17)
        if (metodoVenta != "Online")
        {
            if (metodoVenta != "Transferencia") pedido.FormaPago = FormasPagoPedido.EnTienda;
            pedido.EstadoPago = EstadosPagoPedido.Pagado;
            pedido.ReferenciaPago = $"Tienda - {metodoVenta}";
        }
        pedido.ActualizadoUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return new FacturarPedidoResponse(
            $"Pedido {pedido.Codigo} facturado ({venta.NumeroFactura}) y entregado.",
            venta.NumeroFactura,
            venta.Total,
            MapearPedido(pedido));
    }

    // ---------------- Ayudantes ----------------

    /// <summary>Envío gratis si los productos llegan al monto configurado; si no, el costo fijo.</summary>
    public static decimal CalcularEnvio(decimal subtotal, DeliveryOptions o) =>
        o.EnvioGratisDesde > 0 && subtotal >= o.EnvioGratisDesde ? 0m : o.CostoEnvio;

    /// <summary>Texto como " · Visa ••••4242". Solo acepta marcas conocidas y exactamente 4 dígitos.</summary>
    private static string DescribirTarjeta(string? marca, string? ultimos4)
    {
        string[] marcas = ["Visa", "Mastercard", "Amex"];
        if (marca is null || !marcas.Contains(marca)) return string.Empty;
        if (ultimos4 is null || ultimos4.Length != 4 || !ultimos4.All(char.IsDigit)) return string.Empty;
        return $" · {marca} ••••{ultimos4}";
    }

    private Task<Pedido?> BuscarPorCodigoAsync(string codigo)
    {
        var limpio = (codigo ?? string.Empty).Trim().ToUpperInvariant();
        return db.Pedidos
            .Include(p => p.Sucursal)
            .Include(p => p.Detalles)
            .FirstOrDefaultAsync(p => p.Codigo == limpio);
    }

    private Task<Pedido?> BuscarPorIdAsync(Guid id) =>
        db.Pedidos
            .Include(p => p.Sucursal)
            .Include(p => p.Detalles)
            .FirstOrDefaultAsync(p => p.Id == id);

    private async Task<string> GenerarCodigoUnicoAsync(string prefijo = "WEB-")
    {
        const string letras = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // sin 0/O ni 1/I para que no se confundan
        for (var intento = 0; intento < 10; intento++)
        {
            var codigo = prefijo + new string(Enumerable.Range(0, 6)
                .Select(_ => letras[RandomNumberGenerator.GetInt32(letras.Length)])
                .ToArray());

            if (!await db.Pedidos.AnyAsync(p => p.Codigo == codigo))
                return codigo;
        }
        throw new InvalidOperationException("No se pudo generar el código del pedido. Intenta de nuevo.");
    }

    public static PedidoDto MapearPedido(Pedido p) => new(
        p.Id,
        p.Codigo,
        p.SucursalId,
        p.Sucursal?.Nombre ?? string.Empty,
        p.Sucursal?.Direccion ?? string.Empty,
        p.ClienteNombre,
        p.ClienteTelefono,
        p.Nota,
        p.FormaPago,
        p.EstadoPago,
        p.ReferenciaPago,
        p.Estado,
        p.Total,
        DateTime.SpecifyKind(p.CreadoUtc, DateTimeKind.Utc),
        DateTime.SpecifyKind(p.ActualizadoUtc, DateTimeKind.Utc),
        p.NumeroFactura,
        p.Detalles
            .Select(d => new DetallePedidoDto(d.ProductoId, d.NombreProducto, d.Cantidad, d.PrecioUnitario, d.Subtotal))
            .ToList(),
        p.TipoEntrega,
        p.DireccionEntrega,
        p.ReferenciaEntrega,
        p.CostoEnvio,
        p.RepartidorId,
        p.RepartidorNombre,
        p.EntregadoUtc is null ? null : DateTime.SpecifyKind(p.EntregadoUtc.Value, DateTimeKind.Utc),
        p.Origen);
}
