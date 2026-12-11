using System.Text;
using System.Text.Json.Nodes;
using DulcePan.Application;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;

namespace DulcePan.Infrastructure.IA;

/// <summary>
/// Asistente con IA usando la API de Claude (Anthropic).
/// Conoce el catálogo real (precios y disponibilidad), puede agregar productos al carrito
/// del cliente, consultar pedidos por código y pasar la conversación a un representante.
/// </summary>
public class AsistenteClaude(HttpClient http, AsistenteIAOptions opciones)
{
    private const string Url = "https://api.anthropic.com/v1/messages";
    private const int MaxRondasHerramientas = 4;

    public async Task<RespuestaAsistente> ResponderAsync(
        IReadOnlyList<ChatMensaje> historial, ContextoTienda ctx, CancellationToken ct = default)
    {
        var mensajes = ConstruirMensajes(historial);
        var acciones = new List<AccionCarritoDto>();
        var pasarARepresentante = false;
        var textoFinal = new StringBuilder();
        var sistema = AsistenteIAHelpers.ConstruirSistema(ctx);

        for (var ronda = 0; ronda <= MaxRondasHerramientas; ronda++)
        {
            var respuesta = await LlamarApiAsync(sistema, mensajes, ct);

            var contenido = respuesta["content"]?.AsArray() ?? [];
            var usosHerramienta = new List<JsonNode>();

            foreach (var bloque in contenido)
            {
                var tipo = bloque?["type"]?.GetValue<string>();
                if (tipo == "text")
                    textoFinal.Append(bloque!["text"]?.GetValue<string>());
                else if (tipo == "tool_use")
                    usosHerramienta.Add(bloque!);
            }

            var stopReason = respuesta["stop_reason"]?.GetValue<string>();
            if (stopReason != "tool_use" || usosHerramienta.Count == 0)
                break;

            var resultados = new JsonArray();
            foreach (var uso in usosHerramienta)
            {
                var nombre = uso["name"]!.GetValue<string>();
                var entrada = uso["input"] as JsonObject ?? new JsonObject();
                var (resultado, paso) = await AsistenteIAHelpers.EjecutarHerramientaAsync(nombre, entrada, ctx, acciones);
                if (paso) pasarARepresentante = true;

                resultados.Add(new JsonObject
                {
                    ["type"] = "tool_result",
                    ["tool_use_id"] = uso["id"]!.GetValue<string>(),
                    ["content"] = resultado
                });
            }

            mensajes.Add(new JsonObject { ["role"] = "assistant", ["content"] = contenido.DeepClone() });
            mensajes.Add(new JsonObject { ["role"] = "user", ["content"] = resultados });
            textoFinal.Clear();
        }

        var texto = textoFinal.ToString().Trim();
        if (texto.Length == 0)
            texto = AsistenteIAHelpers.TextoRespaldo(pasarARepresentante, acciones.Count);

        return new RespuestaAsistente(texto, pasarARepresentante, acciones);
    }

    private async Task<JsonNode> LlamarApiAsync(string sistema, JsonArray mensajes, CancellationToken ct)
    {
        var cuerpo = new JsonObject
        {
            ["model"] = opciones.Modelo,
            ["max_tokens"] = opciones.MaxTokens,
            ["system"] = sistema,
            ["tools"] = Herramientas(),
            ["messages"] = mensajes.DeepClone()
        };

        using var solicitud = new HttpRequestMessage(HttpMethod.Post, Url)
        {
            Content = new StringContent(cuerpo.ToJsonString(), Encoding.UTF8, "application/json")
        };
        solicitud.Headers.Add("x-api-key", opciones.ApiKey);
        solicitud.Headers.Add("anthropic-version", "2023-06-01");

        using var respuesta = await http.SendAsync(solicitud, ct);
        var json = await respuesta.Content.ReadAsStringAsync(ct);

        if (!respuesta.IsSuccessStatusCode)
            throw new HttpRequestException($"La API de Claude respondió {(int)respuesta.StatusCode}: {json}");

        return JsonNode.Parse(json) ?? throw new InvalidOperationException("Respuesta vacía de la API de Claude.");
    }

    private static JsonArray ConstruirMensajes(IReadOnlyList<ChatMensaje> historial)
    {
        var arreglo = new JsonArray();
        foreach (var (rol, texto) in AsistenteIAHelpers.NormalizarHistorial(historial))
            arreglo.Add(new JsonObject { ["role"] = rol, ["content"] = texto });
        return arreglo;
    }

    private static JsonArray Herramientas() =>
    [
        new JsonObject
        {
            ["name"] = "agregar_al_carrito",
            ["description"] = "Agrega un producto del catálogo al carrito del cliente en la página web.",
            ["input_schema"] = AsistenteIAHelpers.EsquemaAgregarAlCarrito()
        },
        new JsonObject
        {
            ["name"] = "consultar_pedido",
            ["description"] = "Busca el estado de un pedido de la tienda web por su código (WEB-XXXXXX).",
            ["input_schema"] = AsistenteIAHelpers.EsquemaConsultarPedido()
        },
        new JsonObject
        {
            ["name"] = "pasar_a_representante",
            ["description"] = "Pasa la conversación a un empleado de la panadería. A partir de ahí responde una persona.",
            ["input_schema"] = AsistenteIAHelpers.EsquemaPasarARepresentante()
        }
    ];
}
