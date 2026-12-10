using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Application.Seguridad;
using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Application.Services;

/// <summary>Inicio de sesión y manejo de usuarios del sistema interno.</summary>
public class AuthService(IDulcePanDbContext db)
{
    private const int MaxIntentos = 8;
    private static readonly TimeSpan TiempoBloqueo = TimeSpan.FromMinutes(10);
    private const string MensajeGenerico = "Usuario o contraseña incorrectos.";

    // Se usa para tardar lo mismo aunque el usuario no exista (así no se puede adivinar qué usuarios hay)
    private static readonly string HashFalso = HasherContrasenas.Hash("contrasena-de-relleno-123");

    // ---------------- Sesión ----------------

    public async Task<Usuario> LoginAsync(LoginRequest req)
    {
        var nombre = Normalizar(req.Usuario);
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombre);

        if (usuario is null || !usuario.Activo)
        {
            HasherContrasenas.Verificar(req.Contrasena ?? string.Empty, HashFalso);
            throw new UnauthorizedAccessException(MensajeGenerico);
        }

        if (usuario.BloqueadoHastaUtc is { } hasta && hasta > DateTime.UtcNow)
        {
            var minutos = Math.Max(1, (int)Math.Ceiling((hasta - DateTime.UtcNow).TotalMinutes));
            throw new UnauthorizedAccessException($"Demasiados intentos fallidos. Intenta de nuevo en {minutos} minuto(s).");
        }

