using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Application.Services;

/// <summary>
/// Chat de la tienda web. El asistente virtual contesta mientras la conversación está en modo "Bot".
/// Si el cliente pide una persona (o el asistente lo decide), pasa a "EsperandoRepresentante"
/// y desde el POS un empleado la toma y responde.
/// </summary>
public class ChatService(
    IDulcePanDbContext db,
    IAsistenteVirtual asistente,
    CatalogoTiendaService catalogo,
    PedidoService pedidos,
    ConfiguracionService configuracion)
{
    private const int MaxLargoMensaje = 1000;
    private const int MensajesDeHistorial = 20;
    private static readonly TimeSpan RetencionChat = TimeSpan.FromHours(24);
    private static readonly SemaphoreSlim LimpiezaLock = new(1, 1);
    private static DateTime _ultimaLimpiezaUtc = DateTime.MinValue;

    // ---------------- Cliente (tienda web) ----------------

    public async Task<ChatRespuestaDto> EnviarMensajeClienteAsync(ChatEnviarRequest req)
    {
        await PurgarSiTocaAsync();
        var texto = (req.Mensaje ?? string.Empty).Trim();
        if (texto.Length == 0)
            throw new InvalidOperationException("Escribe un mensaje.");
        if (texto.Length > MaxLargoMensaje)
            texto = texto[..MaxLargoMensaje];

        ChatConversacion? conv = null;
        if (req.ConversacionId.HasValue)
            conv = await db.ChatConversaciones.FirstOrDefaultAsync(c => c.Id == req.ConversacionId.Value);

        var nuevos = new List<ChatMensaje>();
        var ahora = DateTime.UtcNow;

        if (conv is null)
        {
            var nombre = (req.ClienteNombre ?? string.Empty).Trim();
            conv = new ChatConversacion
            {
                ClienteNombre = string.IsNullOrWhiteSpace(nombre) ? "Cliente" : (nombre.Length > 60 ? nombre[..60] : nombre),
                Estado = EstadosChat.Bot
            };
            db.ChatConversaciones.Add(conv);
        }
        else if (conv.Estado == EstadosChat.Cerrada)
        {
            // Si escribe de nuevo en una conversación cerrada, vuelve a atenderle el asistente
            conv.Estado = EstadosChat.Bot;
            conv.RepresentanteNombre = null;
        }

        var mensajeCliente = NuevoMensaje(conv, AutoresChat.Cliente, texto, ahora);
        nuevos.Add(mensajeCliente);

        var acciones = new List<AccionCarritoDto>();

        if (conv.Estado == EstadosChat.Bot)
        {
            var historial = await db.ChatMensajes
                .Where(m => m.ChatConversacionId == conv.Id)
                .OrderByDescending(m => m.FechaUtc)
                .Take(MensajesDeHistorial)
                .ToListAsync();
            historial.Reverse();
            historial.Add(mensajeCliente);

            var contexto = new ContextoTienda(
                await catalogo.ObtenerNegocioAsync(),
                await catalogo.ObtenerSucursalesAsync(),
                await catalogo.ObtenerProductosAsync(null),
                codigo => pedidos.ObtenerPorCodigoAsync(codigo),
                await configuracion.ObtenerFaqActivasAsync());

            var respuesta = await asistente.ResponderAsync(historial, contexto);

            // Hora real de la respuesta (siempre después del mensaje del cliente)
            var horaRespuesta = DateTime.UtcNow;
            if (horaRespuesta <= ahora) horaRespuesta = ahora.AddMilliseconds(1);

            if (!string.IsNullOrWhiteSpace(respuesta.Texto))
                nuevos.Add(NuevoMensaje(conv, AutoresChat.Bot, respuesta.Texto.Trim(), horaRespuesta));

            acciones = respuesta.Acciones;

            if (respuesta.SolicitaRepresentante)
            {
                conv.Estado = EstadosChat.EsperandoRepresentante;
                nuevos.Add(NuevoMensaje(conv, AutoresChat.Sistema,
                    "Le avisamos a un representante de DulcePan. En un momento te escribe por aquí mismo.",
                    horaRespuesta.AddMilliseconds(1)));
            }
        }

        conv.UltimoMensajeUtc = nuevos.Max(m => m.FechaUtc);
        await db.SaveChangesAsync();

        return new ChatRespuestaDto(conv.Id, conv.Estado, nuevos.Select(MapearMensaje).ToList(), acciones);
    }

    public async Task<ChatEstadoDto?> ObtenerConversacionAsync(Guid id)
    {
        await PurgarSiTocaAsync();
        var conv = await db.ChatConversaciones.FirstOrDefaultAsync(c => c.Id == id);
        if (conv is null) return null;

        var mensajes = await db.ChatMensajes
            .Where(m => m.ChatConversacionId == id)
            .OrderBy(m => m.FechaUtc)
            .ToListAsync();

        return new ChatEstadoDto(conv.Id, conv.Estado, conv.RepresentanteNombre, mensajes.Select(MapearMensaje).ToList());
    }

    /// <summary>El cliente pide hablar con una persona usando el botón del chat.</summary>
    public async Task<ChatEstadoDto> SolicitarRepresentanteAsync(Guid id)
    {
        var conv = await db.ChatConversaciones.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Conversación no encontrada.");

        if (conv.Estado is EstadosChat.Bot or EstadosChat.Cerrada)
        {
            conv.Estado = EstadosChat.EsperandoRepresentante;
            NuevoMensaje(conv, AutoresChat.Sistema,
                "Le avisamos a un representante de DulcePan. En un momento te escribe por aquí mismo.",
                DateTime.UtcNow);
            conv.UltimoMensajeUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        return (await ObtenerConversacionAsync(id))!;
    }

    // ---------------- Personal (POS) ----------------

    public async Task<List<ConversacionResumenDto>> ListarAsync(bool incluirCerradas)
    {
        await PurgarSiTocaAsync();
        var query = db.ChatConversaciones.AsQueryable();
        if (!incluirCerradas)
            query = query.Where(c => c.Estado != EstadosChat.Cerrada);

        var convs = await query.OrderByDescending(c => c.UltimoMensajeUtc).Take(100).ToListAsync();
        var ids = convs.Select(c => c.Id).ToList();

        var mensajes = await db.ChatMensajes
            .Where(m => ids.Contains(m.ChatConversacionId))
            .ToListAsync();

        return convs.Select(c =>
        {
            var propios = mensajes.Where(m => m.ChatConversacionId == c.Id).OrderBy(m => m.FechaUtc).ToList();
            var ultimo = propios.LastOrDefault(m => m.Autor != AutoresChat.Sistema) ?? propios.LastOrDefault();
            return new ConversacionResumenDto(
                c.Id,
                c.ClienteNombre,
                c.Estado,
                c.RepresentanteNombre,
                DateTime.SpecifyKind(c.UltimoMensajeUtc, DateTimeKind.Utc),
                ultimo?.Texto ?? string.Empty,
                propios.Count);
        }).ToList();
    }

    public async Task<ChatEstadoDto> TomarAsync(Guid id, string representante)
    {
        var conv = await BuscarAsync(id);
        var nombre = LimpiarNombre(representante);

        if (conv.Estado != EstadosChat.ConRepresentante || conv.RepresentanteNombre != nombre)
        {
            conv.Estado = EstadosChat.ConRepresentante;
            conv.RepresentanteNombre = nombre;
            NuevoMensaje(conv, AutoresChat.Sistema, $"{nombre} de DulcePan se unió a la conversación.", DateTime.UtcNow);
            conv.UltimoMensajeUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        return (await ObtenerConversacionAsync(id))!;
    }

    public async Task<ChatEstadoDto> ResponderAsync(Guid id, ResponderChatRequest req)
    {
        var texto = (req.Texto ?? string.Empty).Trim();
        if (texto.Length == 0)
            throw new InvalidOperationException("Escribe una respuesta.");
        if (texto.Length > MaxLargoMensaje) texto = texto[..MaxLargoMensaje];

        var conv = await BuscarAsync(id);
        var nombre = LimpiarNombre(req.RepresentanteNombre);
        var ahora = DateTime.UtcNow;

        if (conv.Estado != EstadosChat.ConRepresentante || conv.RepresentanteNombre != nombre)
        {
            conv.Estado = EstadosChat.ConRepresentante;
            conv.RepresentanteNombre = nombre;
            NuevoMensaje(conv, AutoresChat.Sistema, $"{nombre} de DulcePan se unió a la conversación.", ahora);
        }

        NuevoMensaje(conv, AutoresChat.Representante, texto, ahora.AddMilliseconds(1));
        conv.UltimoMensajeUtc = ahora.AddMilliseconds(1);
        await db.SaveChangesAsync();

        return (await ObtenerConversacionAsync(id))!;
    }

    public async Task<ChatEstadoDto> DevolverAlAsistenteAsync(Guid id)
    {
        var conv = await BuscarAsync(id);
        conv.Estado = EstadosChat.Bot;
        conv.RepresentanteNombre = null;
        NuevoMensaje(conv, AutoresChat.Sistema, "Te sigue atendiendo el asistente virtual de DulcePan.", DateTime.UtcNow);
        conv.UltimoMensajeUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (await ObtenerConversacionAsync(id))!;
    }

    public async Task<ChatEstadoDto> CerrarAsync(Guid id)
    {
        var conv = await BuscarAsync(id);
        conv.Estado = EstadosChat.Cerrada;
        NuevoMensaje(conv, AutoresChat.Sistema,
            "Conversación cerrada. Si necesitas algo más, escríbenos de nuevo cuando quieras.", DateTime.UtcNow);
        conv.UltimoMensajeUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (await ObtenerConversacionAsync(id))!;
    }

    // ---------------- Limpieza automática (24 h) ----------------

    /// <summary>Borra conversaciones (y sus mensajes) que lleven más de 24 horas sin actividad.</summary>
    public Task<int> PurgarExpiradasAsync(CancellationToken ct = default) =>
        PurgarInternoAsync(forzar: true, ct);

    private Task PurgarSiTocaAsync() => PurgarInternoAsync(forzar: false, CancellationToken.None);

    private async Task<int> PurgarInternoAsync(bool forzar, CancellationToken ct)
    {
        if (!forzar && DateTime.UtcNow - _ultimaLimpiezaUtc < TimeSpan.FromMinutes(1))
            return 0;

        await LimpiezaLock.WaitAsync(ct);
        try
        {
            if (!forzar && DateTime.UtcNow - _ultimaLimpiezaUtc < TimeSpan.FromMinutes(1))
                return 0;

            var limite = DateTime.UtcNow - RetencionChat;
            var expiradas = await db.ChatConversaciones
                .Where(c => c.UltimoMensajeUtc < limite)
                .ToListAsync(ct);

            _ultimaLimpiezaUtc = DateTime.UtcNow;
            if (expiradas.Count == 0) return 0;

            var ids = expiradas.Select(c => c.Id).ToList();
            var mensajes = await db.ChatMensajes
                .Where(m => ids.Contains(m.ChatConversacionId))
                .ToListAsync(ct);

            db.ChatMensajes.RemoveRange(mensajes);
            db.ChatConversaciones.RemoveRange(expiradas);
            await db.SaveChangesAsync(ct);
            return expiradas.Count;
        }
        finally
        {
            LimpiezaLock.Release();
        }
    }

    // ---------------- Ayudantes ----------------

    private async Task<ChatConversacion> BuscarAsync(Guid id) =>
        await db.ChatConversaciones.FirstOrDefaultAsync(c => c.Id == id)
        ?? throw new KeyNotFoundException("Conversación no encontrada.");

    private static string LimpiarNombre(string? nombre)
    {
        var n = (nombre ?? string.Empty).Trim();
        if (n.Length == 0) return "Representante";
        return n.Length > 40 ? n[..40] : n;
    }

    private ChatMensaje NuevoMensaje(ChatConversacion conv, string autor, string texto, DateTime fechaUtc)
    {
        var mensaje = new ChatMensaje
        {
            ChatConversacionId = conv.Id,
            Autor = autor,
            Texto = texto,
            FechaUtc = fechaUtc
        };
        db.ChatMensajes.Add(mensaje);
        return mensaje;
    }

    private static ChatMensajeDto MapearMensaje(ChatMensaje m) =>
        new(m.Id, m.Autor, m.Texto, DateTime.SpecifyKind(m.FechaUtc, DateTimeKind.Utc));
}
