namespace DulcePan.Domain.Entities;

public class DetallePedido
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PedidoId { get; set; }
    public Guid ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public string NombreProducto { get; set; } = string.Empty; // Copia del nombre al momento del pedido
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }                // Precio real tomado de la base de datos
    public decimal Subtotal => Cantidad * PrecioUnitario;
}
