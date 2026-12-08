using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Application.Interfaces;

public interface IDulcePanDbContext
{
    DbSet<Sucursal> Sucursales { get; }
    DbSet<Producto> Productos { get; }
    DbSet<InventarioSucursal> InventariosSucursal { get; }
    DbSet<Cliente> Clientes { get; }
    DbSet<PagoCliente> PagosClientes { get; }
    DbSet<TurnoCaja> TurnosCaja { get; }
    DbSet<Venta> Ventas { get; }
    DbSet<DetalleVenta> DetallesVenta { get; }
    DbSet<SyncRegistro> SyncRegistros { get; }

    // Tienda web
    DbSet<Pedido> Pedidos { get; }
    DbSet<DetallePedido> DetallesPedido { get; }
    DbSet<ChatConversacion> ChatConversaciones { get; }
    DbSet<ChatMensaje> ChatMensajes { get; }

    // Seguridad y administración de la tienda
    DbSet<Usuario> Usuarios { get; }
    DbSet<Categoria> Categorias { get; }
    DbSet<Configuracion> Configuraciones { get; }
    DbSet<Repartidor> Repartidores { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
