using DulcePan.Application.Services;

namespace DulcePan.API;

/// <summary>
/// Borra automáticamente las conversaciones del chat que lleven más de 24 horas sin actividad.
/// </summary>
public class LimpiezaChatService(
    IServiceScopeFactory scopes,
    ILogger<LimpiezaChatService> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await LimpiarAsync(stoppingToken);

        using var timer = new PeriodicTimer(Intervalo);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await LimpiarAsync(stoppingToken);
    }

    private async Task LimpiarAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var chat = scope.ServiceProvider.GetRequiredService<ChatService>();
            var borradas = await chat.PurgarExpiradasAsync(ct);
            if (borradas > 0)
                logger.LogInformation("Limpieza automática del chat: se eliminaron {Cantidad} conversación(es) de más de 24 h.", borradas);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo completar la limpieza automática del chat.");
        }
    }
}
