namespace DulcePan.Domain.Entities;

/// <summary>Persona que entra al sistema interno (POS y administración).</summary>
public class Usuario
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string NombreCompleto { get; set; } = string.Empty;
    public string NombreUsuario { get; set; } = string.Empty;   // con el que inicia sesión (en minúsculas)
    public string ContrasenaHash { get; set; } = string.Empty;  // nunca se guarda la contraseña, solo su huella cifrada
    public string Rol { get; set; } = RolesUsuario.Cajero;
    public bool Activo { get; set; } = true;
    public bool DebeCambiarContrasena { get; set; } = true;

    // Protección contra adivinar contraseñas
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHastaUtc { get; set; }

    /// <summary>Cambia al cambiar la contraseña o desactivar el usuario: cierra las sesiones abiertas.</summary>
    public string SelloSeguridad { get; set; } = Guid.NewGuid().ToString("N");

    public DateTime? UltimoAccesoUtc { get; set; }
    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
}

public static class RolesUsuario
{
    public const string Admin = "Admin";     // todo, incluida la administración de la tienda web
    public const string Cajero = "Cajero";   // ventas, caja, pedidos y chat

    public static readonly string[] Todos = [Admin, Cajero];
}
