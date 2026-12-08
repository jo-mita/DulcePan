namespace DulcePan.Domain.Entities;

/// <summary>
/// Pedido hecho por un cliente desde la tienda web. Se retira en una sucursal.
/// Cuando se factura en el POS se convierte en una Venta.
/// </summary>
public class Pedido
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Codigo { get; set; } = string.Empty; // Ej: WEB-7K3P9Q (lo usa el cliente para dar seguimiento)

    public Guid SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    public string ClienteNombre { get; set; } = string.Empty;
    public string ClienteTelefono { get; set; } = string.Empty;
    public string Nota { get; set; } = string.Empty;

    // Entrega: Retiro (el cliente pasa por la sucursal) o Delivery (se lo llevamos)
    public string TipoEntrega { get; set; } = TiposEntrega.Retiro;
    public string DireccionEntrega { get; set; } = string.Empty;
    public string ReferenciaEntrega { get; set; } = string.Empty; // Ej: "casa azul, frente al colmado"
    public decimal CostoEnvio { get; set; }                        // Ya incluido en Total

    // Delivery: quién lo lleva y cuándo se entregó
    public Guid? RepartidorId { get; set; }
    public string? RepartidorNombre { get; set; }
    public DateTime? EntregadoUtc { get; set; }

    /// <summary>Web = lo hizo el cliente en la tienda; POS = lo tomó el personal (por teléfono o WhatsApp).</summary>
    public string Origen { get; set; } = OrigenesPedido.Web;

    public string FormaPago { get; set; } = FormasPagoPedido.EnTienda;   // EnLinea | EnTienda
    public string EstadoPago { get; set; } = EstadosPagoPedido.Pendiente; // Pendiente | Pagado | Rechazado
    public string? ReferenciaPago { get; set; }                           // Referencia que devuelve la pasarela

    public string Estado { get; set; } = EstadosPedido.Nuevo;
    public decimal Total { get; set; } // Productos + envío

    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoUtc { get; set; } = DateTime.UtcNow;

    public Guid? VentaId { get; set; }          // Se llena al facturar
    public string? NumeroFactura { get; set; }

    public List<DetallePedido> Detalles { get; set; } = new();
}

public static class EstadosPedido
{
    public const string Nuevo = "Nuevo";
    public const string EnPreparacion = "EnPreparacion";
    public const string Listo = "Listo";
    public const string EnCamino = "EnCamino"; // Solo delivery: el motorista ya salió
    public const string Entregado = "Entregado";
    public const string Cancelado = "Cancelado";

    public static readonly string[] Todos = [Nuevo, EnPreparacion, Listo, EnCamino, Entregado, Cancelado];
}

public static class TiposEntrega
{
    public const string Retiro = "Retiro";
    public const string Delivery = "Delivery";
}

public static class FormasPagoPedido
{
    public const string EnLinea = "EnLinea";
    public const string EnTienda = "EnTienda";          // Al retirar o contra entrega (efectivo o tarjeta)
    public const string Transferencia = "Transferencia"; // Transferencia bancaria; se confirma al entregar
}

public static class OrigenesPedido
{
    public const string Web = "Web";
    public const string Pos = "POS";
}

public static class EstadosPagoPedido
{
    public const string Pendiente = "Pendiente";
    public const string Pagado = "Pagado";
    public const string Rechazado = "Rechazado";
}
