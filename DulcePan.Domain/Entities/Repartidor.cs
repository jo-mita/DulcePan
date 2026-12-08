namespace DulcePan.Domain.Entities;

/// <summary>Motorizado que lleva los pedidos a domicilio.</summary>
public class Repartidor
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nombre { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
}
