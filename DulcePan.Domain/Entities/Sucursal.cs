namespace DulcePan.Domain.Entities;

public class Sucursal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Codigo { get; set; } = string.Empty; // NAC, CHA, ALC
    public string Nombre { get; set; } = string.Empty; // Naco, Charles, Los Alcarrizos
    public string Direccion { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;
}