namespace DulcePan.Domain.Entities;

/// <summary>Ajustes de la tienda guardados en la base de datos (datos del negocio, apariencia...).</summary>
public class Configuracion
{
    public string Clave { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty; // JSON
    public DateTime ActualizadoUtc { get; set; } = DateTime.UtcNow;
}
