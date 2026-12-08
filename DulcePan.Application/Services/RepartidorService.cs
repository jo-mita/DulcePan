using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Application.Services;

/// <summary>Motorizados para los pedidos a domicilio (RF-16).</summary>
public class RepartidorService(IDulcePanDbContext db)
{
    public async Task<List<RepartidorDto>> ListarAsync()
    {
        var repartidores = await db.Repartidores.ToListAsync();
        var enCamino = await db.Pedidos
            .Where(p => p.Estado == EstadosPedido.EnCamino && p.RepartidorId != null)
            .Select(p => new { p.RepartidorId, p.Codigo })
            .ToListAsync();

        return repartidores
            .OrderByDescending(r => r.Activo).ThenBy(r => r.Nombre)
            .Select(r =>
            {
                var pedido = enCamino.FirstOrDefault(p => p.RepartidorId == r.Id)?.Codigo;
                return new RepartidorDto(r.Id, r.Nombre, r.Telefono, r.Activo, r.Activo && pedido is null, pedido);
            })
            .ToList();
    }

    public async Task<RepartidorDto> CrearAsync(GuardarRepartidorRequest req)
    {
        var r = new Repartidor();
        Aplicar(r, req);
        if (await db.Repartidores.AnyAsync(x => x.Nombre == r.Nombre))
            throw new InvalidOperationException("Ya hay un repartidor con ese nombre.");
        db.Repartidores.Add(r);
        await db.SaveChangesAsync();
        return (await ListarAsync()).First(x => x.Id == r.Id);
    }

    public async Task<RepartidorDto> ActualizarAsync(Guid id, GuardarRepartidorRequest req)
    {
        var r = await db.Repartidores.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Repartidor no encontrado.");
        if (!req.Activo && await db.Pedidos.AnyAsync(p => p.RepartidorId == id && p.Estado == EstadosPedido.EnCamino))
            throw new InvalidOperationException("No puedes desactivarlo mientras tiene un pedido en camino.");
        var nombre = (req.Nombre ?? string.Empty).Trim();
        if (await db.Repartidores.AnyAsync(x => x.Id != id && x.Nombre == nombre))
            throw new InvalidOperationException("Ya hay un repartidor con ese nombre.");
        Aplicar(r, req);
        await db.SaveChangesAsync();
        return (await ListarAsync()).First(x => x.Id == r.Id);
    }

    private static void Aplicar(Repartidor r, GuardarRepartidorRequest req)
    {
        var nombre = (req.Nombre ?? string.Empty).Trim();
        if (nombre.Length < 2 || nombre.Length > 60)
            throw new InvalidOperationException("Escribe el nombre del repartidor (entre 2 y 60 letras).");
        var telefono = (req.Telefono ?? string.Empty).Trim();
        if (telefono.Length > 20) throw new InvalidOperationException("El teléfono es muy largo.");
        r.Nombre = nombre;
        r.Telefono = telefono;
        r.Activo = req.Activo;
    }
}
