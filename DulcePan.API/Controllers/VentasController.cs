using Microsoft.AspNetCore.Authorization;
using DulcePan.Application.DTOs;
using DulcePan.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace DulcePan.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class VentasController(VentaService ventaService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<VentaResponseDto>>> GetVentas()
        => Ok(await ventaService.ObtenerVentasAsync());

    [HttpPost]
    public async Task<ActionResult<VentaResponseDto>> CrearVenta([FromBody] CrearVentaRequest request)
    {
        try
        {
            var result = await ventaService.RegistrarVentaAsync(request);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}