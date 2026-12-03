using System.Security.Claims;
using DulcePan.Application.DTOs;
using DulcePan.Application.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DulcePan.API.Controllers;

/// <summary>Inicio y cierre de sesión del sistema interno. La sesión viaja en una cookie protegida (HttpOnly).</summary>
[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        try
        {
            var usuario = await auth.LoginAsync(req);
            await IniciarSesionAsync(usuario);
            return Ok(AuthService.MapearSesion(usuario));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { mensaje = "Sesión cerrada." });
    }

    [HttpGet("yo")]
    [Authorize]
    public async Task<IActionResult> Yo()
    {
        var usuario = await auth.ValidarSesionAsync(IdActual(), User.FindFirstValue("sello"));
        return usuario is null ? Unauthorized(new { error = "Tu sesión terminó." }) : Ok(AuthService.MapearSesion(usuario));
    }

    [HttpPost("cambiar-contrasena")]
    [Authorize]
    public async Task<IActionResult> CambiarContrasena([FromBody] CambiarContrasenaRequest req)
    {
        try
        {
            var usuario = await auth.CambiarContrasenaAsync(IdActual(), req);
            await IniciarSesionAsync(usuario); // sesión nueva con el sello nuevo
            return Ok(AuthService.MapearSesion(usuario));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private Guid IdActual() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    private Task IniciarSesionAsync(Domain.Entities.Usuario usuario)
    {
        var identidad = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.NombreUsuario),
            new Claim(ClaimTypes.Role, usuario.Rol),
            new Claim("nombre", usuario.NombreCompleto),
            new Claim("sello", usuario.SelloSeguridad)
        ], CookieAuthenticationDefaults.AuthenticationScheme);

        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad),
            new AuthenticationProperties { IsPersistent = false });
    }
}
