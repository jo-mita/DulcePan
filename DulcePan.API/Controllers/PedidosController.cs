using Microsoft.AspNetCore.Authorization;
using DulcePan.Application.DTOs;
using DulcePan.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace DulcePan.API.Controllers;

/// <summary>Pedidos de la tienda web vistos desde el POS (uso del personal).</summary>
[ApiController]
[Authorize]
[Route("api/pedidos")]
public class PedidosController(PedidoService pedidos, RepartidorService repartidores) : ControllerBase
{
    /// <summary>Pedido a domicilio que toma el personal por teléfono o WhatsApp (RF-15).</summary>
    [HttpPost]
    public Task<IActionResult> CrearDesdePos([FromBody] CrearPedidoRequest req) =>
        Ejecutar(async () => Ok(await pedidos.CrearPedidoAsync(req, Domain.Entities.OrigenesPedido.Pos)));

    [HttpPost("{id:guid}/asignar-repartidor")]
    public Task<IActionResult> AsignarRepartidor(Guid id, [FromBody] AsignarRepartidorRequest req) =>
        Ejecutar(async () => Ok(await pedidos.AsignarRepartidorAsync(id, req.RepartidorId)));

    [HttpGet("/api/repartidores")]
    public async Task<ActionResult<List<RepartidorDto>>> Repartidores() => Ok(await repartidores.ListarAsync());

    [HttpPost("/api/repartidores")]
    [Authorize(Roles = Domain.Entities.RolesUsuario.Admin)]
    public Task<IActionResult> CrearRepartidor([FromBody] GuardarRepartidorRequest req) =>
        Ejecutar(async () => Ok(await repartidores.CrearAsync(req)));

    [HttpPut("/api/repartidores/{id:guid}")]
    [Authorize(Roles = Domain.Entities.RolesUsuario.Admin)]
    public Task<IActionResult> ActualizarRepartidor(Guid id, [FromBody] GuardarRepartidorRequest req) =>
        Ejecutar(async () => Ok(await repartidores.ActualizarAsync(id, req)));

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
