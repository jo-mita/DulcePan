using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;

namespace DulcePan.Application.Services;

/// <summary>
/// Asistente inteligente sin modelos externos de IA.
/// Incluye tolerancia a errores de escritura (distancia de edición), comprensión de múltiples productos
/// en un mismo mensaje, consultas por presupuesto e ingredientes, horarios por día, sucursales,
/// seguimiento de pedidos, uso de la página web, contexto conversacional y preguntas frecuentes.
/// </summary>
public partial class AsistenteReglas : IAsistenteVirtual
{
    public string Nombre => "Asistente Inteligente DulcePan";

    private static readonly CultureInfo Num = CultureInfo.InvariantCulture;

    private static readonly string[] PalabrasRepresentante =
        ["representante", "humano", "persona", "agente", "empleado", "asesor", "alguien real", "hablar con alguien", "operador", "encargado", "queja", "reclamo", "problema con mi pago", "me cobraron"];

    private static readonly string[] PalabrasAgregar =
        ["quiero", "quisiera", "agrega", "agregar", "agregame", "agregalo", "anade", "anadir", "dame", "comprar", "compro", "llevar", "llevo", "ponme", "pedir", "pido", "lo quiero", "me das", "mandame", "traeme", "deme", "echame", "sumame"];

    private static readonly string[] PalabrasDescripcion =
        ["lleva", "contiene", "ingredientes", "ingrediente", "de que es", "de que esta", "de que lo hacen", "que es", "que tiene", "descripcion", "como es", "sabor", "detalles", "detalle", "info", "informacion"];

    private static readonly string[] PalabrasDescuento =
        ["descuento", "descuentos", "oferta", "ofertas", "promocion", "promociones", "promo", "rebaja", "rebajas", "especial", "especiales"];

    private static readonly string[] PalabrasBarato =
        ["barato", "baratos", "barata", "economico", "economicos", "economica", "menor precio", "mas barato", "mas economico"];

    private static readonly string[] PalabrasCaro =
        ["mas caro", "mas cara", "mayor precio", "mas costoso", "premium"];

    private static readonly string[] PalabrasRecomendacion =
        ["recomienda", "recomiendas", "recomendacion", "sugieres", "sugerencia", "antojo", "popular", "populares", "favorito", "favoritos", "mas vendido", "que pido", "que compro", "me aconsejas"];

    private static readonly string[] PalabrasCatalogo =
        ["menu", "catalogo", "productos", "que venden", "que tienen", "que hay", "precios", "precio", "lista", "carta", "todo lo que tienen"];

    private static readonly string[] PalabrasSucursal =
        ["sucursal", "sucursales", "direccion", "direcciones", "donde quedan", "donde estan", "ubicada", "ubicados", "ubicacion", "horarios", "horario", "abren", "cierran", "abierto", "abierta", "cerrado", "cerrada", "hora", "retiro", "retirar", "recoger", "mapa"];

    private static readonly string[] PalabrasPago =
        ["pago", "pagar", "pagos", "tarjeta", "efectivo", "transferencia", "cobran", "cobro", "visa", "mastercard", "seguro", "fiao", "credito"];

    private static readonly string[] PalabrasDelivery =
        ["delivery", "envio", "enviar", "domicilio", "a mi casa", "llevan", "mandan", "zona", "zonas", "cuanto tarda", "pedido minimo", "envio gratis", "gratis"];

    private static readonly string[] PalabrasRedes =
        ["instagram", "facebook", "tiktok", "redes", "whatsapp", "telefono", "llamar", "contacto", "correo", "email", "numero"];

    private static readonly string[] PalabrasComoPedir =
        ["como pido", "como compro", "como hago", "hacer un pedido", "hacer pedido", "ordenar", "como funciona", "usar la pagina", "usar esta pagina", "carrito", "tu pedido", "pagina", "lo quiero"];

    private static readonly string[] PalabrasTemaOscuro =
        ["modo oscuro", "tema oscuro", "pantalla oscura", "modo claro", "cambiar color", "cambiar tema", "oscuro", "nocturno"];

    private static readonly string[] PalabrasSeguirPedido =
        ["seguir", "seguimiento", "rastrear", "mi pedido", "estado del pedido", "donde va", "como va", "codigo de pedido"];

    private static readonly string[] PalabrasRetencionChat =
        ["borra el chat", "borran el chat", "cuanto dura el chat", "24 horas", "24h", "historial del chat", "privacidad"];

    private static readonly HashSet<string> PalabrasIgnorar =
    [
        "unidad", "unidades", "uds", "funda", "natural", "de", "con", "del", "la", "el", "los", "las",
        "un", "una", "unos", "unas", "para", "por", "que", "como", "cual", "cuales", "cuanto", "cuantos", "cuesta", "cuestan", "vale",
        "tienen", "hay", "venden", "este", "esta", "eso", "quiero", "dame", "hola", "buenas", "sobre", "algo", "tengo",
        "pesos", "peso", "rd", "favor", "porfa", "pls", "16oz", "1lb", "6u"
    ];

    private static readonly Dictionary<string, string> Abreviaturas = new()
    {
        ["xq"] = "porque",
        ["pq"] = "porque",
        ["pa"] = "para",
        ["tb"] = "tambien",
        ["tmb"] = "tambien",
        ["cto"] = "cuanto",
        ["q"] = "que",
        ["k"] = "que",
        ["info"] = "informacion",
        ["suc"] = "sucursal",
        ["delibery"] = "delivery",
        ["deliberi"] = "delivery",
        ["biscocho"] = "bizcocho",
        ["viscocho"] = "bizcocho",
        ["croisant"] = "croissant",
        ["croisan"] = "croissant",
        ["cruasan"] = "croissant",
        ["kipe"] = "quipe",
        ["kipes"] = "quipes",
        ["cativia"] = "catibia",
        ["cativias"] = "catibias",
        ["yanikeke"] = "yaniqueque",
        ["yanikekes"] = "yaniqueques",
        ["sanwich"] = "sandwich",
        ["sandwish"] = "sandwich",
        ["abichuelas"] = "habichuelas",
        ["sobao"] = "sobao"
    };

