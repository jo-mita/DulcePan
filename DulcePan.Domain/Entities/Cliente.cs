namespace DulcePan.Domain.Entities;

public class Cliente
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nombre { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public decimal LimiteCredito { get; set; }
    public decimal SaldoPendiente { get; set; } // Cuentas por cobrar
}