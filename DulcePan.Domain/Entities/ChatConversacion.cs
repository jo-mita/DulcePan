namespace DulcePan.Domain.Entities;

/// <summary>
/// Conversación del chat de la tienda web. Empieza atendida por el asistente virtual (IA)
/// y puede pasar a un representante de la empresa.
/// </summary>
public class ChatConversacion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ClienteNombre { get; set; } = "Cliente";
    public string Estado { get; set; } = EstadosChat.Bot;
    public string? RepresentanteNombre { get; set; }
    public DateTime CreadaUtc { get; set; } = DateTime.UtcNow;
    public DateTime UltimoMensajeUtc { get; set; } = DateTime.UtcNow;

    public List<ChatMensaje> Mensajes { get; set; } = new();
}

public class ChatMensaje
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ChatConversacionId { get; set; }
    public string Autor { get; set; } = AutoresChat.Cliente;
    public string Texto { get; set; } = string.Empty;
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
}

public static class EstadosChat
{
    public const string Bot = "Bot";                                       // Responde el asistente virtual
    public const string EsperandoRepresentante = "EsperandoRepresentante"; // El cliente pidió hablar con una persona
    public const string ConRepresentante = "ConRepresentante";             // Un empleado está atendiendo
    public const string Cerrada = "Cerrada";
}

public static class AutoresChat
{
    public const string Cliente = "Cliente";
    public const string Bot = "Bot";
    public const string Representante = "Representante";
    public const string Sistema = "Sistema";
}
