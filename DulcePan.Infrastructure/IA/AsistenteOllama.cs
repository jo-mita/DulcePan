using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DulcePan.Application;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;

namespace DulcePan.Infrastructure.IA;

/// <summary>
/// Asistente con IA local usando Ollama (/api/chat).
/// Soporta modelos como qwen3:8b con uso de herramientas (agregar al carrito, consultar pedidos,
/// pasar a representante) y cae automáticamente a una llamada sin herramientas si el modelo elegido no las soporta.
/// </summary>
public partial class AsistenteOllama(HttpClient http, AsistenteIAOptions opciones)
{
    private const int MaxRondasHerramientas = 4;

    public async Task<RespuestaAsistente> ResponderAsync(
        IReadOnlyList<ChatMensaje> historial, ContextoTienda ctx, CancellationToken ct = default)
    {
        var mensajes = ConstruirMensajes(historial, AsistenteIAHelpers.ConstruirSistema(ctx));
        var acciones = new List<AccionCarritoDto>();
        var pasarARepresentante = false;
        var textoFinal = string.Empty;
        var usarHerramientas = true;

        for (var ronda = 0; ronda <= MaxRondasHerramientas; ronda++)
        {
            JsonNode respuesta;
            try
            {
                respuesta = await LlamarApiAsync(mensajes, usarHerramientas, ct);
            }
            catch (HttpRequestException ex) when (usarHerramientas && ex.Message.Contains("does not support tools", StringComparison.OrdinalIgnoreCase))
            {
                // Modelos sin soporte de tools (p. ej. algunas variantes de gemma3): reintentar sin tools
                usarHerramientas = false;
                respuesta = await LlamarApiAsync(mensajes, false, ct);
            }

            var mensaje = respuesta["message"] as JsonObject
                ?? throw new InvalidOperationException("Respuesta sin campo 'message' de Ollama.");

            var toolCalls = mensaje["tool_calls"]?.AsArray();
            if (toolCalls is null || toolCalls.Count == 0)
            {
                textoFinal = LimpiarPensamiento(mensaje["content"]?.GetValue<string>() ?? string.Empty);
                break;
            }

            mensajes.Add(mensaje.DeepClone());
            foreach (var call in toolCalls)
            {
                var fn = call?["function"] as JsonObject;
                var nombre = fn?["name"]?.GetValue<string>() ?? string.Empty;
                var entrada = LeerArgumentos(fn?["arguments"]);

                var (resultado, paso) = await AsistenteIAHelpers.EjecutarHerramientaAsync(nombre, entrada, ctx, acciones);
                if (paso) pasarARepresentante = true;

                mensajes.Add(new JsonObject
                {
                    ["role"] = "tool",
                    ["content"] = resultado
                });
            }
        }

        if (textoFinal.Length == 0)
            textoFinal = AsistenteIAHelpers.TextoRespaldo(pasarARepresentante, acciones.Count);

        return new RespuestaAsistente(textoFinal, pasarARepresentante, acciones);
    }

    private async Task<JsonNode> LlamarApiAsync(JsonArray mensajes, bool conHerramientas, CancellationToken ct)
    {
        var baseUrl = string.IsNullOrWhiteSpace(opciones.OllamaUrl)
            ? "http://localhost:11434"
            : opciones.OllamaUrl.Trim().TrimEnd('/');

        var cuerpo = new JsonObject
        {
            ["model"] = opciones.OllamaModelo,
            ["stream"] = false,
            ["think"] = false,
            ["messages"] = mensajes.DeepClone(),
            ["options"] = new JsonObject
            {
                ["temperature"] = 0.3,
                ["num_predict"] = Math.Max(256, opciones.MaxTokens)
            }
        };
        if (conHerramientas)
            cuerpo["tools"] = Herramientas();

        using var solicitud = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/chat")
        {
            Content = new StringContent(cuerpo.ToJsonString(), Encoding.UTF8, "application/json")
        };

        using var respuesta = await http.SendAsync(solicitud, ct);
        var json = await respuesta.Content.ReadAsStringAsync(ct);

        if (!respuesta.IsSuccessStatusCode)
            throw new HttpRequestException($"Ollama respondió {(int)respuesta.StatusCode}: {json}");

        return JsonNode.Parse(json) ?? throw new InvalidOperationException("Respuesta vacía de Ollama.");
    }

    private static JsonArray ConstruirMensajes(IReadOnlyList<ChatMensaje> historial, string sistema)
    {
        var arreglo = new JsonArray
        {
            new JsonObject { ["role"] = "system", ["content"] = sistema }
        };
        foreach (var (rol, texto) in AsistenteIAHelpers.NormalizarHistorial(historial))
            arreglo.Add(new JsonObject { ["role"] = rol, ["content"] = texto });
        return arreglo;
    }

    private static JsonObject LeerArgumentos(JsonNode? nodo)
    {
        if (nodo is JsonObject obj) return obj;
        if (nodo is JsonValue val && val.TryGetValue<string>(out var texto) && !string.IsNullOrWhiteSpace(texto))
        {
            try { return JsonNode.Parse(texto) as JsonObject ?? new JsonObject(); }
            catch (JsonException) { return new JsonObject(); }
        }
        return new JsonObject();
    }

    private static string LimpiarPensamiento(string texto) =>
        BloqueThinkRegex().Replace(texto, string.Empty).Trim();

    private static JsonArray Herramientas() =>
    [
        Herramienta("agregar_al_carrito",
            "Agrega un producto del catálogo al carrito del cliente en la página web.",
            AsistenteIAHelpers.EsquemaAgregarAlCarrito()),
        Herramienta("consultar_pedido",
            "Busca el estado de un pedido de la tienda web por su código (WEB-XXXXXX).",
            AsistenteIAHelpers.EsquemaConsultarPedido()),
        Herramienta("pasar_a_representante",
            "Pasa la conversación a un empleado de la panadería. A partir de ahí responde una persona.",
            AsistenteIAHelpers.EsquemaPasarARepresentante())
    ];

    private static JsonObject Herramienta(string nombre, string descripcion, JsonObject parametros) => new()
    {
        ["type"] = "function",
        ["function"] = new JsonObject
        {
            ["name"] = nombre,
            ["description"] = descripcion,
            ["parameters"] = parametros
        }
    };

    [GeneratedRegex(@"<think>[\s\S]*?</think>", RegexOptions.IgnoreCase)]
    private static partial Regex BloqueThinkRegex();
}