    private static readonly Dictionary<string, string[]> SinonimosCategoria = new()
    {
        ["Pan"] = ["pan", "panes", "panaderia", "baguette", "sobao", "casabe"],
        ["Salado"] = ["salado", "salados", "empanada", "empanadas", "pastelito", "pastelitos", "quipe", "quipes", "catibia", "catibias", "croissant", "croissants", "sandwich", "desayuno", "picadera"],
        ["Pastel"] = ["pastel", "pasteles", "bizcocho", "bizcochos", "torta", "tortas", "reposteria", "cupcake", "cupcakes", "cheesecake", "red velvet", "tres leches"],
        ["Postre"] = ["postre", "postres", "dulce", "dulces", "flan", "quesillo", "majarete", "donut", "donuts", "habichuelas"],
        ["Galleta"] = ["galleta", "galletas", "alfajor", "alfajores", "polvoron", "polvorones"],
        ["Bebida"] = ["bebida", "bebidas", "jugo", "jugos", "batida", "batidas", "cafe", "chocolate", "avena", "tomar", "beber", "morir sonando"]
    };

    private static readonly Dictionary<string, int> DiasSemana = new()
    {
        ["domingo"] = 0, ["domingos"] = 0,
        ["lunes"] = 1,
        ["martes"] = 2,
        ["miercoles"] = 3,
        ["jueves"] = 4,
        ["viernes"] = 5,
        ["sabado"] = 6, ["sabados"] = 6
    };

    private static readonly Dictionary<string, int> NumerosEnLetras = new()
    {
        ["un"] = 1, ["una"] = 1, ["uno"] = 1, ["par"] = 2, ["un par"] = 2, ["dos"] = 2, ["tres"] = 3, ["cuatro"] = 4,
        ["cinco"] = 5, ["seis"] = 6, ["siete"] = 7, ["ocho"] = 8, ["nueve"] = 9, ["diez"] = 10,
        ["docena"] = 12, ["media docena"] = 6
    };

