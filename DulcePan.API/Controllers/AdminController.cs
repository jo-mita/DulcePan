using System.Security.Claims;
using DulcePan.Application;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Application.Services;
using DulcePan.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DulcePan.API.Controllers;

/// <summary>Administración de la tienda web y de los usuarios. Solo para administradores.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = RolesUsuario.Admin)]
public class AdminController(
    CatalogoAdminService catalogo,
    ConfiguracionService configuracion,
    AuthService auth,
    IAlmacenImagenes imagenes) : ControllerBase
{
    // ---------- Categorías ----------

    [HttpGet("categorias")]
    public async Task<IActionResult> Categorias() => Ok(await catalogo.ListarCategoriasAsync());

    [HttpPost("categorias")]
    public Task<IActionResult> CrearCategoria([FromBody] GuardarCategoriaRequest req) =>
        Ejecutar(async () => Ok(await catalogo.CrearCategoriaAsync(req)));

    [HttpPut("categorias/{id:guid}")]
    public Task<IActionResult> ActualizarCategoria(Guid id, [FromBody] GuardarCategoriaRequest req) =>
        Ejecutar(async () => Ok(await catalogo.ActualizarCategoriaAsync(id, req)));

    [HttpDelete("categorias/{id:guid}")]
    public Task<IActionResult> EliminarCategoria(Guid id) =>
        Ejecutar(async () => { await catalogo.EliminarCategoriaAsync(id); return Ok(new { mensaje = "Categoría eliminada." }); });

    [HttpPost("categorias/orden")]
    public Task<IActionResult> OrdenarCategorias([FromBody] OrdenCategoriasRequest req) =>
        Ejecutar(async () => Ok(await catalogo.OrdenarCategoriasAsync(req)));

    // ---------- Productos ----------

    [HttpGet("productos")]
    public async Task<IActionResult> Productos() => Ok(await catalogo.ListarProductosAsync());

    [HttpPost("productos")]
    public Task<IActionResult> CrearProducto([FromBody] GuardarProductoRequest req) =>
        Ejecutar(async () => Ok(await catalogo.CrearProductoAsync(req)));

    [HttpPut("productos/{id:guid}")]
    public Task<IActionResult> ActualizarProducto(Guid id, [FromBody] GuardarProductoRequest req) =>
        Ejecutar(async () => Ok(await catalogo.ActualizarProductoAsync(id, req)));

    [HttpPost("productos/descuento-categoria")]
    public Task<IActionResult> DescuentoCategoria([FromBody] DescuentoCategoriaRequest req) =>
        Ejecutar(async () =>
        {
            var cantidad = await catalogo.AplicarDescuentoCategoriaAsync(req);
            var categoria = (req.Categoria ?? string.Empty).Trim();
            var mensaje = cantidad == 0
                ? $"No hay productos en la categoría «{categoria}»."
                : req.Porcentaje == 0
                    ? $"Listo: se quitó el descuento a {cantidad} producto(s) de «{categoria}»."
                    : $"Listo: {req.Porcentaje:0.##} % de descuento aplicado a {cantidad} producto(s) de «{categoria}».";
            return Ok(new { cantidad, mensaje });
        });

    // ---------- Imágenes ----------

    [HttpPost("imagenes")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> SubirImagen(IFormFile? archivo) =>
        Ejecutar(async () =>
        {
            if (archivo is null) throw new InvalidOperationException("Elige una imagen.");
            await using var flujo = archivo.OpenReadStream();
            return Ok(new ImagenSubidaDto(await imagenes.GuardarAsync(flujo, archivo.Length)));
        });

    // ---------- Apariencia y datos del negocio ----------

    [HttpGet("apariencia")]
    public async Task<IActionResult> Apariencia() => Ok(await configuracion.ObtenerAparienciaAsync());

    [HttpPut("apariencia")]
    public Task<IActionResult> GuardarApariencia([FromBody] AparienciaDto req) =>
        Ejecutar(async () => Ok(await configuracion.GuardarAparienciaAsync(req)));

    [HttpGet("negocio")]
    public async Task<IActionResult> Negocio() => Ok(await configuracion.ObtenerNegocioAsync());

    [HttpPut("negocio")]
    public Task<IActionResult> GuardarNegocio([FromBody] NegocioOptions req) =>
        Ejecutar(async () => Ok(await configuracion.GuardarNegocioAsync(req)));

    // ---------- Preguntas frecuentes del chat ----------

    [HttpGet("faq")]
    public async Task<IActionResult> Faq() => Ok(await configuracion.ObtenerFaqAsync());

    [HttpPut("faq")]
    public Task<IActionResult> GuardarFaq([FromBody] GuardarFaqRequest req) =>
        Ejecutar(async () => Ok(await configuracion.GuardarFaqAsync(req.Items)));

    // ---------- Usuarios ----------

    [HttpGet("usuarios")]
    public async Task<IActionResult> Usuarios() => Ok(await auth.ListarAsync());

    [HttpPost("usuarios")]
    public Task<IActionResult> CrearUsuario([FromBody] CrearUsuarioRequest req) =>
        Ejecutar(async () => Ok(await auth.CrearAsync(req)));

    [HttpPut("usuarios/{id:guid}")]
    public Task<IActionResult> ActualizarUsuario(Guid id, [FromBody] ActualizarUsuarioRequest req) =>
        Ejecutar(async () => Ok(await auth.ActualizarAsync(id, req, IdActual())));

    [HttpPost("usuarios/{id:guid}/restablecer-contrasena")]
    public Task<IActionResult> RestablecerContrasena(Guid id, [FromBody] RestablecerContrasenaRequest req) =>
        Ejecutar(async () => Ok(await auth.RestablecerContrasenaAsync(id, req)));

    private Guid IdActual() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
    {
        try { return await accion(); }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }
}
