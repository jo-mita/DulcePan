namespace DulcePan.Domain.Entities;

public class Venta
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string NumeroFactura { get; set; } = string.Empty;
    public Guid SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }
    public Guid? ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
    public string MetodoPago { get; set; } = "Efectivo"; // Efectivo, Tarjeta, ApplePay, Credito, Online

    /// <summary>Solo los últimos 4 dígitos de la tarjeta; nunca se guarda el número completo.</summary>
    public string? UltimosDigitos { get; set; }
    public string? ReferenciaPago { get; set; }
    public decimal Total { get; set; }
    public bool Sincronizada { get; set; } = false; // Control offline
    public List<DetalleVenta> Detalles { get; set; } = new();
}