    public async Task<RespuestaAsistente> ResponderAsync(
        IReadOnlyList<ChatMensaje> historial, ContextoTienda ctx, CancellationToken ct = default)
    {
        var ultimo = historial.LastOrDefault(m => m.Autor == AutoresChat.Cliente)?.Texto ?? string.Empty;
        var t = ExpandirAbreviaturas(Normalizar(ultimo));
        var sinAcciones = new List<AccionCarritoDto>();

        // 1. Solicitud de representante o reclamo/queja
        if (ContieneAlgunaFuzzy(t, PalabrasRepresentante))
            return new RespuestaAsistente("¡Claro! Te comunico con un representante de DulcePan para que te atienda personalmente.", true, sinAcciones);

        // 2. Seguimiento de pedido por código (WEB-XXXXXX)
        var codigo = CodigoPedidoRegex().Match(ultimo.ToUpperInvariant());
        if (codigo.Success)
        {
            var pedido = await ctx.BuscarPedido(codigo.Value);
            return new RespuestaAsistente(
                pedido is null
                    ? $"No encontré ningún pedido con el código {codigo.Value}. Revisa que esté bien escrito o pide hablar con un representante."
                    : DescribirPedido(pedido),
                false, sinAcciones);
        }

        // 3. Pedido múltiple o individual al carrito (ej. "quiero 2 panes sobaos y 1 jugo de chinola")
        var pideAgregar = ContieneAlgunaFuzzy(t, PalabrasAgregar)
            && !ContieneAlgunaFuzzy(t, PalabrasDescripcion)
            && !ContieneAlgunaFuzzy(t, PalabrasBarato)
            && !ContieneAlgunaFuzzy(t, PalabrasCaro)
            && !ContieneAlgunaFuzzy(t, PalabrasDescuento)
            && !ContieneAlgunaFuzzy(t, PalabrasRecomendacion)
            && !t.StartsWith("hola me interesa")
            && !ContieneAlgunaFuzzy(t, ["como pido", "como compro", "como hago", "hacer un pedido", "encargar", "personalizado", "fiesta", "cumpleanos", "boda", "evento"]);

        if (pideAgregar)
        {
            var respuestaMulti = IntentarAgregarMultiples(t, historial, ctx);
            if (respuestaMulti is not null)
                return respuestaMulti;
        }

        // 3b. Pedidos especiales / eventos o preguntas frecuentes de alta prioridad
        if (ContieneAlgunaFuzzy(t, ["encargar", "personalizado", "personalizada", "fiesta", "cumpleanos", "boda", "evento", "cancelar"]))
        {
            var faqEspecial = BuscarFaq(t, ctx.Faq);
            if (faqEspecial is not null)
                return new RespuestaAsistente(faqEspecial.Respuesta, false, sinAcciones);
        }

        // 4. Consultas por presupuesto ("con 100 pesos", "menos de 80", "hasta 150")
        var presupuesto = DetectarPresupuesto(t);
        if (presupuesto.HasValue && !ContieneAlgunaFuzzy(t, PalabrasDelivery))
            return new RespuestaAsistente(TextoPorPresupuesto(presupuesto.Value, ctx.Productos), false, sinAcciones);

        // 5. Consultas de horario de un día específico o sucursal específica
        var sucursalMencionada = BuscarSucursalMencionada(t, ctx.Sucursales);
        if (sucursalMencionada is not null && !ContieneAlgunaFuzzy(t, PalabrasCatalogo))
            return new RespuestaAsistente(TextoSucursalEspecifica(sucursalMencionada, ctx), false, sinAcciones);

        var diaMencionado = DetectarDia(t, ctx.Negocio.DiaHoy);
        if (diaMencionado.HasValue && ContieneAlgunaFuzzy(t, ["abren", "cierran", "abierto", "abierta", "cerrado", "horario", "hora", "atienden", "trabajan"]))
            return new RespuestaAsistente(TextoHorarioDia(diaMencionado.Value, ctx.Negocio), false, sinAcciones);

        // 6. Producto mencionado (o seguimiento de opciones previas / último producto en historial)
        var respuestaProducto = ResolverConsultaProducto(t, historial, ctx);
        if (respuestaProducto is not null)
            return new RespuestaAsistente(respuestaProducto, false, sinAcciones);

        // 7. Ofertas, más baratos, más caros, recomendaciones
        if (ContieneAlgunaFuzzy(t, PalabrasDescuento))
            return new RespuestaAsistente(TextoOfertas(ctx), false, sinAcciones);

        if (ContieneAlgunaFuzzy(t, PalabrasBarato))
            return new RespuestaAsistente(TextoExtremos(ctx.Productos, ascendente: true), false, sinAcciones);

        if (ContieneAlgunaFuzzy(t, PalabrasCaro))
            return new RespuestaAsistente(TextoExtremos(ctx.Productos, ascendente: false), false, sinAcciones);

        if (ContieneAlgunaFuzzy(t, PalabrasRecomendacion))
            return new RespuestaAsistente(TextoRecomendaciones(t, ctx), false, sinAcciones);

        // 8. Búsqueda por categoría o ingrediente/descripción ("algo con coco", "qué jugos tienen")
        var categoriaPedida = DetectarCategoria(t, ctx.Productos);
        if (categoriaPedida is not null)
            return new RespuestaAsistente(TextoCategoria(categoriaPedida, ctx.Productos), false, sinAcciones);

        var porIngrediente = BuscarPorIngredienteODescripcion(t, ctx.Productos);
        if (porIngrediente.Count > 0)
            return new RespuestaAsistente(TextoCoincidenciasIngrediente(porIngrediente), false, sinAcciones);

        // 9. Seguimiento de pedido sin código
        if (ContieneAlgunaFuzzy(t, PalabrasSeguirPedido))
        {
            return new RespuestaAsistente(
                "Para ver cómo va tu pedido, toca «Seguir mi pedido» en la barra superior de la página y escribe tu código (ej. WEB-7K3P9Q). " +
                "También puedes pegar ese código aquí en el chat y te muestro el estado al instante.",
                false, sinAcciones);
        }

        // 10. Delivery (incluye cálculo de envío gratis si menciona un monto)
        if (ContieneAlgunaFuzzy(t, PalabrasDelivery))
            return new RespuestaAsistente(TextoDelivery(t, ctx), false, sinAcciones);

        // 11. Sucursales y horario general
        if (ContieneAlgunaFuzzy(t, PalabrasSucursal))
            return new RespuestaAsistente(TextoSucursales(ctx), false, sinAcciones);

        // 12. Formas de pago
        if (ContieneAlgunaFuzzy(t, PalabrasPago))
            return new RespuestaAsistente(
                "Puedes pagar de dos formas:\n" +
                "• En línea con tu tarjeta al confirmar el pedido (en la página segura de la procesadora; nunca guardamos ni vemos tu tarjeta).\n" +
                "• Al retirar en la sucursal o al recibir, en efectivo o con tarjeta.",
                false, sinAcciones);

        // 13. Contacto y redes
        if (ContieneAlgunaFuzzy(t, PalabrasRedes))
            return new RespuestaAsistente(TextoContacto(ctx.Negocio), false, sinAcciones);

        // 14. Modo oscuro y retención de chat
        if (ContieneAlgunaFuzzy(t, PalabrasTemaOscuro))
            return new RespuestaAsistente(
                "Puedes alternar entre modo claro y modo oscuro en cualquier momento tocando el botón 🌙 / ☀️ que está en la barra superior, junto a «Tu pedido».",
                false, sinAcciones);

        if (ContieneAlgunaFuzzy(t, PalabrasRetencionChat))
            return new RespuestaAsistente(
                "Por privacidad, todas las conversaciones de este chat se eliminan automáticamente después de 24 horas sin actividad.",
                false, sinAcciones);

        // 15. Preguntas frecuentes editadas desde Administración
        var faq = BuscarFaq(t, ctx.Faq);
        if (faq is not null)
            return new RespuestaAsistente(faq.Respuesta, false, sinAcciones);

        // 16. Cómo usar la página web
        if (ContieneAlgunaFuzzy(t, PalabrasComoPedir))
        {
            return new RespuestaAsistente(
                "Usar la página es muy sencillo:\n" +
                "1. En «El menú de hoy» elige tu sucursal arriba y filtra por categoría (o toca «¡Lo quiero! Pregúntanos» en cualquier producto).\n" +
                "2. Agrega productos con «Agregar» o pídemelos por aquí (ej. \"quiero 2 croissants y 1 café\").\n" +
                "3. Toca «Tu pedido» arriba a la derecha para elegir retiro o delivery, forma de pago y confirmar. Recibirás tu código WEB-XXXXXX.",
                false, sinAcciones);
        }

        // 17. Menú completo
        if (ContieneAlgunaFuzzy(t, PalabrasCatalogo))
            return new RespuestaAsistente(TextoCatalogo(ctx), false, sinAcciones);

        // 18. Cortesía / saludos
        if (ContieneAlgunaFuzzy(t, ["gracias", "perfecto", "excelente", "ok gracias", "muchas gracias", "genial", "chevere"]))
            return new RespuestaAsistente("¡Con mucho gusto! Si se te antoja algo más, aquí estoy. 🥐", false, sinAcciones);

        if (ContieneAlgunaFuzzy(t, ["adios", "hasta luego", "nos vemos", "bye", "chao"]))
            return new RespuestaAsistente("¡Hasta pronto! Gracias por elegir DulcePan. 🥖", false, sinAcciones);

        if (ContieneAlgunaFuzzy(t, ["hola", "buenas", "buenos dias", "buenas tardes", "buenas noches", "saludos", "ey", "klk", "que tal"]))
            return new RespuestaAsistente(
                $"¡Hola! Bienvenido a {ctx.Negocio.Nombre}. Puedo ayudarte con:\n" +
                "• Precios, stock, ingredientes y ofertas del menú\n" +
                "• Armar tu carrito (ej. \"dame 2 quipes y 1 jugo de chinola\")\n" +
                "• Opciones según tu presupuesto (ej. \"qué compro con 150 pesos\")\n" +
                "• Horarios, sucursales, delivery o seguimiento con tu código WEB-XXXXXX\n\n" +
                "¿Qué se te antoja hoy?",
                false, sinAcciones);

        return new RespuestaAsistente(
            "No estoy seguro de haberte entendido, pero puedo ayudarte con:\n" +
            "• Productos, ingredientes y ofertas (ej. \"¿qué lleva el quesillo?\" o \"algo con coco\")\n" +
            "• Agregar al carrito varios productos (ej. \"quiero 2 empanadas de pollo y 1 morir soñando\")\n" +
            "• Presupuesto (ej. \"qué hay por menos de 100 pesos\")\n" +
            "• Horarios por día, sucursales, delivery o estado de pedido (WEB-XXXXXX)\n\n" +
            "También puedes abrir «Preguntas frecuentes» arriba o escribir \"representante\" para hablar con una persona.",
            false, sinAcciones);
    }

    // ---------- Carrito inteligente (1 o varios productos) ----------

