using DulcePan.Application.DTOs;
using DulcePan.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DulcePan.API.Controllers;

/// <summary>
/// Rutas PÚBLICAS que usa la tienda web. Solo exponen lo que un cliente puede ver o hacer:
/// catálogo, crear y seguir su pedido, pagarlo y chatear. Caja, inventario y reportes NO están aquí.
/// </summary>
[ApiController]
[Route("api/tienda")]
[EnableRateLimiting("publico")]
public class TiendaController(
    CatalogoTiendaService catalogo,
    PedidoService pedidos,
    ChatService chat,
    ConfiguracionService configuracion) : ControllerBase
{
    [HttpGet("info")]
    public async Task<ActionResult<NegocioInfoDto>> GetInfo() => Ok(await catalogo.ObtenerNegocioAsync());

    [HttpGet("faq")]
    public async Task<ActionResult<List<FaqDto>>> GetFaq() => Ok(await configuracion.ObtenerFaqActivasAsync());

    [HttpGet("categorias")]
    public async Task<ActionResult<List<CategoriaTiendaDto>>> GetCategorias() => Ok(await catalogo.ObtenerCategoriasAsync());

    [HttpGet("sucursales")]
    public async Task<ActionResult<List<SucursalTiendaDto>>> GetSucursales() =>
        Ok(await catalogo.ObtenerSucursalesAsync());

    [HttpGet("productos")]
    public async Task<ActionResult<List<ProductoTiendaDto>>> GetProductos([FromQuery] Guid? sucursalId) =>
        Ok(await catalogo.ObtenerProductosAsync(sucursalId));

    // ---------- Pedidos ----------

    [HttpPost("pedidos")]
    public Task<IActionResult> CrearPedido([FromBody] CrearPedidoRequest req) =>
        Ejecutar(async () => Ok(await pedidos.CrearPedidoAsync(req)));

    [HttpGet("pedidos/{codigo}")]
    public async Task<IActionResult> GetPedido(string codigo)
    {
        var pedido = await pedidos.ObtenerPorCodigoAsync(codigo);
        return pedido is null ? NotFound(new { error = "No encontramos un pedido con ese código." }) : Ok(pedido);
    }

    /// <summary>Pago en línea SIMULADO. En producción aquí respondería la procesadora (AZUL/CardNet).</summary>
    [HttpPost("pedidos/{codigo}/pago-simulado")]
    public Task<IActionResult> PagarSimulado(string codigo, [FromBody] PagoSimuladoRequest req) =>
        Ejecutar(async () => Ok(await pedidos.PagarEnLineaAsync(codigo, req.Aprobar, req.Marca, req.Ultimos4)));

    [HttpPost("pedidos/{codigo}/pagar-en-tienda")]
    public Task<IActionResult> PagarEnTienda(string codigo) =>
        Ejecutar(async () => Ok(await pedidos.CambiarAPagoEnTiendaAsync(codigo)));

    [HttpPost("pedidos/{codigo}/cancelar-pago")]
    public Task<IActionResult> CancelarPago(string codigo) =>
        Ejecutar(async () => Ok(await pedidos.CancelarPagoEnLineaAsync(codigo)));

    // ---------- Chat ----------

    [HttpPost("chat")]
    public Task<IActionResult> EnviarMensaje([FromBody] ChatEnviarRequest req) =>
        Ejecutar(async () => Ok(await chat.EnviarMensajeClienteAsync(req)));

    [HttpGet("chat/{id:guid}")]
    public async Task<IActionResult> GetConversacion(Guid id)
    {
        var conv = await chat.ObtenerConversacionAsync(id);
        return conv is null ? NotFound(new { error = "Conversación no encontrada." }) : Ok(conv);
    }

    [HttpPost("chat/{id:guid}/representante")]
    public Task<IActionResult> PedirRepresentante(Guid id) =>
        Ejecutar(async () => Ok(await chat.SolicitarRepresentanteAsync(id)));

    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
    {
        try
        {
            return await accion();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
