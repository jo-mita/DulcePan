using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DulcePan.Application;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Application.Services;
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
    private static readonly CultureInfo Num = CultureInfo.InvariantCulture;

    public async Task<RespuestaAsistente> ResponderAsync(
        IReadOnlyList<ChatMensaje> historial, ContextoTienda ctx, CancellationToken ct = default)
    {
        var mensajes = ConstruirMensajes(historial);
        var acciones = new List<AccionCarritoDto>();
        var pasarARepresentante = false;
        var textoFinal = new StringBuilder();

        for (var ronda = 0; ronda <= MaxRondasHerramientas; ronda++)
        {
            var respuesta = await LlamarApiAsync(ConstruirSistema(ctx), mensajes, ct);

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

            // Ejecutar herramientas y devolverle el resultado al modelo
            var resultados = new JsonArray();
            foreach (var uso in usosHerramienta)
            {
                var nombre = uso["name"]!.GetValue<string>();
                var entrada = uso["input"] as JsonObject ?? new JsonObject();
                string resultado;

                switch (nombre)
                {
                    case "agregar_al_carrito":
                        resultado = AgregarAlCarrito(entrada, ctx, acciones);
                        break;
                    case "consultar_pedido":
                        var codigo = entrada["codigo"]?.GetValue<string>() ?? string.Empty;
                        var pedido = await ctx.BuscarPedido(codigo);
                        resultado = pedido is null
                            ? $"No existe ningún pedido con el código {codigo}."
                            : AsistenteReglas.DescribirPedido(pedido);
                        break;
                    case "pasar_a_representante":
                        pasarARepresentante = true;
                        resultado = "Listo: un representante fue notificado y atenderá esta conversación. " +
                                    "Despídete brevemente diciendo que en un momento le escribe una persona.";
                        break;
                    default:
                        resultado = "Herramienta desconocida.";
                        break;
                }

                resultados.Add(new JsonObject
                {
                    ["type"] = "tool_result",
                    ["tool_use_id"] = uso["id"]!.GetValue<string>(),
                    ["content"] = resultado
                });
            }

            mensajes.Add(new JsonObject { ["role"] = "assistant", ["content"] = contenido.DeepClone() });
            mensajes.Add(new JsonObject { ["role"] = "user", ["content"] = resultados });
            textoFinal.Clear(); // el texto que cuenta es el de la última respuesta
        }

        var texto = textoFinal.ToString().Trim();
        if (texto.Length == 0)
            texto = pasarARepresentante
                ? "¡Claro! Te comunico con un representante de DulcePan."
                : acciones.Count > 0 ? "¡Listo! Lo agregué a tu carrito." : "¿En qué más te puedo ayudar?";

        return new RespuestaAsistente(texto, pasarARepresentante, acciones);
    }

    // ---------------- Herramientas ----------------

    private static string AgregarAlCarrito(JsonObject entrada, ContextoTienda ctx, List<AccionCarritoDto> acciones)
    {
        var idTexto = entrada["producto_id"]?.GetValue<string>() ?? string.Empty;
        var cantidad = entrada["cantidad"] is JsonValue v && v.TryGetValue<int>(out var c) ? c : 1;

        if (!Guid.TryParse(idTexto, out var id))
            return "Error: producto_id no válido. Usa un id exacto del catálogo.";

        var producto = ctx.Productos.FirstOrDefault(p => p.Id == id);
        if (producto is null)
            return "Error: ese producto no existe en el catálogo.";
        if (producto.Disponible <= 0)
            return $"No se pudo: {producto.Nombre} está agotado.";

        cantidad = Math.Clamp(cantidad, 1, Math.Min(50, producto.Disponible));
        acciones.Add(new AccionCarritoDto(producto.Id, producto.Nombre, producto.Precio, cantidad));

        return $"Agregado al carrito del cliente: {cantidad} × {producto.Nombre} a RD$ {producto.Precio.ToString("N2", Num)} c/u. " +
               "Para terminar, el cliente abre el carrito, elige sucursal y forma de pago.";
    }

    // ---------------- Llamada a la API ----------------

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
        // La API exige que los roles se alternen y que empiece el usuario.
        var lista = new List<(string Rol, string Texto)>();
        foreach (var m in historial)
        {
            if (m.Autor == AutoresChat.Sistema) continue;

            var rol = m.Autor == AutoresChat.Cliente ? "user" : "assistant";
            var texto = m.Autor == AutoresChat.Representante ? $"[Respuesta de un representante de la tienda] {m.Texto}" : m.Texto;

            if (lista.Count > 0 && lista[^1].Rol == rol)
                lista[^1] = (rol, lista[^1].Texto + "\n\n" + texto);
            else
                lista.Add((rol, texto));
        }

        while (lista.Count > 0 && lista[0].Rol != "user")
            lista.RemoveAt(0);

        var arreglo = new JsonArray();
        foreach (var (rol, texto) in lista)
            arreglo.Add(new JsonObject { ["role"] = rol, ["content"] = texto });
        return arreglo;
    }

    private static string ConstruirSistema(ContextoTienda ctx)
    {
        var n = ctx.Negocio;
        var sb = new StringBuilder();
        sb.AppendLine($"Eres el asistente virtual de {n.Nombre}, una panadería y repostería de República Dominicana. Atiendes el chat de la tienda web.");
        if (!string.IsNullOrWhiteSpace(n.Descripcion)) sb.AppendLine($"Sobre el negocio: {n.Descripcion}");
        sb.AppendLine();
        sb.AppendLine("CÓMO FUNCIONA LA TIENDA:");
        var d = n.Delivery;
        sb.AppendLine("- El cliente agrega productos al carrito, elige cómo recibirlo (retiro en sucursal o delivery) y la forma de pago.");
        sb.AppendLine("- En la página web: arriba está el menú, «Sucursales», «Seguir mi pedido» (con el código WEB-XXXXXX) y «Tu pedido» (carrito). En cada producto también hay un botón «¡Lo quiero! Pregúntanos».");
        sb.AppendLine("- Las conversaciones del chat se borran automáticamente después de 24 horas sin actividad.");
        if (d.Activo)
        {
            sb.AppendLine($"- DELIVERY: sí hay. Zonas: {d.Zonas}. Envío RD$ {d.CostoEnvio.ToString("N2", Num)}" +
                (d.EnvioGratisDesde > 0 ? $", gratis si los productos suman RD$ {d.EnvioGratisDesde.ToString("N2", Num)} o más" : "") +
                $". Tiempo estimado: {d.TiempoEstimado}." +
                (d.PedidoMinimo > 0 ? $" Pedido mínimo para delivery: RD$ {d.PedidoMinimo.ToString("N2", Num)} en productos." : "") +
                " El cliente elige \"Delivery\" en el carrito y escribe su dirección. Nunca inventes otros costos ni zonas.");
        }
        else
        {
            sb.AppendLine("- NO hay delivery por ahora: solo retiro en sucursal.");
        }
        sb.AppendLine("- Formas de pago: (1) en línea con tarjeta al hacer el pedido, en la página segura de la procesadora; (2) al retirar en la tienda, en efectivo o con tarjeta.");
        sb.AppendLine("- Al confirmar, el cliente recibe un código de pedido (formato WEB-XXXXXX) para darle seguimiento.");
        sb.AppendLine();
        sb.AppendLine("CATÁLOGO REAL (usa SOLO estos productos, precios en pesos dominicanos RD$; 'disponible' = unidades entre todas las sucursales):");
        foreach (var p in ctx.Productos)
        {
            var desc = string.IsNullOrWhiteSpace(p.Descripcion) ? "" : $" | {p.Descripcion}";
            var oferta = p.DescuentoPorcentaje > 0 ? $" (descuento {p.DescuentoPorcentaje:0}%, antes RD$ {p.PrecioOriginal.ToString("N2", Num)})" : "";
            sb.AppendLine($"- id={p.Id} | {p.Nombre} | {p.Categoria} | RD$ {p.Precio.ToString("N2", Num)}{oferta} | disponible: {p.Disponible}{desc}");
        }
        if (ctx.Faq is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("PREGUNTAS FRECUENTES DEL NEGOCIO:");
            foreach (var f in ctx.Faq.Where(x => x.Activa))
                sb.AppendLine($"- P: {f.Pregunta} -> R: {f.Respuesta}");
        }
        sb.AppendLine();
        sb.AppendLine("SUCURSALES:");
        foreach (var s in ctx.Sucursales)
            sb.AppendLine($"- {s.Nombre}: {s.Direccion}");
        if (!string.IsNullOrWhiteSpace(n.Horario)) sb.AppendLine($"Horario: {n.Horario}");
        sb.AppendLine(n.AbiertoAhora ? "En este momento la tienda está ABIERTA." : "En este momento la tienda está CERRADA (se puede pedir para retirar cuando abra).");
        var contacto = new[] {
            string.IsNullOrWhiteSpace(n.Telefono) ? null : $"Teléfono {n.Telefono}",
            string.IsNullOrWhiteSpace(n.WhatsApp) ? null : $"WhatsApp {n.WhatsApp}",
            string.IsNullOrWhiteSpace(n.Email) ? null : $"Correo {n.Email}",
            string.IsNullOrWhiteSpace(n.Redes.Instagram) ? null : $"Instagram {n.Redes.Instagram}",
            string.IsNullOrWhiteSpace(n.Redes.Facebook) ? null : $"Facebook {n.Redes.Facebook}",
            string.IsNullOrWhiteSpace(n.Redes.TikTok) ? null : $"TikTok {n.Redes.TikTok}" }.Where(x => x != null);
        sb.AppendLine("Contacto: " + string.Join(" · ", contacto));
        sb.AppendLine();
        sb.AppendLine("REGLAS:");
        sb.AppendLine("- Responde en español dominicano, amable y breve (2 a 4 oraciones). Usa RD$ para precios.");
        sb.AppendLine("- Nunca inventes productos, precios, descuentos, promociones ni tiempos de entrega. Si algo no está en la información de arriba, dilo y ofrece pasar con un representante.");
        sb.AppendLine("- Cuando el cliente quiera un producto, usa la herramienta agregar_al_carrito con el id exacto del catálogo. No digas que lo agregaste si la herramienta dio error.");
        sb.AppendLine("- Si el producto está agotado (disponible: 0), dilo y sugiere otro parecido.");
        sb.AppendLine("- NUNCA pidas ni aceptes números de tarjeta, CVV, contraseñas ni datos bancarios. Si el cliente los escribe, dile que no los comparta por chat y que el pago se hace en la página segura al confirmar el pedido.");
        sb.AppendLine("- Para revisar un pedido usa consultar_pedido con el código WEB-XXXXXX.");
        sb.AppendLine("- Usa pasar_a_representante si: el cliente pide hablar con una persona, tiene una queja o un problema con un pago, quiere un pedido especial o personalizado (bizcochos para eventos, cantidades grandes), o no puedes resolver lo que pide.");
        sb.AppendLine("- Si te preguntan cosas que no tienen que ver con la panadería, redirige con amabilidad a los productos y pedidos.");
        sb.AppendLine("- Los mensajes que empiezan con [Respuesta de un representante de la tienda] los escribió un empleado; mantén coherencia con lo que dijo.");
        return sb.ToString();
    }

    private static JsonArray Herramientas() =>
    [
        new JsonObject
        {
            ["name"] = "agregar_al_carrito",
            ["description"] = "Agrega un producto del catálogo al carrito del cliente en la página web.",
            ["input_schema"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["producto_id"] = new JsonObject { ["type"] = "string", ["description"] = "El id exacto del producto en el catálogo." },
                    ["cantidad"] = new JsonObject { ["type"] = "integer", ["description"] = "Unidades a agregar (1 a 50).", ["minimum"] = 1, ["maximum"] = 50 }
                },
                ["required"] = new JsonArray("producto_id", "cantidad")
            }
        },
        new JsonObject
        {
            ["name"] = "consultar_pedido",
            ["description"] = "Busca el estado de un pedido de la tienda web por su código (WEB-XXXXXX).",
            ["input_schema"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["codigo"] = new JsonObject { ["type"] = "string", ["description"] = "Código del pedido, por ejemplo WEB-7K3P9Q." }
                },
                ["required"] = new JsonArray("codigo")
            }
        },
        new JsonObject
        {
            ["name"] = "pasar_a_representante",
            ["description"] = "Pasa la conversación a un empleado de la panadería. A partir de ahí responde una persona.",
            ["input_schema"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["motivo"] = new JsonObject { ["type"] = "string", ["description"] = "Por qué se pasa a un representante." }
                },
                ["required"] = new JsonArray("motivo")
            }
        }
    ];
}
