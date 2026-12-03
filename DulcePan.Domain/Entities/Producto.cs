namespace DulcePan.Domain.Entities;

public class Producto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = "Panadería";
    public decimal Precio { get; set; }

    /// <summary>Descuento en porcentaje, de 0 a 99.99 (viene de la app de escritorio).</summary>
    public decimal DescuentoPorcentaje { get; set; }

    /// <summary>Precio que se cobra: el precio de lista menos el descuento.</summary>
    public decimal PrecioFinal =>
        Math.Round(Precio * (100m - DescuentoPorcentaje) / 100m, 2, MidpointRounding.AwayFromZero);

    public int StockActual { get; set; }
    public bool Activo { get; set; } = true;

    // Tienda web
    public string Descripcion { get; set; } = string.Empty;
    public string? ImagenUrl { get; set; }
    public bool VisibleEnTienda { get; set; } = true;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}