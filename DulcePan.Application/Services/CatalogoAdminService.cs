using System.Globalization;
using System.Text;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Application.Services;

/// <summary>Administración del menú desde el admin: categorías y productos (con foto, descripción y stock).</summary>
public class CatalogoAdminService(IDulcePanDbContext db)
{
    private static readonly Dictionary<string, string> IconosConocidos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Panadería"] = "🥖", ["Repostería"] = "🎂", ["Hojaldre"] = "🥐", ["Bebidas"] = "🥤",
        ["Galletas"] = "🍪", ["Desayunos"] = "🍳", ["Dulces"] = "🍬", ["Café"] = "☕",
        ["Salado"] = "🥐", ["Postres"] = "🍮"
    };

    // ---------------- Categorías ----------------

    /// <summary>Crea las categorías que los productos ya usan y todavía no existen en la tabla.</summary>
    public async Task SincronizarCategoriasAsync()
    {
        var existentes = await db.Categorias.ToListAsync();
        var usadas = (await db.Productos.ToListAsync()).Select(p => p.Categoria).Distinct().ToList();
        var orden = existentes.Count == 0 ? 0 : existentes.Max(c => c.Orden);
        var hubo = false;

        foreach (var nombre in usadas.OrderBy(n => n))
        {
            if (string.IsNullOrWhiteSpace(nombre) || existentes.Any(c => Igual(c.Nombre, nombre))) continue;
            db.Categorias.Add(new Categoria
            {
                Nombre = nombre,
                Icono = IconosConocidos.GetValueOrDefault(nombre, "🍞"),
                Orden = ++orden
            });
            hubo = true;
        }
        if (hubo) await db.SaveChangesAsync();
    }

    public async Task<List<CategoriaAdminDto>> ListarCategoriasAsync()
    {
        var categorias = await db.Categorias.ToListAsync();
        var productos = await db.Productos.Where(p => p.Activo).ToListAsync();
        return categorias
            .OrderBy(c => c.Orden).ThenBy(c => c.Nombre)
            .Select(c => new CategoriaAdminDto(c.Id, c.Nombre, c.Icono, c.Orden, c.Activa,
                productos.Count(p => Igual(p.Categoria, c.Nombre))))
            .ToList();
    }

    public async Task<CategoriaAdminDto> CrearCategoriaAsync(GuardarCategoriaRequest req)
    {
        var (nombre, icono) = ValidarCategoria(req);
        var categorias = await db.Categorias.ToListAsync();
        if (categorias.Any(c => Igual(c.Nombre, nombre)))
            throw new InvalidOperationException("Ya existe una categoría con ese nombre.");

        var nueva = new Categoria
        {
            Nombre = nombre,
            Icono = icono,
            Activa = req.Activa,
            Orden = categorias.Count == 0 ? 1 : categorias.Max(c => c.Orden) + 1
        };
        db.Categorias.Add(nueva);
        await db.SaveChangesAsync();
        return new CategoriaAdminDto(nueva.Id, nueva.Nombre, nueva.Icono, nueva.Orden, nueva.Activa, 0);
    }

    public async Task<CategoriaAdminDto> ActualizarCategoriaAsync(Guid id, GuardarCategoriaRequest req)
    {
        var (nombre, icono) = ValidarCategoria(req);
        var categorias = await db.Categorias.ToListAsync();
        var categoria = categorias.FirstOrDefault(c => c.Id == id)
            ?? throw new KeyNotFoundException("Categoría no encontrada.");
        if (categorias.Any(c => c.Id != id && Igual(c.Nombre, nombre)))
            throw new InvalidOperationException("Ya existe una categoría con ese nombre.");

        // Si cambia el nombre, los productos de esa categoría pasan al nombre nuevo
        if (categoria.Nombre != nombre)
        {
            foreach (var p in (await db.Productos.ToListAsync()).Where(p => Igual(p.Categoria, categoria.Nombre)))
            {
                p.Categoria = nombre;
                p.UpdatedAtUtc = DateTime.UtcNow;
            }
        }

        categoria.Nombre = nombre;
        categoria.Icono = icono;
        categoria.Activa = req.Activa;
        await db.SaveChangesAsync();

        var cantidad = (await db.Productos.Where(p => p.Activo).ToListAsync()).Count(p => Igual(p.Categoria, nombre));
        return new CategoriaAdminDto(categoria.Id, categoria.Nombre, categoria.Icono, categoria.Orden, categoria.Activa, cantidad);
    }

    public async Task EliminarCategoriaAsync(Guid id)
    {
        var categoria = await db.Categorias.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Categoría no encontrada.");
        var enUso = (await db.Productos.ToListAsync()).Count(p => Igual(p.Categoria, categoria.Nombre));
        if (enUso > 0)
            throw new InvalidOperationException(
                $"La categoría tiene {enUso} producto(s). Muévelos a otra categoría primero, o mejor apágala para ocultarla de la tienda.");

        db.Categorias.Remove(categoria);
        await db.SaveChangesAsync();
    }

    public async Task<List<CategoriaAdminDto>> OrdenarCategoriasAsync(OrdenCategoriasRequest req)
    {
        var categorias = await db.Categorias.ToListAsync();
        var orden = 1;
        foreach (var id in req.Ids ?? [])
        {
            var c = categorias.FirstOrDefault(x => x.Id == id);
            if (c is not null) c.Orden = orden++;
        }
        foreach (var c in categorias.Where(c => !(req.Ids ?? []).Contains(c.Id)).OrderBy(c => c.Orden))
            c.Orden = orden++;
        await db.SaveChangesAsync();
        return await ListarCategoriasAsync();
    }

    // ---------------- Productos ----------------

    public async Task<List<ProductoAdminDto>> ListarProductosAsync()
    {
        var productos = await db.Productos.ToListAsync();
        var categorias = await db.Categorias.ToListAsync();
        var sucursales = await db.Sucursales.ToListAsync();
        var inventario = await db.InventariosSucursal.ToListAsync();

        int OrdenDe(string cat) => categorias.FirstOrDefault(c => Igual(c.Nombre, cat))?.Orden ?? int.MaxValue;

        return productos
            .OrderBy(p => p.Activo ? 0 : 1).ThenBy(p => OrdenDe(p.Categoria)).ThenBy(p => p.Nombre)
            .Select(p => Mapear(p, sucursales, inventario))
            .ToList();
    }

    public async Task<ProductoAdminDto> CrearProductoAsync(GuardarProductoRequest req)
    {
        var datos = await ValidarProductoAsync(req, null);
        var producto = new Producto
        {
            Codigo = datos.Codigo,
            Nombre = datos.Nombre,
            Categoria = datos.Categoria,
            Precio = req.Precio,
            DescuentoPorcentaje = req.DescuentoPorcentaje,
            Descripcion = datos.Descripcion,
            ImagenUrl = req.ImagenUrl,
            VisibleEnTienda = req.VisibleEnTienda,
            Activo = req.Activo
        };
        db.Productos.Add(producto);

        var sucursales = await db.Sucursales.ToListAsync();
        foreach (var s in sucursales)
        {
            var stock = req.Stock?.FirstOrDefault(x => x.SucursalId == s.Id)?.Stock ?? 0;
            db.InventariosSucursal.Add(new InventarioSucursal { SucursalId = s.Id, ProductoId = producto.Id, Stock = stock });
        }

        await db.SaveChangesAsync();
        return Mapear(producto, sucursales, await db.InventariosSucursal.ToListAsync());
    }

    public async Task<ProductoAdminDto> ActualizarProductoAsync(Guid id, GuardarProductoRequest req)
    {
        var producto = await db.Productos.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new KeyNotFoundException("Producto no encontrado.");
        var datos = await ValidarProductoAsync(req, id);

        producto.Codigo = datos.Codigo;
        producto.Nombre = datos.Nombre;
        producto.Categoria = datos.Categoria;
        producto.Precio = req.Precio;
        producto.DescuentoPorcentaje = req.DescuentoPorcentaje;
        producto.Descripcion = datos.Descripcion;
        producto.ImagenUrl = req.ImagenUrl;
        producto.VisibleEnTienda = req.VisibleEnTienda;
        producto.Activo = req.Activo;
        producto.UpdatedAtUtc = DateTime.UtcNow;

        var sucursales = await db.Sucursales.ToListAsync();
        var inventario = await db.InventariosSucursal.ToListAsync();
        foreach (var ajuste in req.Stock ?? [])
        {
            if (!sucursales.Any(s => s.Id == ajuste.SucursalId)) continue;
            var fila = inventario.FirstOrDefault(i => i.ProductoId == id && i.SucursalId == ajuste.SucursalId);
            if (fila is null)
                db.InventariosSucursal.Add(new InventarioSucursal { SucursalId = ajuste.SucursalId, ProductoId = id, Stock = ajuste.Stock });
            else
                fila.Stock = ajuste.Stock;
        }

        await db.SaveChangesAsync();
        return Mapear(producto, sucursales, await db.InventariosSucursal.ToListAsync());
    }

    // ---------------- Descuentos por categoría (de la app de escritorio) ----------------

    /// <summary>Aplica (o quita, con 0) el mismo descuento a todos los productos de una categoría. Devuelve cuántos cambió.</summary>
    public async Task<int> AplicarDescuentoCategoriaAsync(DescuentoCategoriaRequest req)
    {
        ValidarDescuento(req.Porcentaje);
        var categoria = (req.Categoria ?? string.Empty).Trim();
        if (categoria.Length == 0)
            throw new InvalidOperationException("Elige la categoría a la que quieres aplicar el descuento.");

        var afectados = (await db.Productos.ToListAsync()).Where(p => Igual(p.Categoria, categoria)).ToList();
        foreach (var p in afectados)
        {
            p.DescuentoPorcentaje = req.Porcentaje;
            p.UpdatedAtUtc = DateTime.UtcNow;
        }
        if (afectados.Count > 0) await db.SaveChangesAsync();
        return afectados.Count;
    }

    private static void ValidarDescuento(decimal porcentaje)
    {
        if (porcentaje < 0 || porcentaje >= 100)
            throw new InvalidOperationException("El descuento debe estar entre 0 y 99.99 %.");
    }

    // ---------------- Catálogo de la app de escritorio ----------------

    /// <summary>
    /// Agrega los 46 productos de la app de escritorio (con foto, descuento y stock). Se hace una sola vez
    /// (queda marcado en Configuraciones) y nunca toca un producto que ya exista con el mismo nombre.
    /// </summary>
    public Task<int> SembrarCatalogoBaseAsync() =>
        SembrarAsync(CatalogoBase.ClaveConfiguracion,
            CatalogoBase.Productos.Select(p => (p.Nombre, p.Categoria, p.Precio, p.Stock, p.Imagen, p.Descuento, Descripcion: string.Empty)));

    /// <summary>
    /// Agrega los productos dominicanos (quipes, catibías, quesillo, jugos naturales...). Una sola vez, sin tocar los existentes.
    /// </summary>
    public Task<int> SembrarCatalogoDominicanoAsync() =>
        SembrarAsync(CatalogoDominicano.ClaveConfiguracion, CatalogoDominicano.Productos);

    /// <summary>
    /// Pone las fotos reales de <see cref="FotosCatalogo"/> a los productos que no tienen foto o que todavía usan
    /// la ilustración vieja de /catalogo. Una sola vez por base de datos; no toca fotos subidas desde el admin.
    /// </summary>
    public async Task<int> AplicarFotosCatalogoAsync()
    {
        if (await db.Configuraciones.AnyAsync(c => c.Clave == FotosCatalogo.ClaveConfiguracion)) return 0;

        var cambiados = 0;
        foreach (var producto in await db.Productos.ToListAsync())
        {
            if (!FotosCatalogo.PorNombre.TryGetValue(producto.Nombre.Trim(), out var archivo)) continue;
            var nueva = "/catalogo/" + archivo;
            var actual = producto.ImagenUrl;
            var reemplazable = string.IsNullOrWhiteSpace(actual) || actual.StartsWith("/catalogo/", StringComparison.Ordinal);
            if (!reemplazable || actual == nueva) continue;
            producto.ImagenUrl = nueva;
            cambiados++;
        }

        db.Configuraciones.Add(new Configuracion { Clave = FotosCatalogo.ClaveConfiguracion, Valor = $"{{\"productos\":{cambiados}}}" });
        await db.SaveChangesAsync();
        return cambiados;
    }

    private async Task<int> SembrarAsync(
        string clave,
        IEnumerable<(string Nombre, string Categoria, decimal Precio, int Stock, string Imagen, decimal Descuento, string Descripcion)> catalogo)
    {
        if (await db.Configuraciones.AnyAsync(c => c.Clave == clave)) return 0;

        var categorias = await db.Categorias.ToListAsync();
        var productos = await db.Productos.ToListAsync();
        var sucursales = await db.Sucursales.ToListAsync();
        var orden = categorias.Count == 0 ? 0 : categorias.Max(c => c.Orden);
        var agregados = 0;

        foreach (var (nombre, categoriaApp, precio, stock, imagen, descuento, descripcion) in catalogo)
        {
            if (productos.Any(p => Igual(p.Nombre, nombre))) continue;

            var (nombreCategoria, icono) = CatalogoBase.Categorias[categoriaApp];
            if (!categorias.Any(c => Igual(c.Nombre, nombreCategoria)))
            {
                var nueva = new Categoria { Nombre = nombreCategoria, Icono = icono, Orden = ++orden };
                db.Categorias.Add(nueva);
                categorias.Add(nueva);
            }

            var producto = new Producto
            {
                Codigo = GenerarCodigo(nombreCategoria, productos),
                Nombre = nombre,
                Categoria = nombreCategoria,
                Precio = precio,
                DescuentoPorcentaje = descuento,
                Descripcion = descripcion,
                ImagenUrl = "/catalogo/" + imagen,
                StockActual = 0
            };
            db.Productos.Add(producto);
            productos.Add(producto);

            // Cada sucursal arranca con este stock (se ajusta después en Administración → Productos)
            foreach (var s in sucursales)
                db.InventariosSucursal.Add(new InventarioSucursal { SucursalId = s.Id, ProductoId = producto.Id, Stock = stock });
            agregados++;
        }

        db.Configuraciones.Add(new Configuracion { Clave = clave, Valor = $"{{\"productos\":{agregados}}}" });
        await db.SaveChangesAsync();
        return agregados;
    }

    // ---------------- Validaciones ----------------

    private static (string Nombre, string Icono) ValidarCategoria(GuardarCategoriaRequest req)
    {
        var nombre = (req.Nombre ?? string.Empty).Trim();
        if (nombre.Length < 2 || nombre.Length > 40)
            throw new InvalidOperationException("El nombre de la categoría debe tener de 2 a 40 letras.");
        var icono = (req.Icono ?? string.Empty).Trim();
        if (icono.Length == 0) icono = IconosConocidos.GetValueOrDefault(nombre, "🍞");
        if (icono.Length > 8)
            throw new InvalidOperationException("El ícono debe ser un emoji.");
        return (nombre, icono);
    }

    private async Task<(string Codigo, string Nombre, string Categoria, string Descripcion)> ValidarProductoAsync(GuardarProductoRequest req, Guid? idActual)
    {
        var nombre = (req.Nombre ?? string.Empty).Trim();
        if (nombre.Length < 2 || nombre.Length > 80)
            throw new InvalidOperationException("El nombre del producto debe tener de 2 a 80 letras.");
        if (req.Precio <= 0 || req.Precio > 1_000_000)
            throw new InvalidOperationException("Escribe un precio mayor que cero.");
        ValidarDescuento(req.DescuentoPorcentaje);

        var descripcion = (req.Descripcion ?? string.Empty).Trim();
        if (descripcion.Length > 500)
            throw new InvalidOperationException("La descripción es demasiado larga (máximo 500 caracteres).");

        if (req.ImagenUrl is not null && !ConfiguracionService.EsImagenPropia(req.ImagenUrl))
            throw new InvalidOperationException("La imagen no es válida. Súbela de nuevo.");

        var categoria = (await db.Categorias.ToListAsync()).FirstOrDefault(c => Igual(c.Nombre, (req.Categoria ?? string.Empty).Trim()))
            ?? throw new InvalidOperationException("Elige una categoría que exista.");

        foreach (var s in req.Stock ?? [])
            if (s.Stock < 0 || s.Stock > 100_000)
                throw new InvalidOperationException("El stock debe estar entre 0 y 100,000.");

        var productos = await db.Productos.ToListAsync();
        var codigo = (req.Codigo ?? string.Empty).Trim().ToUpperInvariant();
        if (codigo.Length == 0)
            codigo = GenerarCodigo(categoria.Nombre, productos);
        if (codigo.Length > 20 || !codigo.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
            throw new InvalidOperationException("El código solo puede tener letras, números y guiones (máximo 20).");
        if (productos.Any(p => p.Id != idActual && p.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Ya hay un producto con el código {codigo}.");

        return (codigo, nombre, categoria.Nombre, descripcion);
    }

    private static string GenerarCodigo(string categoria, List<Producto> productos)
    {
        var sinAcentos = new string(categoria.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsAsciiLetter(c))
            .ToArray()).ToUpperInvariant();
        var prefijo = (sinAcentos.Length >= 3 ? sinAcentos[..3] : sinAcentos.PadRight(3, 'X'));

        for (var n = 1; n < 1000; n++)
        {
            var codigo = $"{prefijo}-{n:000}";
            if (!productos.Any(p => p.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase)))
                return codigo;
        }
        return $"{prefijo}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }

    private static ProductoAdminDto Mapear(Producto p, List<Sucursal> sucursales, List<InventarioSucursal> inventario) => new(
        p.Id, p.Codigo, p.Nombre, p.Categoria, p.Precio, p.Descripcion, p.ImagenUrl, p.Activo, p.VisibleEnTienda,
        sucursales.OrderBy(s => s.Nombre)
            .Select(s => new StockSucursalDto(s.Id, s.Nombre,
                inventario.FirstOrDefault(i => i.ProductoId == p.Id && i.SucursalId == s.Id)?.Stock ?? 0))
            .ToList(),
        p.DescuentoPorcentaje, p.PrecioFinal);

    private static bool Igual(string a, string b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
}