    private static RespuestaAsistente? IntentarAgregarMultiples(
        string t, IReadOnlyList<ChatMensaje> historial, ContextoTienda ctx)
    {
        // Si todo el texto coincide directamente con un solo producto, no dividir (evita romper "jamón y queso")
        var directo = BuscarProductos(t, ctx.Productos);
        List<string> fragmentos;
        if (directo.Count == 1 && !TieneMultiplesCantidades(t))
            fragmentos = [t];
        else
            fragmentos = DividirClausulas(t);

        var acciones = new List<AccionCarritoDto>();
        var agregadosTexto = new List<string>();
        var agotadosTexto = new List<string>();
        var ambiguos = new List<List<ProductoTiendaDto>>();

        foreach (var frag in fragmentos)
        {
            var matches = BuscarProductos(frag, ctx.Productos);
            if (matches.Count == 0 && fragmentos.Count == 1)
            {
                var contextual = BuscarProductoEnHistorial(historial, ctx.Productos);
                if (contextual is not null) matches = [contextual];
            }

            if (matches.Count == 0) continue;

            if (matches.Count > 1)
            {
                ambiguos.Add(matches);
                continue;
            }

            var p = matches[0];
            if (p.Disponible <= 0)
            {
                agotadosTexto.Add(p.Nombre);
                continue;
            }

            var cantidad = Math.Clamp(LeerCantidad(frag), 1, Math.Min(50, p.Disponible));
            acciones.Add(new AccionCarritoDto(p.Id, p.Nombre, p.Precio, cantidad));
            agregadosTexto.Add($"{cantidad} × {p.Nombre} ({FormatearPrecio(p)} c/u)");
        }

        if (acciones.Count == 0 && agotadosTexto.Count == 0 && ambiguos.Count == 0)
            return null;

        var sb = new StringBuilder();
        if (acciones.Count > 0)
        {
            var subtotal = acciones.Sum(a => a.Precio * a.Cantidad);
            sb.Append("¡Listo! Agregué a tu carrito:\n");
            foreach (var linea in agregadosTexto) sb.Append("• ").Append(linea).Append('\n');
            sb.Append($"Subtotal agregado: RD$ {subtotal.ToString("N2", Num)}. ");
            sb.Append("Toca «Tu pedido» arriba a la derecha cuando quieras confirmar.");
        }

        if (agotadosTexto.Count > 0)
        {
            if (sb.Length > 0) sb.Append("\n\n");
            sb.Append($"Ahora mismo está agotado: {string.Join(", ", agotadosTexto)}.");
        }

        if (ambiguos.Count > 0 && acciones.Count == 0)
        {
            var grupo = ambiguos[0];
            var lista = string.Join("\n", grupo.Take(6).Select(FormatearLineaProducto));
            return new RespuestaAsistente(
                $"Tenemos varias opciones parecidas:\n{lista}\n\nDime exactamente cuál quieres (ej. \"quiero 1 {grupo[0].Nombre}\").",
                false, []);
        }
        else if (ambiguos.Count > 0)
        {
            sb.Append($"\n\nSobre «{ambiguos[0][0].Nombre.Split(' ')[0]}» tenemos varias opciones ({string.Join(", ", ambiguos[0].Take(4).Select(x => x.Nombre))}); dime cuál prefieres.");
        }

        return new RespuestaAsistente(sb.ToString().Trim(), false, acciones);
    }

    private static List<string> DividirClausulas(string t)
    {
        var partes = SeparadorClausulasRegex().Split(t)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .ToList();
        return partes.Count > 0 ? partes : [t];
    }

    private static bool TieneMultiplesCantidades(string t) =>
        NumeroRegex().Matches(t).Count >= 2 || SeparadorClausulasRegex().IsMatch(t);

    // ---------- Consulta de producto + contexto ----------

    private static string? ResolverConsultaProducto(string t, IReadOnlyList<ChatMensaje> historial, ContextoTienda ctx)
    {
        var coincidencias = BuscarProductos(t, ctx.Productos);

        if (coincidencias.Count == 0)
        {
            // Revisar si responde a una lista ambigua previa ("la de pollo", "el segundo", "cuanto cuesta", "que lleva")
            var opcionesPrevias = ExtraerOpcionesDeUltimoBot(historial, ctx.Productos);
            if (opcionesPrevias.Count > 0)
            {
                var indice = DetectarIndiceOrdinal(t);
                if (indice.HasValue && indice.Value < opcionesPrevias.Count)
                    coincidencias = [opcionesPrevias[indice.Value]];
                else
                    coincidencias = BuscarProductos(t, opcionesPrevias);
            }

            if (coincidencias.Count == 0 && (ContieneAlgunaFuzzy(t, PalabrasDescripcion) || ContieneAlgunaFuzzy(t, ["precio", "cuanto", "vale", "hay", "queda", "descuento", "stock"])))
            {
                var previo = BuscarProductoEnHistorial(historial, ctx.Productos);
                if (previo is not null) coincidencias = [previo];
            }
        }

        if (coincidencias.Count == 0) return null;

        if (coincidencias.Count > 1)
        {
            var listaOpciones = string.Join("\n", coincidencias.Take(6).Select(FormatearLineaProducto));
            return $"Tenemos varias opciones parecidas:\n{listaOpciones}\n\nDime cuál prefieres o escribe por ejemplo: \"quiero 1 {coincidencias[0].Nombre}\".";
        }

        var p = coincidencias[0];
        var enfatizar = ContieneAlgunaFuzzy(t, PalabrasDescripcion);
        return DescribirProducto(p, enfatizar);
    }

    private static List<ProductoTiendaDto> ExtraerOpcionesDeUltimoBot(
        IReadOnlyList<ChatMensaje> historial, List<ProductoTiendaDto> productos)
    {
        var ultimoBot = historial.LastOrDefault(m => m.Autor == AutoresChat.Bot)?.Texto;
        if (string.IsNullOrWhiteSpace(ultimoBot)) return [];

        var encontradas = new List<ProductoTiendaDto>();
        foreach (var linea in ultimoBot.Split('\n'))
        {
            if (!linea.TrimStart().StartsWith("•")) continue;
            var normLinea = Normalizar(linea);
            var p = productos.FirstOrDefault(x => normLinea.Contains(Normalizar(x.Nombre)));
            if (p is not null) encontradas.Add(p);
        }
        return encontradas;
    }

