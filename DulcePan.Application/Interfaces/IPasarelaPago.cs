namespace DulcePan.Application.Interfaces;

/// <summary>
/// Conexión con la procesadora de pagos (AZUL, CardNet, etc.).
/// DulcePan nunca recibe ni guarda datos de tarjeta: el cliente los escribe en la página
/// de la procesadora y aquí solo llega el resultado (aprobado o no) y una referencia.
/// Hoy se usa <c>PasarelaSimulada</c>; para cobrar de verdad se crea otra clase que
/// implemente esta interfaz con la API de la procesadora.
/// </summary>
public interface IPasarelaPago
{
    string Nombre { get; }
    bool EsSimulada { get; }

    Task<ResultadoPago> ProcesarAsync(SolicitudPago solicitud, CancellationToken ct = default);
}

public record SolicitudPago(string CodigoPedido, decimal Monto, string Moneda, bool SimularAprobado);

public record ResultadoPago(bool Aprobado, string Referencia, string Mensaje);
