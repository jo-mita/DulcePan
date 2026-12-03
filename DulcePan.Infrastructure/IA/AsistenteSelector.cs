using DulcePan.Application;
using DulcePan.Application.Interfaces;
using DulcePan.Application.Services;
using DulcePan.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace DulcePan.Infrastructure.IA;

/// <summary>
/// Decide qué asistente contesta: Claude si hay clave configurada; si no hay clave
/// o la IA falla (sin internet, clave inválida...), contesta el asistente básico.
/// </summary>
public class AsistenteSelector(
    AsistenteIAOptions opciones,
    AsistenteClaude claude,
    AsistenteReglas reglas,
    ILogger<AsistenteSelector> logger) : IAsistenteVirtual
{
    public string Nombre => TieneIA ? "Asistente con IA (Claude)" : reglas.Nombre;

    private bool TieneIA => !string.IsNullOrWhiteSpace(opciones.ApiKey);

    public async Task<RespuestaAsistente> ResponderAsync(
        IReadOnlyList<ChatMensaje> historial, ContextoTienda contexto, CancellationToken ct = default)
    {
        if (!TieneIA)
            return await reglas.ResponderAsync(historial, contexto, ct);

        try
        {
            return await claude.ResponderAsync(historial, contexto, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "El asistente con IA falló; respondiendo con el asistente básico.");
            return await reglas.ResponderAsync(historial, contexto, ct);
        }
    }
}