    private static int? DetectarIndiceOrdinal(string t)
    {
        if (ContieneAlgunaFuzzy(t, ["primero", "primera", "1ro", "1ra"])) return 0;
        if (ContieneAlgunaFuzzy(t, ["segundo", "segunda", "2do", "2da"])) return 1;
        if (ContieneAlgunaFuzzy(t, ["tercero", "tercera", "3ro", "3ra"])) return 2;
        if (ContieneAlgunaFuzzy(t, ["cuarto", "cuarta", "4to", "4ta"])) return 3;
        return null;
    }

    // ---------- Textos informativos ----------

    private static string FormatearPrecio(ProductoTiendaDto p) =>
        p.DescuentoPorcentaje > 0 && p.PrecioOriginal > p.Precio
            ? $"RD$ {p.Precio.ToString("N2", Num)} (antes RD$ {p.PrecioOriginal.ToString("N2", Num)}, -{p.DescuentoPorcentaje:0}%)"
            : $"RD$ {p.Precio.ToString("N2", Num)}";

    private static string FormatearLineaProducto(ProductoTiendaDto p) =>
        $"• {p.Nombre} — {FormatearPrecio(p)}" + (p.Disponible > 0 ? "" : " (agotado)");

    private static string DescribirProducto(ProductoTiendaDto p, bool enfatizarDetalle)
    {
        var sb = new StringBuilder();
        if (enfatizarDetalle && !string.IsNullOrWhiteSpace(p.Descripcion))
            sb.Append(p.Nombre).Append(": ").Append(p.Descripcion).Append(" ");
        else
            sb.Append(p.Nombre);

        sb.Append(enfatizarDetalle && !string.IsNullOrWhiteSpace(p.Descripcion) ? "Cuesta " : " cuesta ")
          .Append(FormatearPrecio(p))
          .Append(p.Disponible > 0 ? $" y tenemos {p.Disponible} u. disponibles." : ", pero ahora mismo está agotado.");

        if (!enfatizarDetalle && !string.IsNullOrWhiteSpace(p.Descripcion))
            sb.Append(' ').Append(p.Descripcion);

        if (p.Disponible > 0)
            sb.Append($" Si lo quieres, dime \"quiero 1 {p.Nombre}\" y te lo agrego al carrito.");

        return sb.ToString();
    }

    private static string TextoCatalogo(ContextoTienda ctx)
    {
        var sb = new StringBuilder("Este es nuestro menú de hoy:\n");
        foreach (var grupo in ctx.Productos.GroupBy(p => p.Categoria))
        {
            sb.Append('\n').Append(grupo.Key).Append(":\n");
            foreach (var p in grupo)
                sb.Append(FormatearLineaProducto(p)).Append('\n');
        }
        sb.Append("\nDime lo que quieras (ej. \"quiero 2 pan sobao y 1 café\") y lo agrego a tu carrito.");
        return sb.ToString();
    }

