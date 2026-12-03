namespace DulcePan.Domain.Entities;

public class SyncRegistro
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Entidad { get; set; } = string.Empty; // "Venta", "Producto"
    public Guid EntidadId { get; set; }
    public string Accion { get; set; } = "CREATE";
    public string PayloadJson { get; set; } = string.Empty;
    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
    public bool Procesado { get; set; } = false;
    public int Intentos { get; set; } = 0;
}