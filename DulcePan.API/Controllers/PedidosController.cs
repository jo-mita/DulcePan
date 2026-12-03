using Microsoft.AspNetCore.Authorization;
using DulcePan.Application.DTOs;
using DulcePan.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace DulcePan.API.Controllers;

/// <summary>Pedidos de la tienda web vistos desde el POS (uso del personal).</summary>
[ApiController]
[Authorize]
[Route("api/pedidos")]
public class PedidosController(PedidoService pedidos) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PedidoDto>>> Listar([FromQuery] Guid? sucursalId, [FromQuery] bool incluirCerrados = false) =>
        Ok(await pedidos.ListarAsync(sucursalId, incluirCerrados));

    [HttpPost("{id:guid}/estado")]
    public Task<IActionResult> CambiarEstado(Guid id, [FromBody] CambiarEstadoPedidoRequest req) =>
        Ejecutar(async () => Ok(await pedidos.CambiarEstadoAsync(id, req.Estado)));

    [HttpPost("{id:guid}/facturar")]
    public Task<IActionResult> Facturar(Guid id, [FromBody] FacturarPedidoRequest req) =>
        Ejecutar(async () => Ok(await pedidos.FacturarAsync(id, req.MetodoPagoEnTienda)));

    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
    {
        try { return await accion(); }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }
}
