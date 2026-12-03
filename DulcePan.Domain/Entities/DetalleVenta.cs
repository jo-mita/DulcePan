namespace DulcePan.Domain.Entities;

public class DetalleVenta
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VentaId { get; set; }
    public Guid ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public int Cantidad { get; set; }
    /// <summary>Precio realmente cobrado por unidad (ya con descuento).</summary>
    public decimal PrecioUnitario { get; set; }

    /// <summary>Precio de lista antes del descuento (0 en ventas antiguas).</summary>
    public decimal PrecioOriginal { get; set; }
    public decimal DescuentoPorcentaje { get; set; }

    public decimal Subtotal => Cantidad * PrecioUnitario;

    public decimal DescuentoTotal =>
        PrecioOriginal > PrecioUnitario ? Cantidad * (PrecioOriginal - PrecioUnitario) : 0m;
}