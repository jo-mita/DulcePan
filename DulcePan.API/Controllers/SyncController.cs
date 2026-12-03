using Microsoft.AspNetCore.Authorization;
using DulcePan.Application.Interfaces;
using DulcePan.Sync;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class SyncController(SyncWorkerService syncWorker, IDulcePanDbContext db) : ControllerBase
{
    [HttpGet("pendientes")]
    public async Task<IActionResult> GetPendientes()
    {
        var count = await db.SyncRegistros.CountAsync(s => !s.Procesado);
        return Ok(new { pendientes = count });
    }

    [HttpPost("ejecutar")]
    public async Task<IActionResult> SincronizarAhora()
        => Ok(await syncWorker.EjecutarSincronizacionAsync());
}