        if (!HasherContrasenas.Verificar(req.Contrasena ?? string.Empty, usuario.ContrasenaHash))
        {
            usuario.IntentosFallidos++;
            if (usuario.IntentosFallidos >= MaxIntentos)
            {
                usuario.BloqueadoHastaUtc = DateTime.UtcNow.Add(TiempoBloqueo);
                usuario.IntentosFallidos = 0;
                await db.SaveChangesAsync();
                throw new UnauthorizedAccessException($"Demasiados intentos fallidos. La cuenta queda bloqueada {TiempoBloqueo.TotalMinutes:0} minutos.");
            }
            await db.SaveChangesAsync();
            throw new UnauthorizedAccessException(MensajeGenerico);
        }

        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHastaUtc = null;
        usuario.UltimoAccesoUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return usuario;
    }

    /// <summary>Se llama en cada petición: la sesión sigue válida si el usuario existe, está activo y no cambió su sello.</summary>
    public async Task<Usuario?> ValidarSesionAsync(Guid id, string? sello)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
        if (usuario is null || !usuario.Activo || usuario.SelloSeguridad != sello) return null;
        return usuario;
    }

    public async Task<Usuario> CambiarContrasenaAsync(Guid id, CambiarContrasenaRequest req)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id)
            ?? throw new KeyNotFoundException("Usuario no encontrado.");

        if (!HasherContrasenas.Verificar(req.ContrasenaActual ?? string.Empty, usuario.ContrasenaHash))
            throw new InvalidOperationException("La contraseña actual no es correcta.");
        if (HasherContrasenas.ValidarPolitica(req.ContrasenaNueva) is { } problema)
            throw new InvalidOperationException(problema);
        if (req.ContrasenaNueva == req.ContrasenaActual)
            throw new InvalidOperationException("La contraseña nueva tiene que ser distinta a la actual.");

        usuario.ContrasenaHash = HasherContrasenas.Hash(req.ContrasenaNueva);
        usuario.DebeCambiarContrasena = false;
        usuario.SelloSeguridad = Guid.NewGuid().ToString("N"); // cierra las otras sesiones abiertas
        await db.SaveChangesAsync();
        return usuario;
    }

    /// <summary>La primera vez que arranca el sistema crea el usuario "admin".</summary>
    public async Task<bool> AsegurarAdminInicialAsync(string contrasenaInicial)
    {
        if (await db.Usuarios.AnyAsync()) return false;

        db.Usuarios.Add(new Usuario
        {
            NombreCompleto = "Administrador",
            NombreUsuario = "admin",
            Rol = RolesUsuario.Admin,
            ContrasenaHash = HasherContrasenas.Hash(contrasenaInicial),
            DebeCambiarContrasena = true
        });
        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Crea los usuarios del equipo (<see cref="UsuariosEquipo"/>) con su contraseña temporal, que deben cambiar
    /// al entrar. Una sola vez por base de datos; los que ya existen no se tocan. Devuelve cuántos creó.
    /// </summary>
    public async Task<int> CrearUsuariosEquipoAsync()
    {
        if (await db.Configuraciones.AnyAsync(c => c.Clave == UsuariosEquipo.ClaveConfiguracion)) return 0;

        var creados = 0;
        foreach (var (nombreCompleto, nombreUsuario, rol, hash) in UsuariosEquipo.Lista)
        {
            if (await db.Usuarios.AnyAsync(u => u.NombreUsuario == nombreUsuario)) continue;
            db.Usuarios.Add(new Usuario
            {
                NombreCompleto = nombreCompleto,
                NombreUsuario = nombreUsuario,
                Rol = rol,
                ContrasenaHash = hash,
                DebeCambiarContrasena = true
            });
            creados++;
        }

        db.Configuraciones.Add(new Configuracion { Clave = UsuariosEquipo.ClaveConfiguracion, Valor = $"{{\"creados\":{creados}}}" });
        await db.SaveChangesAsync();
        return creados;
    }

    /// <summary>
    /// Recuperación: deja al usuario 'admin' con una contraseña temporal (que debe cambiar al entrar),
    /// activo, desbloqueado y con sus sesiones anteriores cerradas. Si no existe, lo crea.
    /// </summary>
    public async Task RestablecerAdminAsync(string contrasenaTemporal)
    {
        var admin = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == "admin");
        if (admin is null)
        {
            admin = new Usuario { NombreCompleto = "Administrador", NombreUsuario = "admin" };
            db.Usuarios.Add(admin);
        }
        admin.Rol = RolesUsuario.Admin;
        admin.Activo = true;
        admin.ContrasenaHash = HasherContrasenas.Hash(contrasenaTemporal);
        admin.DebeCambiarContrasena = true;
        admin.IntentosFallidos = 0;
        admin.BloqueadoHastaUtc = null;
        admin.SelloSeguridad = Guid.NewGuid().ToString("N");
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Recuperación desde la PC del negocio: pone una contraseña temporal a un usuario que ya existe
    /// (debe cambiarla al entrar), lo desbloquea y cierra sus sesiones. Devuelve false si no existe.
    /// </summary>
    public async Task<bool> RestablecerPorNombreAsync(string nombreUsuario, string contrasenaTemporal)
    {
        var nombre = (nombreUsuario ?? string.Empty).Trim().ToLowerInvariant();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombre);
        if (usuario is null) return false;
        var error = HasherContrasenas.ValidarPolitica(contrasenaTemporal);
        if (error is not null) throw new InvalidOperationException($"{nombre}: {error}");
        usuario.ContrasenaHash = HasherContrasenas.Hash(contrasenaTemporal);
        usuario.DebeCambiarContrasena = true;
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHastaUtc = null;
        usuario.SelloSeguridad = Guid.NewGuid().ToString("N");
        await db.SaveChangesAsync();
        return true;
    }

    // ---------------- Administración de usuarios ----------------

    public async Task<List<UsuarioAdminDto>> ListarAsync()
    {
        var usuarios = await db.Usuarios.ToListAsync();
        return usuarios.OrderBy(u => u.NombreCompleto).Select(Mapear).ToList();
    }

    public async Task<UsuarioAdminDto> CrearAsync(CrearUsuarioRequest req)
    {
        var nombre = (req.NombreCompleto ?? string.Empty).Trim();
        var usuario = Normalizar(req.NombreUsuario);

        if (nombre.Length < 2 || nombre.Length > 80)
            throw new InvalidOperationException("Escribe el nombre de la persona (2 a 80 letras).");
        if (usuario.Length < 3 || usuario.Length > 30 || !usuario.All(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-'))
            throw new InvalidOperationException("El usuario debe tener de 3 a 30 caracteres: letras, números, punto, guion o guion bajo.");
        if (!RolesUsuario.Todos.Contains(req.Rol))
            throw new InvalidOperationException("Rol no válido.");
        if (HasherContrasenas.ValidarPolitica(req.ContrasenaTemporal) is { } problema)
            throw new InvalidOperationException(problema);
        if (await db.Usuarios.AnyAsync(u => u.NombreUsuario == usuario))
            throw new InvalidOperationException("Ya existe un usuario con ese nombre.");

        var nuevo = new Usuario
        {
            NombreCompleto = nombre,
            NombreUsuario = usuario,
            Rol = req.Rol,
            ContrasenaHash = HasherContrasenas.Hash(req.ContrasenaTemporal),
            DebeCambiarContrasena = true
        };
        db.Usuarios.Add(nuevo);
        await db.SaveChangesAsync();
        return Mapear(nuevo);
    }

    public async Task<UsuarioAdminDto> ActualizarAsync(Guid id, ActualizarUsuarioRequest req, Guid idQuienEdita)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id)
            ?? throw new KeyNotFoundException("Usuario no encontrado.");

        var nombre = (req.NombreCompleto ?? string.Empty).Trim();
        if (nombre.Length < 2 || nombre.Length > 80)
            throw new InvalidOperationException("Escribe el nombre de la persona (2 a 80 letras).");
        if (!RolesUsuario.Todos.Contains(req.Rol))
            throw new InvalidOperationException("Rol no válido.");

        var dejaDeSerAdmin = usuario.Rol == RolesUsuario.Admin && usuario.Activo && (req.Rol != RolesUsuario.Admin || !req.Activo);
        if (dejaDeSerAdmin)
        {
            if (id == idQuienEdita)
                throw new InvalidOperationException("No puedes quitarte tu propio acceso de administrador.");
            var otrosAdmins = (await db.Usuarios.ToListAsync()).Count(u => u.Id != id && u.Activo && u.Rol == RolesUsuario.Admin);
            if (otrosAdmins == 0)
                throw new InvalidOperationException("Tiene que quedar al menos un administrador activo.");
        }

        if (usuario.Activo && !req.Activo || usuario.Rol != req.Rol)
            usuario.SelloSeguridad = Guid.NewGuid().ToString("N"); // cierra sus sesiones

        usuario.NombreCompleto = nombre;
        usuario.Rol = req.Rol;
        usuario.Activo = req.Activo;
        await db.SaveChangesAsync();
        return Mapear(usuario);
    }

    public async Task<UsuarioAdminDto> RestablecerContrasenaAsync(Guid id, RestablecerContrasenaRequest req)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id)
            ?? throw new KeyNotFoundException("Usuario no encontrado.");
        if (HasherContrasenas.ValidarPolitica(req.ContrasenaTemporal) is { } problema)
            throw new InvalidOperationException(problema);

        usuario.ContrasenaHash = HasherContrasenas.Hash(req.ContrasenaTemporal);
        usuario.DebeCambiarContrasena = true;
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHastaUtc = null;
        usuario.SelloSeguridad = Guid.NewGuid().ToString("N");
        await db.SaveChangesAsync();
        return Mapear(usuario);
    }

    /// <summary>
    /// Quita los bloqueos por intentos fallidos. Se llama al arrancar la API: si alguien queda bloqueado,
    /// reiniciar el programa en la computadora del negocio lo desbloquea (eso solo lo puede hacer quien tiene la PC).
    /// </summary>
    public async Task<int> DesbloquearTodosAsync()
    {
        var bloqueados = await db.Usuarios
            .Where(u => u.BloqueadoHastaUtc != null || u.IntentosFallidos > 0)
            .ToListAsync();
        foreach (var u in bloqueados)
        {
            u.IntentosFallidos = 0;
            u.BloqueadoHastaUtc = null;
        }
        if (bloqueados.Count > 0) await db.SaveChangesAsync();
        return bloqueados.Count;
    }

    // ---------------- Ayudantes ----------------

    public static UsuarioSesionDto MapearSesion(Usuario u) =>
        new(u.Id, u.NombreCompleto, u.NombreUsuario, u.Rol, u.DebeCambiarContrasena);

    private static UsuarioAdminDto Mapear(Usuario u) => new(
        u.Id, u.NombreCompleto, u.NombreUsuario, u.Rol, u.Activo, u.DebeCambiarContrasena,
        u.BloqueadoHastaUtc is { } h && h > DateTime.UtcNow,
        u.UltimoAccesoUtc is { } a ? DateTime.SpecifyKind(a, DateTimeKind.Utc) : null);

    private static string Normalizar(string? usuario) => (usuario ?? string.Empty).Trim().ToLowerInvariant();
}
