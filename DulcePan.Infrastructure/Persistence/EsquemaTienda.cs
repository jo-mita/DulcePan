using Microsoft.EntityFrameworkCore;

namespace DulcePan.Infrastructure.Persistence;

/// <summary>
/// EnsureCreated() solo crea la base de datos si no existe. Como la base de cada sucursal ya
/// existe (con sus ventas), aquí se crean las tablas nuevas de la tienda web si todavía no están,
/// sin tocar ni borrar los datos que ya hay.
/// </summary>
public static class EsquemaTienda
{
    private const string Sql = """
        CREATE TABLE IF NOT EXISTS "Pedidos" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_Pedidos" PRIMARY KEY,
            "Codigo" TEXT NOT NULL,
            "SucursalId" TEXT NOT NULL,
            "ClienteNombre" TEXT NOT NULL,
            "ClienteTelefono" TEXT NOT NULL,
            "Nota" TEXT NOT NULL,
            "FormaPago" TEXT NOT NULL,
            "EstadoPago" TEXT NOT NULL,
            "ReferenciaPago" TEXT NULL,
            "Estado" TEXT NOT NULL,
            "Total" TEXT NOT NULL,
            "CreadoUtc" TEXT NOT NULL,
            "ActualizadoUtc" TEXT NOT NULL,
            "VentaId" TEXT NULL,
            "NumeroFactura" TEXT NULL,
            CONSTRAINT "FK_Pedidos_Sucursales_SucursalId" FOREIGN KEY ("SucursalId") REFERENCES "Sucursales" ("Id") ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Pedidos_Codigo" ON "Pedidos" ("Codigo");
        CREATE INDEX IF NOT EXISTS "IX_Pedidos_SucursalId" ON "Pedidos" ("SucursalId");

        CREATE TABLE IF NOT EXISTS "DetallesPedido" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_DetallesPedido" PRIMARY KEY,
            "PedidoId" TEXT NOT NULL,
            "ProductoId" TEXT NOT NULL,
            "NombreProducto" TEXT NOT NULL,
            "Cantidad" INTEGER NOT NULL,
            "PrecioUnitario" TEXT NOT NULL,
            CONSTRAINT "FK_DetallesPedido_Pedidos_PedidoId" FOREIGN KEY ("PedidoId") REFERENCES "Pedidos" ("Id") ON DELETE CASCADE,
            CONSTRAINT "FK_DetallesPedido_Productos_ProductoId" FOREIGN KEY ("ProductoId") REFERENCES "Productos" ("Id") ON DELETE CASCADE
        );
        CREATE INDEX IF NOT EXISTS "IX_DetallesPedido_PedidoId" ON "DetallesPedido" ("PedidoId");
        CREATE INDEX IF NOT EXISTS "IX_DetallesPedido_ProductoId" ON "DetallesPedido" ("ProductoId");

        CREATE TABLE IF NOT EXISTS "ChatConversaciones" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_ChatConversaciones" PRIMARY KEY,
            "ClienteNombre" TEXT NOT NULL,
            "Estado" TEXT NOT NULL,
            "RepresentanteNombre" TEXT NULL,
            "CreadaUtc" TEXT NOT NULL,
            "UltimoMensajeUtc" TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS "ChatMensajes" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_ChatMensajes" PRIMARY KEY,
            "ChatConversacionId" TEXT NOT NULL,
            "Autor" TEXT NOT NULL,
            "Texto" TEXT NOT NULL,
            "FechaUtc" TEXT NOT NULL,
            CONSTRAINT "FK_ChatMensajes_ChatConversaciones_ChatConversacionId" FOREIGN KEY ("ChatConversacionId") REFERENCES "ChatConversaciones" ("Id") ON DELETE CASCADE
        );
        CREATE INDEX IF NOT EXISTS "IX_ChatMensajes_ChatConversacionId" ON "ChatMensajes" ("ChatConversacionId");

        CREATE TABLE IF NOT EXISTS "Usuarios" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_Usuarios" PRIMARY KEY,
            "NombreCompleto" TEXT NOT NULL,
            "NombreUsuario" TEXT NOT NULL,
            "ContrasenaHash" TEXT NOT NULL,
            "Rol" TEXT NOT NULL,
            "Activo" INTEGER NOT NULL,
            "DebeCambiarContrasena" INTEGER NOT NULL,
            "IntentosFallidos" INTEGER NOT NULL,
            "BloqueadoHastaUtc" TEXT NULL,
            "SelloSeguridad" TEXT NOT NULL,
            "UltimoAccesoUtc" TEXT NULL,
            "CreadoUtc" TEXT NOT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Usuarios_NombreUsuario" ON "Usuarios" ("NombreUsuario");

        CREATE TABLE IF NOT EXISTS "Categorias" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_Categorias" PRIMARY KEY,
            "Nombre" TEXT NOT NULL,
            "Icono" TEXT NOT NULL,
            "Orden" INTEGER NOT NULL,
            "Activa" INTEGER NOT NULL,
            "CreadaUtc" TEXT NOT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Categorias_Nombre" ON "Categorias" ("Nombre");

        CREATE TABLE IF NOT EXISTS "Repartidores" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_Repartidores" PRIMARY KEY,
            "Nombre" TEXT NOT NULL,
            "Telefono" TEXT NOT NULL,
            "Activo" INTEGER NOT NULL,
            "CreadoUtc" TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS "Configuraciones" (
            "Clave" TEXT NOT NULL CONSTRAINT "PK_Configuraciones" PRIMARY KEY,
            "Valor" TEXT NOT NULL,
            "ActualizadoUtc" TEXT NOT NULL
        );
        """;

