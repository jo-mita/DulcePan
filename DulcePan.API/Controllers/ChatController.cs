using Microsoft.AspNetCore.Authorization;
using DulcePan.Application.DTOs;
using DulcePan.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace DulcePan.API.Controllers;

/// <summary>Chat con clientes visto desde el POS: el representante toma, responde o cierra conversaciones.</summary>
[ApiController]
[Authorize]
[Route("api/chat")]
public class ChatController(ChatService chat) : ControllerBase
{
    [HttpGet("conversaciones")]
    public async Task<ActionResult<List<ConversacionResumenDto>>> Listar([FromQuery] bool incluirCerradas = false) =>
        Ok(await chat.ListarAsync(incluirCerradas));

    [HttpGet("conversaciones/{id:guid}")]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var conv = await chat.ObtenerConversacionAsync(id);
        return conv is null ? NotFound(new { error = "Conversación no encontrada." }) : Ok(conv);
    }

    [HttpPost("conversaciones/{id:guid}/tomar")]
    public Task<IActionResult> Tomar(Guid id, [FromBody] TomarChatRequest req) =>
        Ejecutar(async () => Ok(await chat.TomarAsync(id, req.RepresentanteNombre)));

    [HttpPost("conversaciones/{id:guid}/responder")]
    public Task<IActionResult> Responder(Guid id, [FromBody] ResponderChatRequest req) =>
        Ejecutar(async () => Ok(await chat.ResponderAsync(id, req)));

    [HttpPost("conversaciones/{id:guid}/devolver-al-asistente")]
    public Task<IActionResult> DevolverAlAsistente(Guid id) =>
        Ejecutar(async () => Ok(await chat.DevolverAlAsistenteAsync(id)));

    [HttpPost("conversaciones/{id:guid}/cerrar")]
    public Task<IActionResult> Cerrar(Guid id) =>
        Ejecutar(async () => Ok(await chat.CerrarAsync(id)));

    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
    {
        try { return await accion(); }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }
}
