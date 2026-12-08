using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Application.Services;

/// <summary>
/// Lo que la tienda web puede ver: datos del negocio, sucursales y productos con precios reales.
/// La disponibilidad ya descuenta lo que está apartado en pedidos web que todavía no se han facturado.
/// </summary>
public class CatalogoTiendaService(IDulcePanDbContext db, ConfiguracionService configuracion, IPasarelaPago pasarela, DeliveryOptions delivery)
{
    /// <summary>Estados en los que un pedido tiene mercancía apartada (aún no facturado ni cancelado).</summary>
    public static readonly string[] EstadosQueReservan =
        [EstadosPedido.Nuevo, EstadosPedido.EnPreparacion, EstadosPedido.Listo, EstadosPedido.EnCamino];

    public async Task<NegocioInfoDto> ObtenerNegocioAsync()
    {
        var negocio = await configuracion.ObtenerNegocioAsync();
        var apariencia = await configuracion.ObtenerAparienciaAsync();
        return new NegocioInfoDto(
            negocio.Nombre,
            negocio.Eslogan,
            negocio.Descripcion,
            negocio.Telefono,
            negocio.WhatsApp,
            negocio.Email,
            ConfiguracionService.DescribirHorario(negocio.HorarioSemanal),
            new RedesSocialesDto(negocio.Instagram, negocio.Facebook, negocio.TikTok),
            new PasarelaInfoDto(pasarela.Nombre, pasarela.EsSimulada),
            apariencia,
            new DeliveryInfoDto(delivery.Activo, delivery.CostoEnvio, delivery.EnvioGratisDesde,
                delivery.PedidoMinimo, delivery.TiempoEstimado, delivery.Zonas),
            negocio.HorarioSemanal,
            negocio.EstadoTienda,
            ConfiguracionService.EstaAbierta(negocio, DateTime.UtcNow),
            ConfiguracionService.DiaDeHoy(DateTime.UtcNow));
    }

    /// <summary>Categorías encendidas, en el orden que se eligió en el admin.</summary>
    public async Task<List<CategoriaTiendaDto>> ObtenerCategoriasAsync()
    {
        var categorias = await db.Categorias.Where(c => c.Activa).ToListAsync();
        return categorias.OrderBy(c => c.Orden).ThenBy(c => c.Nombre)
            .Select(c => new CategoriaTiendaDto(c.Nombre, c.Icono))
            .ToList();
    }

    public async Task<List<SucursalTiendaDto>> ObtenerSucursalesAsync()
    {
        var sucursales = await db.Sucursales.Where(s => s.Activa).ToListAsync();
        return sucursales
            .OrderBy(s => s.Nombre)
            .Select(s => new SucursalTiendaDto(s.Id, s.Codigo, s.Nombre, s.Direccion))
            .ToList();
    }

    public async Task<List<ProductoTiendaDto>> ObtenerProductosAsync(Guid? sucursalId)
    {
        var productos = await db.Productos.Where(p => p.Activo && p.VisibleEnTienda).ToListAsync();
        var categorias = await db.Categorias.ToListAsync();
        var disponibles = await CalcularDisponiblesAsync(sucursalId);

        // Los productos de una categoría apagada no se muestran en la tienda
        bool CategoriaVisible(string nombre)
        {
            var c = categorias.FirstOrDefault(x => string.Equals(x.Nombre, nombre, StringComparison.OrdinalIgnoreCase));
            return c is null || c.Activa;
        }
        int Orden(string nombre) =>
            categorias.FirstOrDefault(x => string.Equals(x.Nombre, nombre, StringComparison.OrdinalIgnoreCase))?.Orden ?? int.MaxValue;

        return productos
            .Where(p => CategoriaVisible(p.Categoria))
            .OrderBy(p => Orden(p.Categoria)).ThenBy(p => p.Nombre)
            .Select(p => new ProductoTiendaDto(
                p.Id, p.Codigo, p.Nombre, p.Categoria, p.PrecioFinal,
                disponibles.TryGetValue(p.Id, out var d) ? Math.Max(0, d) : 0,
                p.Descripcion, p.ImagenUrl, p.Precio, p.DescuentoPorcentaje))
            .ToList();
    }

    /// <summary>Unidades disponibles por producto (stock menos lo apartado en pedidos web abiertos).</summary>
    public async Task<Dictionary<Guid, int>> CalcularDisponiblesAsync(Guid? sucursalId, Guid? excluirPedidoId = null)
    {
        var inventario = await db.InventariosSucursal.ToListAsync();
        var pedidosAbiertos = await db.Pedidos
            .Include(p => p.Detalles)
            .Where(p => EstadosQueReservan.Contains(p.Estado) && p.VentaId == null)
            .ToListAsync();

        if (sucursalId.HasValue)
        {
            inventario = inventario.Where(i => i.SucursalId == sucursalId.Value).ToList();
            pedidosAbiertos = pedidosAbiertos.Where(p => p.SucursalId == sucursalId.Value).ToList();
        }

        if (excluirPedidoId.HasValue)
            pedidosAbiertos = pedidosAbiertos.Where(p => p.Id != excluirPedidoId.Value).ToList();

        var resultado = inventario
            .GroupBy(i => i.ProductoId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Stock));

        foreach (var detalle in pedidosAbiertos.SelectMany(p => p.Detalles))
        {
            if (resultado.ContainsKey(detalle.ProductoId))
                resultado[detalle.ProductoId] -= detalle.Cantidad;
        }

        return resultado;
    }
}
