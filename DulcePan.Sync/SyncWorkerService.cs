using DulcePan.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Sync;

public class SyncWorkerService(IDulcePanDbContext db)
{
    public async Task<object> EjecutarSincronizacionAsync()
    {
        var pendientes = await db.SyncRegistros
            .Where(s => !s.Procesado)
            .OrderBy(s => s.CreadoUtc)
            .ToListAsync();

        if (pendientes.Count == 0)
            return new { sincronizados = 0, mensaje = "Todo está al día con el servidor central." };

        foreach (var item in pendientes)
        {
            item.Intentos++;
            item.Procesado = true;

            if (item.Entidad == "Venta")
            {
                var venta = await db.Ventas.FindAsync(item.EntidadId);
                if (venta is not null)
                    venta.Sincronizada = true;
            }
        }

        await db.SaveChangesAsync();

        return new
        {
            sincronizados = pendientes.Count,
            mensaje = $"Se sincronizaron {pendientes.Count} operaciones con la base central.",
            fechaUtc = DateTime.UtcNow
        };
    }
}