using DulcePan.Domain.Entities;

namespace DulcePan.Application.Seguridad;

/// <summary>
/// Usuarios del equipo que se crean en cualquier computadora donde corra DulcePan (una sola vez por base de datos),
/// para que cada quien entre con su propio usuario y no con el del admin.
/// Aquí solo está la huella cifrada (PBKDF2) de la contraseña temporal, nunca la contraseña. El administrador
/// le pasa a cada uno su contraseña temporal en privado, y el sistema obliga a cambiarla al entrar por primera vez.
/// Si el usuario ya existe en esa computadora, no se toca.
/// </summary>
public static class UsuariosEquipo
{
    public const string ClaveConfiguracion = "usuarios-equipo-v1";

    public static readonly (string NombreCompleto, string NombreUsuario, string Rol, string ContrasenaHash)[] Lista =
    [
        new("Lissenny Mota", "lmota", RolesUsuario.Admin, "PBKDF2-SHA256$210000$r9uWBEwpih+9BCy+ii1TeQ==$Xay/dCLK7UkTfaQgHy0yFYbQWRLrLAA3mE/C/YQfdj8="),
        new("Osias Suriel", "osuriel", RolesUsuario.Admin, "PBKDF2-SHA256$210000$kAgOfx82osqSOsdNlUooLA==$jTgrZ6QsN+lvKqR/ZWwERYiZcrXTc4+6oKSZ+vtJpaM="),
        new("Jeramell Feliz", "jfeliz", RolesUsuario.Admin, "PBKDF2-SHA256$210000$Wcv4Xqv8z/diVsv3X7xXrA==$88dcZ8J3A9LPKLEkjBJayZ+M9YjV4bZNv7IXp1mqujw="),
        new("Josias Marte", "jmarte", RolesUsuario.Cajero, "PBKDF2-SHA256$210000$+v8QLb1KL6Zcn5hjOPwBAw==$SJRQks3NsYdhkXt3y/Mx3ytWi4CLKs1V9CzgU+9u+Cg="),
    ];
}
