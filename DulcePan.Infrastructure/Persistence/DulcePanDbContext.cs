using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Infrastructure.Persistence;

public class DulcePanDbContext(DbContextOptions<DulcePanDbContext> options)
    : DbContext(options), IDulcePanDbContext
{
    public DbSet<Sucursal> Sucursales => Set<Sucursal>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<InventarioSucursal> InventariosSucursal => Set<InventarioSucursal>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<PagoCliente> PagosClientes => Set<PagoCliente>();
    public DbSet<TurnoCaja> TurnosCaja => Set<TurnoCaja>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> DetallesVenta => Set<DetalleVenta>();
    public DbSet<SyncRegistro> SyncRegistros => Set<SyncRegistro>();

    // Tienda web
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<DetallePedido> DetallesPedido => Set<DetallePedido>();
    public DbSet<ChatConversacion> ChatConversaciones => Set<ChatConversacion>();
    public DbSet<ChatMensaje> ChatMensajes => Set<ChatMensaje>();

    // Seguridad y administración de la tienda
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Configuracion> Configuraciones => Set<Configuracion>();
    public DbSet<Repartidor> Repartidores => Set<Repartidor>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---------- Tienda web ----------
        modelBuilder.Entity<Pedido>(e =>
        {
            e.HasIndex(p => p.Codigo).IsUnique();
            e.HasMany(p => p.Detalles).WithOne().HasForeignKey(d => d.PedidoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChatConversacion>(e =>
        {
            e.HasMany(c => c.Mensajes).WithOne().HasForeignKey(m => m.ChatConversacionId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- Seguridad y administración ----------
        modelBuilder.Entity<Usuario>().HasIndex(u => u.NombreUsuario).IsUnique();
        modelBuilder.Entity<Categoria>().HasIndex(c => c.Nombre).IsUnique();
        modelBuilder.Entity<Configuracion>().HasKey(c => c.Clave);

        var nacoId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var charlesId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var alcarrizosId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        modelBuilder.Entity<Sucursal>().HasData(
            new Sucursal { Id = nacoId, Codigo = "NAC", Nombre = "Naco", Direccion = "Av. Tiradentes, Ensanche Naco" },
            new Sucursal { Id = charlesId, Codigo = "CHA", Nombre = "Charles", Direccion = "Av. Charles de Gaulle, Santo Domingo Este" },
            new Sucursal { Id = alcarrizosId, Codigo = "ALC", Nombre = "Los Alcarrizos", Direccion = "Calle Duarte, Los Alcarrizos" }
        );

        var p1 = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");
        var p2 = Guid.Parse("aaaa2222-2222-2222-2222-222222222222");
        var p3 = Guid.Parse("aaaa3333-3333-3333-3333-333333333333");
        var p4 = Guid.Parse("aaaa4444-4444-4444-4444-444444444444");
        var p5 = Guid.Parse("aaaa5555-5555-5555-5555-555555555555");

        modelBuilder.Entity<Producto>().HasData(
            new Producto { Id = p1, Codigo = "PAN-001", Nombre = "Pan Sobao (Unidad)", Categoria = "Panadería", Precio = 25.00m, StockActual = 0 },
            new Producto { Id = p2, Codigo = "PAN-002", Nombre = "Pan de Agua (Funda 6u)", Categoria = "Panadería", Precio = 85.00m, StockActual = 0 },
            new Producto { Id = p3, Codigo = "REP-001", Nombre = "Bizcocho de Vainilla 1lb", Categoria = "Repostería", Precio = 650.00m, StockActual = 0 },
            new Producto { Id = p4, Codigo = "REP-002", Nombre = "Croissant de Mantequilla", Categoria = "Hojaldre", Precio = 95.00m, StockActual = 0 },
            new Producto { Id = p5, Codigo = "BEB-001", Nombre = "Jugo Natural Chinola 16oz", Categoria = "Bebidas", Precio = 75.00m, StockActual = 0 }
        );

        // Inventario inicial distribuido en las 3 sucursales
        var inventarios = new List<InventarioSucursal>();
        var sucursales = new[] { nacoId, charlesId, alcarrizosId };
        var productos = new[] { (p1, 100), (p2, 60), (p3, 15), (p4, 40), (p5, 30) };
        int counter = 1;

        foreach (var suc in sucursales)
        {
            foreach (var (prodId, qty) in productos)
            {
                inventarios.Add(new InventarioSucursal
                {
                    Id = Guid.Parse($"bbbb{counter:D4}-1111-1111-1111-111111111111"),
                    SucursalId = suc,
                    ProductoId = prodId,
                    Stock = qty
                });
                counter++;
            }
        }
        modelBuilder.Entity<InventarioSucursal>().HasData(inventarios);

        modelBuilder.Entity<Cliente>().HasData(
            new Cliente { Id = Guid.Parse("cccc1111-1111-1111-1111-111111111111"), Nombre = "Cafetería El Sol", Telefono = "809-555-0101", LimiteCredito = 15000m, SaldoPendiente = 2400m },
            new Cliente { Id = Guid.Parse("cccc2222-2222-2222-2222-222222222222"), Nombre = "Colmado La Esquina", Telefono = "809-555-0202", LimiteCredito = 10000m, SaldoPendiente = 500m }
        );
    }
}