    private static string TextoCategoria(string categoria, List<ProductoTiendaDto> productos)
    {
        var items = productos
            .Where(p => string.Equals(p.Categoria, categoria, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (items.Count == 0)
            return $"Ahora mismo no tenemos productos en la categoría {categoria}.";

        var sb = new StringBuilder($"En {categoria} tenemos ({items.Count} opciones):\n");
        foreach (var p in items)
            sb.Append(FormatearLineaProducto(p)).Append('\n');
        sb.Append("\nSi quieres agregar alguno, dime por ejemplo: \"quiero 2 ").Append(items[0].Nombre).Append("\".");
        return sb.ToString();
    }

    private static string TextoOfertas(ContextoTienda ctx)
    {
        var conDescuento = ctx.Productos.Where(p => p.DescuentoPorcentaje > 0 && p.Disponible > 0).ToList();
        if (conDescuento.Count == 0)
            return "Ahora mismo no tenemos productos con descuento activo, pero puedes preguntarme por el menú o por nuestras opciones más económicas.";

        var sb = new StringBuilder("¡Estas son las ofertas que tenemos hoy!\n");
        foreach (var p in conDescuento)
            sb.Append(FormatearLineaProducto(p)).Append('\n');
        sb.Append("\nEscríbeme cuál quieres y te lo agrego al carrito.");
        return sb.ToString();
    }

    private static string TextoExtremos(List<ProductoTiendaDto> productos, bool ascendente)
    {
        var disponibles = productos.Where(p => p.Disponible > 0);
        var lista = (ascendente ? disponibles.OrderBy(p => p.Precio) : disponibles.OrderByDescending(p => p.Precio))
            .Take(5)
            .ToList();
        if (lista.Count == 0)
            return "Ahora mismo no hay disponibilidad en el menú.";

        var titulo = ascendente
            ? "Nuestras opciones más económicas disponibles ahora:"
            : "Nuestros productos de mayor valor (ideales para compartir o eventos):";
        var sb = new StringBuilder(titulo + "\n");
        foreach (var p in lista)
            sb.Append(FormatearLineaProducto(p)).Append('\n');
        sb.Append("\n¿Te agrego alguno al carrito?");
        return sb.ToString();
    }

    private static string TextoPorPresupuesto(decimal presupuesto, List<ProductoTiendaDto> productos)
    {
        var opciones = productos
            .Where(p => p.Disponible > 0 && p.Precio <= presupuesto)
            .OrderByDescending(p => p.Precio)
            .ToList();

        if (opciones.Count == 0)
        {
            var minimo = productos.Where(p => p.Disponible > 0).OrderBy(p => p.Precio).FirstOrDefault();
            return minimo is null
                ? "Ahora mismo no hay productos disponibles."
                : $"Con RD$ {presupuesto.ToString("N2", Num)} no nos alcanza todavía; el producto más económico disponible es {minimo.Nombre} a RD$ {minimo.Precio.ToString("N2", Num)}.";
        }

        var sb = new StringBuilder($"Con RD$ {presupuesto.ToString("N2", Num)} te alcanza para opciones como:\n");
        foreach (var p in opciones.Take(8))
            sb.Append(FormatearLineaProducto(p)).Append('\n');
        if (opciones.Count > 8)
            sb.Append($"…y {opciones.Count - 8} opciones más.\n");
        sb.Append("\nDime cuáles quieres y te los pongo en el carrito.");
        return sb.ToString();
    }

    private static string TextoCoincidenciasIngrediente(List<ProductoTiendaDto> coincidencias)
    {
        var sb = new StringBuilder("Encontré estas opciones que coinciden con lo que buscas:\n");
        foreach (var p in coincidencias.Take(8))
        {
            sb.Append(FormatearLineaProducto(p));
            if (!string.IsNullOrWhiteSpace(p.Descripcion)) sb.Append(" — ").Append(p.Descripcion);
            sb.Append('\n');
        }
        sb.Append("\nSi quieres alguno, dime \"quiero 1 [nombre]\" y lo agrego.");
        return sb.ToString();
    }

    private static string TextoRecomendaciones(string t, ContextoTienda ctx)
    {
        var disponibles = ctx.Productos.Where(p => p.Disponible > 0).ToList();
        if (disponibles.Count == 0)
            return "Ahora mismo estamos reponiendo inventario. Escribe \"representante\" si deseas encargar algo.";

        IEnumerable<ProductoTiendaDto> elegidos;
        if (ContieneAlgunaFuzzy(t, ["dulce", "postre", "merienda", "tarde"]))
            elegidos = disponibles.Where(p => p.Categoria is "Postre" or "Pastel" or "Galleta");
        else if (ContieneAlgunaFuzzy(t, ["salado", "desayuno", "almuerzo", "picadera"]))
            elegidos = disponibles.Where(p => p.Categoria is "Salado" or "Pan");
        else if (ContieneAlgunaFuzzy(t, ["beber", "tomar", "sed", "bebida", "jugo"]))
            elegidos = disponibles.Where(p => p.Categoria is "Bebida");
        else
            elegidos = disponibles
                .OrderByDescending(p => p.DescuentoPorcentaje > 0)
                .ThenBy(p => p.Categoria)
                .GroupBy(p => p.Categoria)
                .Select(g => g.First());

        var lista = elegidos.Take(5).ToList();
        if (lista.Count == 0) lista = disponibles.Take(5).ToList();

        var sb = new StringBuilder("Te recomiendo probar:\n");
        foreach (var p in lista)
        {
            sb.Append(FormatearLineaProducto(p));
            if (!string.IsNullOrWhiteSpace(p.Descripcion)) sb.Append(" — ").Append(p.Descripcion);
            sb.Append('\n');
        }
        sb.Append("\nSi alguno te provoca, dime \"quiero 1 [nombre]\" y te lo agrego.");
        return sb.ToString();
    }

    private static string TextoSucursalEspecifica(SucursalTiendaDto s, ContextoTienda ctx)
    {
        var estado = ctx.Negocio.AbiertoAhora ? "Ahora mismo estamos abiertos. 🟢" : "Ahora mismo estamos cerrados. 🔴";
        var horario = string.IsNullOrWhiteSpace(ctx.Negocio.Horario) ? "" : $"\nHorario: {ctx.Negocio.Horario}.";
        return $"La sucursal {s.Nombre} está en {s.Direccion}.{horario}\n{estado} Puedes ver el mapa en la sección «Sucursales» de esta página.";
    }

    private static string TextoHorarioDia(int dia, NegocioInfoDto negocio)
    {
        var nombreDia = ConfiguracionService.NombresDias[dia];
        var d = negocio.HorarioSemanal.FirstOrDefault(x => x.Dia == dia);
        var hoyTexto = dia == negocio.DiaHoy
            ? (negocio.AbiertoAhora ? " Ahora mismo estamos abiertos. 🟢" : " Ahora mismo estamos cerrados. 🔴")
            : string.Empty;

        if (d is null || !d.Abierto)
            return $"Los {nombreDia.ToLowerInvariant()} permanecemos cerrados.{hoyTexto}";

        return $"El {nombreDia.ToLowerInvariant()} abrimos de {ConfiguracionService.Hora12(d.Abre)} a {ConfiguracionService.Hora12(d.Cierra)}.{hoyTexto}";
    }

    private static string TextoSucursales(ContextoTienda ctx)
    {
        var sb = new StringBuilder("Nuestras sucursales:\n");
        foreach (var s in ctx.Sucursales)
            sb.Append("• ").Append(s.Nombre).Append(": ").Append(s.Direccion).Append('\n');
        if (!string.IsNullOrWhiteSpace(ctx.Negocio.Horario))
            sb.Append("Horario: ").Append(ctx.Negocio.Horario).Append('\n');
        sb.Append(ctx.Negocio.AbiertoAhora
            ? "Ahora mismo estamos abiertos. 🟢"
            : "Ahora mismo estamos cerrados, pero puedes hacer tu pedido para cuando abramos. 🔴");
        return sb.ToString().TrimEnd();
    }

    private static string TextoContacto(NegocioInfoDto n)
    {
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(n.Telefono)) partes.Add($"Teléfono: {n.Telefono}");
        if (!string.IsNullOrWhiteSpace(n.WhatsApp)) partes.Add($"WhatsApp: {n.WhatsApp}");
        if (!string.IsNullOrWhiteSpace(n.Email)) partes.Add($"Correo: {n.Email}");
        if (!string.IsNullOrWhiteSpace(n.Redes.Instagram)) partes.Add($"Instagram: {n.Redes.Instagram}");
        if (!string.IsNullOrWhiteSpace(n.Redes.Facebook)) partes.Add($"Facebook: {n.Redes.Facebook}");
        if (!string.IsNullOrWhiteSpace(n.Redes.TikTok)) partes.Add($"TikTok: {n.Redes.TikTok}");
        return partes.Count == 0
            ? "Puedes escribirnos por aquí mismo cuando quieras."
            : "Puedes encontrarnos aquí:\n" + string.Join("\n", partes);
    }

    private static string TextoDelivery(string t, ContextoTienda ctx)
    {
        var d = ctx.Negocio.Delivery;
        if (!d.Activo)
            return "Por ahora no hacemos delivery: haces tu pedido aquí y lo retiras en la sucursal que elijas.\n\n" + TextoSucursales(ctx);

        // Si preguntó cuánto falta o si aplica envío gratis para un monto concreto
        var monto = ExtraerMonto(t);
        if (monto.HasValue && d.EnvioGratisDesde > 0)
        {
            if (monto.Value >= d.EnvioGratisDesde)
                return $"Con un pedido de RD$ {monto.Value.ToString("N2", Num)} el delivery te sale ¡GRATIS! (aplica desde RD$ {d.EnvioGratisDesde.ToString("N2", Num)}). Tarda aprox. {d.TiempoEstimado} en {d.Zonas}.";

            var falta = d.EnvioGratisDesde - monto.Value;
            return $"Con RD$ {monto.Value.ToString("N2", Num)} el envío cuesta RD$ {d.CostoEnvio.ToString("N2", Num)}. Si agregas RD$ {falta.ToString("N2", Num)} más (para llegar a RD$ {d.EnvioGratisDesde.ToString("N2", Num)}), ¡el envío es gratis!";
        }

        var texto = $"¡Sí hacemos delivery! Entregamos en {d.Zonas}. El envío cuesta RD$ {d.CostoEnvio.ToString("N2", Num)}";
        if (d.EnvioGratisDesde > 0) texto += $" y es gratis si tus productos suman RD$ {d.EnvioGratisDesde.ToString("N2", Num)} o más";
        texto += $". Tarda aproximadamente {d.TiempoEstimado}.";
        if (d.PedidoMinimo > 0) texto += $" El pedido mínimo es de RD$ {d.PedidoMinimo.ToString("N2", Num)} en productos.";
        return texto + " En «Tu pedido» elige \"Delivery\" y escribe tu dirección.";
    }

    public static string DescribirPedido(PedidoDto p)
    {
        var estado = p.Estado switch
        {
            EstadosPedido.Nuevo => "recibido, en cola para preparar",
            EstadosPedido.EnPreparacion => "en preparación",
            EstadosPedido.Listo => p.TipoEntrega == TiposEntrega.Delivery ? "¡listo! En un momento sale el motorista" : "¡listo para retirar!",
            EstadosPedido.EnCamino => "¡en camino a tu dirección!",
            EstadosPedido.Entregado => "entregado",
            EstadosPedido.Cancelado => "cancelado",
            _ => p.Estado
        };
        var pago = p.EstadoPago == EstadosPagoPedido.Pagado
            ? "pagado"
            : p.FormaPago == FormasPagoPedido.EnLinea ? "pago en línea pendiente" : "se paga al retirar";
        return $"Tu pedido {p.Codigo} está {estado}. Total RD$ {p.Total.ToString("N2", Num)} ({pago}). " +
               (p.TipoEntrega == TiposEntrega.Delivery
                   ? $"Se entrega en {p.DireccionEntrega} (envío RD$ {p.CostoEnvio.ToString("N2", Num)} incluido)."
                   : $"Se retira en la sucursal {p.SucursalNombre} ({p.SucursalDireccion}).");
    }

    // ---------- Motor de coincidencia y utilidades ----------

    private static List<ProductoTiendaDto> BuscarProductos(string textoNormalizado, List<ProductoTiendaDto> productos)
    {
        var palabras = Tokenizar(textoNormalizado);
        if (palabras.Count == 0) return [];

        // 1. Coincidencia exacta del nombre completo dentro del texto
        var exactos = productos
            .Where(p => $" {textoNormalizado} ".Contains($" {Normalizar(p.Nombre)} "))
            .OrderByDescending(p => p.Nombre.Length)
            .ToList();
        if (exactos.Count > 0)
            return [exactos[0]];

        // 2. Coincidencia por palabras clave (con tolerancia a errores tipográficos)
        var puntuados = new List<(ProductoTiendaDto Producto, double Puntaje, int ClavesTotales)>();
        foreach (var p in productos)
        {
            var claves = Tokenizar(Normalizar(p.Nombre));
            if (claves.Count == 0) continue;

            var puntaje = 0.0;
            foreach (var c in claves)
            {
                if (CoincideExactoORaiz(c, palabras)) puntaje += 1.0;
                else if (CoincideFuzzy(c, palabras)) puntaje += 0.8;
            }

            if (puntaje > 0)
                puntuados.Add((p, puntaje, claves.Count));
        }

        if (puntuados.Count == 0) return [];

        var maxPuntaje = puntuados.Max(x => x.Puntaje);
        return puntuados
            .Where(x => Math.Abs(x.Puntaje - maxPuntaje) < 0.01)
            .OrderBy(x => x.ClavesTotales)
            .Select(x => x.Producto)
            .ToList();
    }

    private static List<ProductoTiendaDto> BuscarPorIngredienteODescripcion(string t, List<ProductoTiendaDto> productos)
    {
        var palabras = Tokenizar(t)
            .Where(w => w is not ("tiene" or "lleva" or "contiene" or "busco" or "hecho" or "ingredientes" or "ingrediente" or "sabor"))
            .ToHashSet();
        if (palabras.Count == 0) return [];

        return productos
            .Where(p =>
            {
                var tokensProducto = Tokenizar(Normalizar($"{p.Nombre} {p.Descripcion}"));
                return palabras.Any(w => tokensProducto.Any(tp => CoincidePalabra(tp, [w])));
            })
            .ToList();
    }

    private static ProductoTiendaDto? BuscarProductoEnHistorial(IReadOnlyList<ChatMensaje> historial, List<ProductoTiendaDto> productos)
    {
        foreach (var m in historial.Reverse().Skip(1).Take(4))
        {
            if (m.Autor == AutoresChat.Sistema) continue;
            var encontrados = BuscarProductos(ExpandirAbreviaturas(Normalizar(m.Texto)), productos);
            if (encontrados.Count == 1) return encontrados[0];
        }
        return null;
    }

    private static SucursalTiendaDto? BuscarSucursalMencionada(string t, List<SucursalTiendaDto> sucursales)
    {
        var palabras = Tokenizar(t);
        foreach (var s in sucursales)
        {
            var norm = Normalizar(s.Nombre);
            if ($" {t} ".Contains($" {norm} ")) return s;
            var claves = Tokenizar(norm);
            if (claves.Count > 0 && claves.All(c => CoincidePalabra(c, palabras))) return s;
        }
        return null;
    }

    private static int? DetectarDia(string t, int diaHoy)
    {
        if ($" {t} ".Contains(" hoy ")) return diaHoy;
        if ($" {t} ".Contains(" manana ")) return (diaHoy + 1) % 7;
        foreach (var (nombre, dia) in DiasSemana)
            if ($" {t} ".Contains($" {nombre} ")) return dia;
        return null;
    }

    private static decimal? DetectarPresupuesto(string t)
    {
        if (!ContieneAlgunaFuzzy(t, ["presupuesto", "pesos", "alcanza", "menos de", "hasta", "maximo", "compro con", "comprar con", "tengo"]))
            return null;
        return ExtraerMonto(t);
    }

    private static decimal? ExtraerMonto(string t)
    {
        var match = MontoRegex().Match(t);
        return match.Success && decimal.TryParse(match.Groups[1].Value, NumberStyles.Any, Num, out var m) && m > 0 ? m : null;
    }

    private static string? DetectarCategoria(string t, List<ProductoTiendaDto> productos)
    {
        var categoriasDisponibles = productos.Select(p => p.Categoria).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var (categoria, sinonimos) in SinonimosCategoria)
        {
            if (categoriasDisponibles.Any(c => c.Equals(categoria, StringComparison.OrdinalIgnoreCase))
                && ContieneAlgunaFuzzy(t, sinonimos))
                return categoriasDisponibles.First(c => c.Equals(categoria, StringComparison.OrdinalIgnoreCase));
        }
        foreach (var c in categoriasDisponibles)
        {
            if ($" {t} ".Contains($" {Normalizar(c)} ")) return c;
        }
        return null;
    }

