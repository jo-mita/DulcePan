using Microsoft.AspNetCore.Authorization;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ProductosController(IDulcePanDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<Producto>>> GetProductos()
        => Ok(await db.Productos.Where(p => p.Activo).OrderBy(p => p.Nombre).ToListAsync());

    [HttpPost]
    [Authorize(Roles = RolesUsuario.Admin)]
    public async Task<ActionResult<Producto>> CrearProducto([FromBody] Producto producto)
    {
        producto.Id = Guid.NewGuid();
        producto.UpdatedAtUtc = DateTime.UtcNow;
        db.Productos.Add(producto);

        // Inicializar stock en las 3 sucursales
        var sucursales = await db.Sucursales.ToListAsync();
        foreach (var suc in sucursales)
        {
            db.InventariosSucursal.Add(new InventarioSucursal
            {
                SucursalId = suc.Id,
                ProductoId = producto.Id,
                Stock = producto.StockActual
            });
        }

        await db.SaveChangesAsync();
        return Ok(producto);
    }

    [HttpGet("/api/sucursales")]
    public async Task<ActionResult<List<Sucursal>>> GetSucursales()
        => Ok(await db.Sucursales.Where(s => s.Activa).ToListAsync());

    [HttpGet("/api/clientes")]
    public async Task<ActionResult<List<Cliente>>> GetClientes()
        => Ok(await db.Clientes.OrderBy(c => c.Nombre).ToListAsync());
}