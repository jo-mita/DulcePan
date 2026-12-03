using System.Security.Cryptography;
using DulcePan.Application.Interfaces;

namespace DulcePan.Infrastructure.Pagos;

/// <summary>
/// Pasarela de PRUEBA. No cobra nada ni recibe datos de tarjeta: el cliente solo elige
/// "aprobar" o "rechazar" para probar el flujo completo.
///
/// Para cobrar de verdad: afiliar el negocio con AZUL o CardNet, crear una clase
/// (por ejemplo PasarelaAzul) que implemente IPasarelaPago usando su página de pago
/// y cambiar el registro en Program.cs. El resto del sistema no cambia.
/// </summary>
public class PasarelaSimulada : IPasarelaPago
{
    public string Nombre => "Pago seguro DulcePan (modo de prueba)";
    public bool EsSimulada => true;

    public async Task<ResultadoPago> ProcesarAsync(SolicitudPago solicitud, CancellationToken ct = default)
    {
        await Task.Delay(900, ct); // simula el tiempo de respuesta del banco

        var referencia = "SIM-" + RandomNumberGenerator.GetInt32(10_000_000, 99_999_999);

        return solicitud.SimularAprobado
            ? new ResultadoPago(true, referencia, "Pago aprobado.")
            : new ResultadoPago(false, referencia, "El banco rechazó la tarjeta. Prueba con otra tarjeta o paga al retirar.");
    }
}
