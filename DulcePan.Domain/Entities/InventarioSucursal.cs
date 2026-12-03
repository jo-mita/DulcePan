namespace DulcePan.Domain.Entities;

public class InventarioSucursal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }
    public Guid ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public int Stock { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}