    private static FaqDto? BuscarFaq(string t, List<FaqDto>? faqs)
    {
        if (faqs is null || faqs.Count == 0) return null;
        var palabrasConsulta = Tokenizar(t);
        if (palabrasConsulta.Count == 0) return null;

        FaqDto? mejor = null;
        var mejorPuntaje = 0.0;

        foreach (var f in faqs.Where(x => x.Activa))
        {
            var pq = Tokenizar(Normalizar(f.Pregunta));
            var pr = Tokenizar(Normalizar(f.Respuesta));
            if (pq.Count == 0) continue;

            var aciertosPregunta = pq.Count(c => CoincidePalabra(c, palabrasConsulta));
            var aciertosRespuesta = pr.Count(c => CoincidePalabra(c, palabrasConsulta));
            if (aciertosPregunta == 0 && aciertosRespuesta < 2) continue;

            var score = (aciertosPregunta * 2.0 / pq.Count) + (pr.Count > 0 ? aciertosRespuesta * 0.4 / pr.Count : 0);
            if ((aciertosPregunta >= 2 || (double)aciertosPregunta / pq.Count >= 0.45 || aciertosRespuesta >= 3) && score > mejorPuntaje)
            {
                mejorPuntaje = score;
                mejor = f;
            }
        }
        return mejor;
    }

