using DulcePan.Application.DTOs;
using DulcePan.Domain.Entities;

namespace DulcePan.Application.Interfaces;

/// <summary>
/// Asistente que responde en el chat de la tienda.
/// </summary>
public interface IAsistenteVirtual
{
    string Nombre { get; }

    Task<RespuestaAsistente> ResponderAsync(
        IReadOnlyList<ChatMensaje> historial,
        ContextoTienda contexto,
        CancellationToken ct = default);
}

/// <param name="Texto">Lo que el asistente le contesta al cliente.</param>
/// <param name="SolicitaRepresentante">True si hay que pasar la conversación a un empleado.</param>
/// <param name="Acciones">Productos que el asistente pide agregar al carrito del cliente.</param>
public record RespuestaAsistente(string Texto, bool SolicitaRepresentante, List<AccionCarritoDto> Acciones);

/// <summary>Información real de la tienda que el asistente usa para responder.</summary>
public record ContextoTienda(
    NegocioInfoDto Negocio,
    List<SucursalTiendaDto> Sucursales,
    List<ProductoTiendaDto> Productos,
    Func<string, Task<PedidoDto?>> BuscarPedido,
    List<FaqDto>? Faq = null);
