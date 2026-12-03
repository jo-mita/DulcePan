namespace DulcePan.Domain.Entities;

/// <summary>Categoría del menú (Panadería, Repostería, Bebidas...). Los productos la guardan por nombre.</summary>
public class Categoria
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nombre { get; set; } = string.Empty;
    public string Icono { get; set; } = "🍞";
    public int Orden { get; set; }
    public bool Activa { get; set; } = true;
    public DateTime CreadaUtc { get; set; } = DateTime.UtcNow;
}