    private static HashSet<string> Tokenizar(string normalizado) =>
        normalizado
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 3 && !PalabrasIgnorar.Contains(w))
            .ToHashSet();

    private static bool CoincidePalabra(string clave, IEnumerable<string> palabrasUsuario) =>
        CoincideExactoORaiz(clave, palabrasUsuario) || CoincideFuzzy(clave, palabrasUsuario);

    private static bool CoincideExactoORaiz(string clave, IEnumerable<string> palabrasUsuario)
    {
        foreach (var w in palabrasUsuario)
        {
            if (w == clave || w == clave + "s" || w == clave + "es" || clave == w + "s" || clave == w + "es")
                return true;
            if (w.Length >= 4 && clave.Length >= 4 && (clave.StartsWith(w) || w.StartsWith(clave)))
                return true;
        }
        return false;
    }

    private static bool CoincideFuzzy(string clave, IEnumerable<string> palabrasUsuario)
    {
        if (clave.Length < 4) return false;
        var maxDist = clave.Length >= 7 ? 2 : 1;
        foreach (var w in palabrasUsuario)
        {
            if (w.Length < 4 || Math.Abs(w.Length - clave.Length) > maxDist) continue;
            if (DistanciaEdicion(clave, w, maxDist) <= maxDist) return true;
        }
        return false;
    }

    /// <summary>Distancia de Levenshtein con corte temprano cuando supera el máximo permitido.</summary>
    private static int DistanciaEdicion(string a, string b, int limite)
    {
        var n = a.Length;
        var m = b.Length;
        if (Math.Abs(n - m) > limite) return limite + 1;

        Span<int> prev = stackalloc int[m + 1];
        Span<int> curr = stackalloc int[m + 1];
        for (var j = 0; j <= m; j++) prev[j] = j;

        for (var i = 1; i <= n; i++)
        {
            curr[0] = i;
            var minFila = curr[0];
            for (var j = 1; j <= m; j++)
            {
                var costo = a[i - 1] == b[j - 1] ? 0 : 1;
                curr[j] = Math.Min(Math.Min(curr[j - 1] + 1, prev[j] + 1), prev[j - 1] + costo);
                if (curr[j] < minFila) minFila = curr[j];
            }
            if (minFila > limite) return limite + 1;
            curr.CopyTo(prev);
        }
        return prev[m];
    }

    private static bool ContieneAlgunaFuzzy(string t, IEnumerable<string> frases)
    {
        var palabras = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var f in frases)
        {
            if ($" {t} ".Contains($" {f} ")) return true;
            if (!f.Contains(' ') && f.Length >= 5 && CoincideFuzzy(f, palabras)) return true;
        }
        return false;
    }

    private static int LeerCantidad(string t)
    {
        var numero = NumeroRegex().Match(t);
        if (numero.Success && int.TryParse(numero.Value, out var n)) return n;
        foreach (var (palabra, valor) in NumerosEnLetras.OrderByDescending(k => k.Key.Length))
            if ($" {t} ".Contains($" {palabra} ")) return valor;
        return 1;
    }

    private static string ExpandirAbreviaturas(string t)
    {
        if (string.IsNullOrWhiteSpace(t)) return t;
        var partes = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < partes.Length; i++)
        {
            if (Abreviaturas.TryGetValue(partes[i], out var reemplazo))
                partes[i] = reemplazo;
        }
        return string.Join(' ', partes);
    }

    public static string Normalizar(string texto)
    {
        var descompuesto = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        return MultiplesEspacios().Replace(sb.ToString(), " ").Trim();
    }

    [GeneratedRegex(@"WEB-[A-Z0-9]{6}")]
    private static partial Regex CodigoPedidoRegex();

    [GeneratedRegex(@"\b\d{1,2}\b")]
    private static partial Regex NumeroRegex();

    [GeneratedRegex(@"\b(\d{2,5})\b")]
    private static partial Regex MontoRegex();

    [GeneratedRegex(@"(?:\s*,\s*|\s*\+\s*|\s*;\s*|\r?\n|\s+(?:y|e)\s+)")]
    private static partial Regex SeparadorClausulasRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiplesEspacios();
}
