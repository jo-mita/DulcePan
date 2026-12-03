namespace DulcePan.Application.DTOs;

// ---------- Inicio de sesión ----------

public record LoginRequest(string Usuario, string Contrasena);

public record UsuarioSesionDto(Guid Id, string NombreCompleto, string NombreUsuario, string Rol, bool DebeCambiarContrasena);

public record CambiarContrasenaRequest(string ContrasenaActual, string ContrasenaNueva);

// ---------- Usuarios ----------

public record UsuarioAdminDto(
    Guid Id,
    string NombreCompleto,
    string NombreUsuario,
    string Rol,
    bool Activo,
    bool DebeCambiarContrasena,
    bool Bloqueado,
    DateTime? UltimoAccesoUtc);

public record CrearUsuarioRequest(string NombreCompleto, string NombreUsuario, string Rol, string ContrasenaTemporal);

public record ActualizarUsuarioRequest(string NombreCompleto, string Rol, bool Activo);

public record RestablecerContrasenaRequest(string ContrasenaTemporal);

// ---------- Categorías ----------

public record CategoriaAdminDto(Guid Id, string Nombre, string Icono, int Orden, bool Activa, int CantidadProductos);

public record GuardarCategoriaRequest(string Nombre, string? Icono, bool Activa);

public record OrdenCategoriasRequest(List<Guid> Ids);

// ---------- Productos ----------

public record StockSucursalDto(Guid SucursalId, string SucursalNombre, int Stock);

public record ProductoAdminDto(
    Guid Id,
    string Codigo,
    string Nombre,
    string Categoria,
    decimal Precio,
    string Descripcion,
    string? ImagenUrl,
    bool Activo,
    bool VisibleEnTienda,
    List<StockSucursalDto> Stock,
    decimal DescuentoPorcentaje = 0,
    decimal PrecioFinal = 0);

public record StockProductoDto(Guid SucursalId, int Stock);

public record GuardarProductoRequest(
    string? Codigo,
    string Nombre,
    string Categoria,
    decimal Precio,
    string? Descripcion,
    string? ImagenUrl,
    bool VisibleEnTienda,
    bool Activo,
    List<StockProductoDto>? Stock,
    decimal DescuentoPorcentaje = 0);

// ---------- Imágenes ----------

public record ImagenSubidaDto(string Url);
