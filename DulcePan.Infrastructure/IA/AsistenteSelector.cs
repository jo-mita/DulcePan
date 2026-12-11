using DulcePan.Application;
using DulcePan.Application.Interfaces;
using DulcePan.Application.Services;
using DulcePan.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace DulcePan.Infrastructure.IA;

/// <summary>
/// Decide qué asistente contesta: Claude si hay clave configurada; si no, Ollama local
/// si está activo; y si alguno falla (sin internet, Ollama apagado...), contesta el asistente por reglas.
/// </summary>
public class AsistenteSelector(
    AsistenteIAOptions opciones,
    AsistenteClaude claude,
    AsistenteOllama ollama,
    AsistenteReglas reglas,
    ILogger<AsistenteSelector> logger) : IAsistenteVirtual
{
    public string Nombre =>
        TieneClaude ? "Asistente con IA (Claude)"
        : TieneOllama ? $"Asistente con IA (Ollama: {opciones.OllamaModelo})"
        : reglas.Nombre;

    private bool TieneClaude => !string.IsNullOrWhiteSpace(opciones.ApiKey);
    private bool TieneOllama => opciones.OllamaActivo && !string.IsNullOrWhiteSpace(opciones.OllamaModelo);

    public async Task<RespuestaAsistente> ResponderAsync(
        IReadOnlyList<ChatMensaje> historial, ContextoTienda contexto, CancellationToken ct = default)
    {
        if (TieneClaude)
        {
            try
            {
                return await claude.ResponderAsync(historial, contexto, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "El asistente con Claude falló; intentando respaldo.");
            }
        }

        if (TieneOllama)
        {
            try
            {
                return await ollama.ResponderAsync(historial, contexto, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "El asistente con Ollama ({Modelo}) falló o no está activo; respondiendo con el asistente por reglas.", opciones.OllamaModelo);
            }
        }

        return await reglas.ResponderAsync(historial, contexto, ct);
    }
}
