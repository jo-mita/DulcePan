using DulcePan.Application;

namespace DulcePan.Application.DTOs;

// ---------- Información pública de la tienda ----------

public record NegocioInfoDto(
    string Nombre,
    string Eslogan,
    string Descripcion,
    string Telefono,
    string WhatsApp,
    string Email,
    string Horario,
    RedesSocialesDto Redes,
    PasarelaInfoDto Pasarela,
    AparienciaDto Apariencia,
    DeliveryInfoDto Delivery,
    List<HorarioDia> HorarioSemanal,
    string EstadoTienda,
    bool AbiertoAhora,
    int DiaHoy);

public record DeliveryInfoDto(
    bool Activo,
    decimal CostoEnvio,
    decimal EnvioGratisDesde,
    decimal PedidoMinimo,
    string TiempoEstimado,
    string Zonas);

public record RedesSocialesDto(string Instagram, string Facebook, string TikTok);

public record PasarelaInfoDto(string Nombre, bool EsSimulada);

public record SucursalTiendaDto(Guid Id, string Codigo, string Nombre, string Direccion);

/// <param name="Disponible">Unidades disponibles en la sucursal pedida (o en total si no se indicó sucursal).</param>
public record ProductoTiendaDto(
    Guid Id,
    string Codigo,
    string Nombre,
    string Categoria,
    decimal Precio,
    int Disponible,
    string Descripcion = "",
    string? ImagenUrl = null,
    decimal PrecioOriginal = 0,
    decimal DescuentoPorcentaje = 0);

public record CategoriaTiendaDto(string Nombre, string Icono);

/// <summary>Cómo se ve la tienda: imagen de portada y paleta de colores (se cambia desde el admin).</summary>
/// <param name="PaletaActiva">Si está apagada, la tienda usa sus colores de siempre.</param>
/// <param name="Paleta">clasica | chocolate | pistacho | fresa | noche | personalizada</param>
public record AparienciaDto(
    string? PortadaImagenUrl,
    bool PaletaActiva,
    string Paleta,
    string ColorPrincipal,
    string ColorAcento,
    string ColorOscuro);

// ---------- Pedidos ----------

public record CrearPedidoItemDto(Guid ProductoId, int Cantidad);

public record CrearPedidoRequest(
    Guid SucursalId,
    string ClienteNombre,
    string ClienteTelefono,
    string? Nota,
    string FormaPago, // EnLinea | EnTienda
    List<CrearPedidoItemDto> Items,
    string? TipoEntrega = null,        // Retiro (por defecto) | Delivery
    string? DireccionEntrega = null,   // Obligatoria si es Delivery
    string? ReferenciaEntrega = null);

public record DetallePedidoDto(Guid ProductoId, string Nombre, int Cantidad, decimal PrecioUnitario, decimal Subtotal);

public record PedidoDto(
    Guid Id,
    string Codigo,
    Guid SucursalId,
    string SucursalNombre,
    string SucursalDireccion,
    string ClienteNombre,
    string ClienteTelefono,
    string Nota,
    string FormaPago,
    string EstadoPago,
    string? ReferenciaPago,
    string Estado,
    decimal Total,
    DateTime CreadoUtc,
    DateTime ActualizadoUtc,
    string? NumeroFactura,
    List<DetallePedidoDto> Detalles,
    string TipoEntrega = "Retiro",
    string DireccionEntrega = "",
    string ReferenciaEntrega = "",
    decimal CostoEnvio = 0,
    Guid? RepartidorId = null,
    string? RepartidorNombre = null,
    DateTime? EntregadoUtc = null,
    string Origen = "Web");

public record AsignarRepartidorRequest(Guid RepartidorId);

// ---------- Repartidores ----------

/// <param name="Disponible">Activo y sin otro pedido en camino.</param>
public record RepartidorDto(Guid Id, string Nombre, string Telefono, bool Activo, bool Disponible, string? PedidoEnCamino);

public record GuardarRepartidorRequest(string Nombre, string? Telefono, bool Activo = true);

/// <summary>
/// Resultado del formulario de pago de prueba. El número de tarjeta NUNCA llega al servidor:
/// el navegador solo envía si se aprueba, la marca (Visa, Mastercard...) y los últimos 4 dígitos.
/// </summary>
public record PagoSimuladoRequest(bool Aprobar, string? Marca = null, string? Ultimos4 = null);

public record PagoPedidoResponse(bool Aprobado, string Mensaje, PedidoDto Pedido);

public record CambiarEstadoPedidoRequest(string Estado);

/// <summary>Al facturar en el POS: si el pedido no se pagó en línea, el cajero indica Efectivo o Tarjeta.</summary>
public record FacturarPedidoRequest(string? MetodoPagoEnTienda);

public record FacturarPedidoResponse(string Mensaje, string NumeroFactura, decimal Total, PedidoDto Pedido);

// ---------- Chat ----------

public record ChatEnviarRequest(Guid? ConversacionId, string? ClienteNombre, string Mensaje);

public record ChatMensajeDto(Guid Id, string Autor, string Texto, DateTime FechaUtc);

public record AccionCarritoDto(Guid ProductoId, string Nombre, decimal Precio, int Cantidad);

public record ChatRespuestaDto(
    Guid ConversacionId,
    string Estado,
    List<ChatMensajeDto> Mensajes,
    List<AccionCarritoDto> AccionesCarrito);

public record ChatEstadoDto(Guid ConversacionId, string Estado, string? RepresentanteNombre, List<ChatMensajeDto> Mensajes);

public record ConversacionResumenDto(
    Guid Id,
    string ClienteNombre,
    string Estado,
    string? RepresentanteNombre,
    DateTime UltimoMensajeUtc,
    string UltimoMensaje,
    int TotalMensajes);

public record ResponderChatRequest(string RepresentanteNombre, string Texto);

public record TomarChatRequest(string RepresentanteNombre);

// ---------- Preguntas frecuentes ----------

/// <summary>Pregunta frecuente del chat. Las edita el admin; la tienda solo muestra las activas.</summary>
public record FaqDto(Guid Id, string Pregunta, string Respuesta, bool Activa = true);

public record GuardarFaqRequest(List<FaqDto> Items);
