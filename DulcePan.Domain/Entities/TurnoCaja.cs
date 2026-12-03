namespace DulcePan.Domain.Entities;

public class TurnoCaja
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }
    public string CajeroNombre { get; set; } = "Mariela";
    public DateTime AperturaUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CierreUtc { get; set; }
    public decimal MontoInicial { get; set; }
    public decimal VentasEfectivoSistema { get; set; }
    public decimal VentasTarjetaSistema { get; set; }
    public decimal VentasCreditoSistema { get; set; }
    public decimal EfectivoContadoCierre { get; set; }
    public decimal Diferencia { get; set; } // Negativo = faltante, Positivo = sobrante
    public bool Abierta { get; set; } = true;
}