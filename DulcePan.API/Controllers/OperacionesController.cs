using Microsoft.AspNetCore.Authorization;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class OperacionesController(IDulcePanDbContext db) : ControllerBase
{
    // 1. INVENTARIO POR SUCURSAL Y TRANSFERENCIAS (HU 5 y HU 6)
    [HttpGet("inventario")]
    public async Task<IActionResult> GetInventarioConsolidado()
    {
        // Se ordena en SQL y luego se proyecta en memoria porque PrecioFinal (precio con descuento)
        // se calcula en C#, no en SQL. Sin límite: la pantalla de inventario necesita todos los
        // productos de las 3 sucursales (82 productos x 3 = 246 filas).
        var filas = await db.InventariosSucursal
            .Include(i => i.Sucursal)
            .Include(i => i.Producto)
            .OrderBy(i => i.Producto!.Nombre)
            .ThenBy(i => i.Sucursal!.Nombre)
            .ToListAsync();

        var data = filas
            .Select(i => new
            {
                i.Id,
                i.SucursalId,
                SucursalNombre = i.Sucursal!.Nombre,
                i.ProductoId,
                ProductoCodigo = i.Producto!.Codigo,
                ProductoNombre = i.Producto.Nombre,
                Categoria = i.Producto.Categoria,
                ImagenUrl = i.Producto.ImagenUrl,
                Precio = i.Producto.PrecioFinal,            // lo que se cobra (ya con descuento)
                PrecioOriginal = i.Producto.Precio,
                DescuentoPorcentaje = i.Producto.DescuentoPorcentaje,
                i.Stock
            })
            .OrderBy(x => x.ProductoNombre)
            .ThenBy(x => x.SucursalNombre)
            .ToList();

        return Ok(data);
    }

    [HttpPost("inventario/transferir")]
    public async Task<IActionResult> TransferirInventario([FromBody] TransferenciaInventarioRequest req)
    {
        if (req.SucursalOrigenId == req.SucursalDestinoId)
            return BadRequest(new { error = "La sucursal origen y destino deben ser diferentes." });

        if (req.Cantidad <= 0)
            return BadRequest(new { error = "La cantidad a transferir debe ser mayor a 0." });

        var origen = await db.InventariosSucursal
            .FirstOrDefaultAsync(i => i.SucursalId == req.SucursalOrigenId && i.ProductoId == req.ProductoId);

        if (origen == null || origen.Stock < req.Cantidad)
            return BadRequest(new { error = "Stock insuficiente en la sucursal de origen." });

        var destino = await db.InventariosSucursal
            .FirstOrDefaultAsync(i => i.SucursalId == req.SucursalDestinoId && i.ProductoId == req.ProductoId);

        origen.Stock -= req.Cantidad;
        origen.UpdatedAtUtc = DateTime.UtcNow;

        if (destino == null)
        {
            db.InventariosSucursal.Add(new InventarioSucursal
            {
                SucursalId = req.SucursalDestinoId,
                ProductoId = req.ProductoId,
                Stock = req.Cantidad
            });
        }
        else
        {
            destino.Stock += req.Cantidad;
            destino.UpdatedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        return Ok(new { mensaje = "Transferencia de inventario realizada correctamente." });
    }

    // 2. CONTROL DE CAJA Y CUADRES (HU 2 y Req 6)
    [HttpGet("caja/turnos")]
    public async Task<IActionResult> GetTurnosCaja()
    {
        var turnos = await db.TurnosCaja
            .Include(t => t.Sucursal)
            .OrderByDescending(t => t.AperturaUtc)
            .Select(t => new
            {
                t.Id,
                t.SucursalId,
                SucursalNombre = t.Sucursal!.Nombre,
                t.CajeroNombre,
                t.AperturaUtc,
                t.CierreUtc,
                t.MontoInicial,
                t.VentasEfectivoSistema,
                t.VentasTarjetaSistema,
                t.VentasCreditoSistema,
                EfectivoEsperado = t.MontoInicial + t.VentasEfectivoSistema,
                t.EfectivoContadoCierre,
                t.Diferencia,
                t.Abierta
            })
            .ToListAsync();

        return Ok(turnos);
    }

    [HttpPost("caja/abrir")]
    public async Task<IActionResult> AbrirCaja([FromBody] AbrirCajaRequest req)
    {
        var yaAbierta = await db.TurnosCaja.AnyAsync(t => t.SucursalId == req.SucursalId && t.Abierta);
        if (yaAbierta)
            return BadRequest(new { error = "Ya existe una caja abierta en esta sucursal." });

        var turno = new TurnoCaja
        {
            SucursalId = req.SucursalId,
            CajeroNombre = string.IsNullOrWhiteSpace(req.CajeroNombre) ? "Mariela" : req.CajeroNombre,
            MontoInicial = req.MontoInicial,
            Abierta = true
        };

        db.TurnosCaja.Add(turno);
        await db.SaveChangesAsync();
        return Ok(new { mensaje = "Caja abierta exitosamente.", turno });
    }

    [HttpPost("caja/cerrar")]
    public async Task<IActionResult> CerrarCaja([FromBody] CerrarCajaRequest req)
    {
        var turno = await db.TurnosCaja.FindAsync(req.TurnoCajaId);
        if (turno == null || !turno.Abierta)
            return BadRequest(new { error = "Turno de caja no encontrado o ya cerrado." });

        decimal esperado = turno.MontoInicial + turno.VentasEfectivoSistema;
        turno.EfectivoContadoCierre = req.EfectivoContado;
        turno.Diferencia = req.EfectivoContado - esperado;
        turno.CierreUtc = DateTime.UtcNow;
        turno.Abierta = false;

        await db.SaveChangesAsync();
        return Ok(new
        {
            mensaje = turno.Diferencia == 0
                ? "Caja cerrada sin diferencias."
                : $"Caja cerrada con diferencia de RD$ {turno.Diferencia:N2}.",
            diferencia = turno.Diferencia
        });
    }

    // 3. REPORTES DIARIOS POR SUCURSAL Y CONSOLIDADOS (HU 3 y Req 2)
    [HttpGet("reportes/diario")]
    public async Task<IActionResult> GetReporteDiario()
    {
        // República Dominicana es UTC-4 todo el año (no cambia la hora). El "día" del reporte
        // es el día local, para que las ventas después de las 8:00 p.m. no caigan en el día siguiente.
        var offsetRd = TimeSpan.FromHours(-4);
        var hoy = DateTime.UtcNow.Add(offsetRd).Date;          // fecha local
        var inicioUtc = hoy - offsetRd;                         // 12:00 a.m. local en UTC
        var finUtc = inicioUtc.AddDays(1);
        var ventasHoy = await db.Ventas
            .Include(v => v.Sucursal)
            .Where(v => v.FechaUtc >= inicioUtc && v.FechaUtc < finUtc)
            .ToListAsync();

        var sucursales = await db.Sucursales.ToListAsync();

        var porSucursal = sucursales.Select(s =>
        {
            var vSuc = ventasHoy.Where(v => v.SucursalId == s.Id).ToList();
            return new
            {
                Sucursal = s.Nombre,
                CantidadVentas = vSuc.Count,
                Efectivo = vSuc.Where(v => v.MetodoPago == "Efectivo").Sum(v => v.Total),
                Tarjeta = vSuc.Where(v => v.MetodoPago == "Tarjeta").Sum(v => v.Total),
                ApplePay = vSuc.Where(v => v.MetodoPago == "ApplePay").Sum(v => v.Total),
                Credito = vSuc.Where(v => v.MetodoPago == "Credito").Sum(v => v.Total),
                Transferencia = vSuc.Where(v => v.MetodoPago == "Transferencia").Sum(v => v.Total),
                Online = vSuc.Where(v => v.MetodoPago == "Online").Sum(v => v.Total),
                Total = vSuc.Sum(v => v.Total)
            };
        }).ToList();

        return Ok(new
        {
            fecha = hoy.ToString("yyyy-MM-dd"),
            consolidado = new
            {
                totalGeneral = ventasHoy.Sum(v => v.Total),
                totalEfectivo = ventasHoy.Where(v => v.MetodoPago == "Efectivo").Sum(v => v.Total),
                totalTarjeta = ventasHoy.Where(v => v.MetodoPago == "Tarjeta").Sum(v => v.Total),
                totalApplePay = ventasHoy.Where(v => v.MetodoPago == "ApplePay").Sum(v => v.Total),
                totalCredito = ventasHoy.Where(v => v.MetodoPago == "Credito").Sum(v => v.Total),
                totalTransferencia = ventasHoy.Where(v => v.MetodoPago == "Transferencia").Sum(v => v.Total),
                totalOnline = ventasHoy.Where(v => v.MetodoPago == "Online").Sum(v => v.Total),
                cantidadFacturas = ventasHoy.Count
            },
            porSucursal
        });
    }

    // 4. ABONOS / PAGOS A CUENTAS POR COBRAR (HU 4 y Req 3)
    /// <summary>Historial de abonos (RF-14): fecha, cliente, monto, método y nota. Por sucursal si se indica.</summary>
    [HttpGet("clientes/abonos")]
    public async Task<IActionResult> GetAbonos([FromQuery] Guid? sucursalId, [FromQuery] Guid? clienteId)
    {
        var q = db.PagosClientes.Include(p => p.Cliente).AsQueryable();
        if (sucursalId.HasValue) q = q.Where(p => p.SucursalId == sucursalId.Value);
        if (clienteId.HasValue) q = q.Where(p => p.ClienteId == clienteId.Value);
        var abonos = await q.OrderByDescending(p => p.FechaUtc).Take(100).ToListAsync();
        return Ok(abonos.Select(p => new
        {
            p.Id,
            p.ClienteId,
            ClienteNombre = p.Cliente?.Nombre ?? "",
            p.SucursalId,
            p.Monto,
            p.MetodoPago,
            p.Nota,
            FechaUtc = DateTime.SpecifyKind(p.FechaUtc, DateTimeKind.Utc)
        }));
    }

    [HttpPost("clientes/abonar")]
    public async Task<IActionResult> RegistrarAbono([FromBody] RegistrarAbonoRequest req)
    {
        if (req.Monto <= 0)
            return BadRequest(new { error = "El monto del abono debe ser mayor a 0." });
        var metodo = string.IsNullOrWhiteSpace(req.MetodoPago) ? "Efectivo" : req.MetodoPago.Trim();
        if (metodo is not ("Efectivo" or "Transferencia"))
            return BadRequest(new { error = "El abono se paga en Efectivo o por Transferencia." });
        var nota = (req.Nota ?? string.Empty).Trim();
        if (nota.Length > 200) nota = nota[..200];

        var cliente = await db.Clientes.FindAsync(req.ClienteId);
        if (cliente == null)
            return BadRequest(new { error = "Cliente no encontrado." });

        if (req.Monto > cliente.SaldoPendiente)
            return BadRequest(new { error = $"El abono excede la deuda actual (RD$ {cliente.SaldoPendiente:N2})." });

        cliente.SaldoPendiente -= req.Monto;

        db.PagosClientes.Add(new PagoCliente
        {
            ClienteId = cliente.Id,
            SucursalId = req.SucursalId,
            Monto = req.Monto,
            MetodoPago = metodo,
            Nota = nota
        });

        await db.SaveChangesAsync();
        return Ok(new { mensaje = $"Abono de RD$ {req.Monto:N2} aplicado a {cliente.Nombre}." });
    }
}