namespace DulcePan.Application.DTOs;

public record CrearVentaItemDto(Guid ProductoId, int Cantidad);

/// <summary>
/// Los datos de la tarjeta solo se usan para validar el cobro; nunca se guardan (solo los últimos 4 dígitos).
/// </summary>
public record CrearVentaRequest(
    Guid SucursalId,
    Guid? ClienteId,
    string MetodoPago, // Efectivo | Tarjeta | ApplePay | Credito | Online
    List<CrearVentaItemDto> Items,
    string? Titular = null,
    string? NumeroTarjeta = null,
    string? Vencimiento = null,
    string? Cvv = null
);

public record VentaResponseDto(
    Guid Id,
    string NumeroFactura,
    string SucursalNombre,
    string ClienteNombre,
    string MetodoPago,
    decimal Total,
    bool Sincronizada,
    DateTime FechaUtc,
    decimal DescuentoTotal = 0,
    int Articulos = 0,
    string? UltimosDigitos = null,
    string? ReferenciaPago = null
);

public record DescuentoCategoriaRequest(string Categoria, decimal Porcentaje);

public record TransferenciaInventarioRequest(
    Guid SucursalOrigenId,
    Guid SucursalDestinoId,
    Guid ProductoId,
    int Cantidad
);

public record AbrirCajaRequest(Guid SucursalId, string CajeroNombre, decimal MontoInicial);
public record CerrarCajaRequest(Guid TurnoCajaId, decimal EfectivoContado);
public record RegistrarAbonoRequest(Guid ClienteId, Guid SucursalId, decimal Monto, string MetodoPago, string Nota);