    // Columnas nuevas (SQLite no tiene "ADD COLUMN IF NOT EXISTS", por eso se revisa antes)
    private static readonly (string Tabla, string Columna, string Definicion)[] ColumnasNuevas =
    [
        ("Productos", "Descripcion", "TEXT NOT NULL DEFAULT ''"),
        ("Productos", "ImagenUrl", "TEXT NULL"),
        ("Productos", "VisibleEnTienda", "INTEGER NOT NULL DEFAULT 1"),
        // Descuentos y cobro con tarjeta / Apple Pay (de la app de escritorio)
        ("Productos", "DescuentoPorcentaje", "TEXT NOT NULL DEFAULT '0'"),
        ("DetallesVenta", "PrecioOriginal", "TEXT NOT NULL DEFAULT '0'"),
        ("DetallesVenta", "DescuentoPorcentaje", "TEXT NOT NULL DEFAULT '0'"),
        ("Ventas", "UltimosDigitos", "TEXT NULL"),
        ("Ventas", "ReferenciaPago", "TEXT NULL"),
        // Delivery en pedidos de la tienda web
        ("Pedidos", "TipoEntrega", "TEXT NOT NULL DEFAULT 'Retiro'"),
        ("Pedidos", "DireccionEntrega", "TEXT NOT NULL DEFAULT ''"),
        ("Pedidos", "ReferenciaEntrega", "TEXT NOT NULL DEFAULT ''"),
        ("Pedidos", "CostoEnvio", "TEXT NOT NULL DEFAULT '0'"),
        // Repartidor, hora de entrega y origen del pedido (web o tomado en el POS)
        ("Pedidos", "RepartidorId", "TEXT NULL"),
        ("Pedidos", "RepartidorNombre", "TEXT NULL"),
        ("Pedidos", "EntregadoUtc", "TEXT NULL"),
        ("Pedidos", "Origen", "TEXT NOT NULL DEFAULT 'Web'")
    ];

    public static void Asegurar(DulcePanDbContext db)
    {
        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw(Sql);

        var existentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var conexion = db.Database.GetDbConnection();
        var abiertaAqui = conexion.State != System.Data.ConnectionState.Open;
        if (abiertaAqui) conexion.Open();
        try
        {
            foreach (var tabla in ColumnasNuevas.Select(c => c.Tabla).Distinct())
            {
                using var cmd = conexion.CreateCommand();
                cmd.CommandText = $"PRAGMA table_info(\"{tabla}\");";
                using var lector = cmd.ExecuteReader();
                while (lector.Read()) existentes.Add($"{tabla}.{lector.GetString(1)}");
            }
        }
        finally
        {
            if (abiertaAqui) conexion.Close();
        }

        foreach (var (tabla, columna, definicion) in ColumnasNuevas)
        {
            if (!existentes.Contains($"{tabla}.{columna}"))
                db.Database.ExecuteSqlRaw($"ALTER TABLE \"{tabla}\" ADD COLUMN \"{columna}\" {definicion};");
        }
    }
}
