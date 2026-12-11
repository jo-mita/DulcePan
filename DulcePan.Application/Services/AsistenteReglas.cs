using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;

namespace DulcePan.Application.Services;

/// <summary>
/// Asistente inteligente por reglas y palabras clave. Funciona sin internet ni clave de IA.
/// Conoce los productos (precios, descuentos, descripciones, stock, categorías), el funcionamiento
/// de la página web, las sucursales/horarios/delivery, el estado de pedidos y las preguntas frecuentes.
/// </summary>
public partial class AsistenteReglas : IAsistenteVirtual
{
    public string Nombre => "Asistente DulcePan";

    private static readonly CultureInfo Num = CultureInfo.InvariantCulture;

    private static readonly string[] PalabrasRepresentante =
        ["representante", "humano", "persona", "agente", "empleado", "asesor", "alguien real", "hablar con alguien", "operador", "encargado"];

    private static readonly string[] PalabrasAgregar =
        ["quiero", "agrega", "agregar", "agregame", "agregalo", "anade", "anadir", "dame", "comprar", "compro", "llevar", "llevo", "ponme", "pedir", "pido", "lo quiero", "me das", "mandame", "traeme"];

    private static readonly string[] PalabrasDescripcion =
        ["lleva", "contiene", "ingredientes", "ingrediente", "de que es", "de que esta", "que es", "que tiene", "descripcion", "como es", "sabor", "detalles", "info"];

    private static readonly string[] PalabrasDescuento =
        ["descuento", "descuentos", "oferta", "ofertas", "promocion", "promociones", "promo", "rebaja", "rebajas", "especial", "especiales"];

    private static readonly string[] PalabrasBarato =
        ["barato", "baratos", "barata", "economico", "economicos", "economica", "menor precio", "mas barato"];

    private static readonly string[] PalabrasRecomendacion =
        ["recomienda", "recomiendas", "recomendacion", "sugieres", "sugerencia", "antojo", "popular", "populares", "favorito", "favoritos", "mas vendido", "que pido", "que compro"];

    private static readonly string[] PalabrasCatalogo =
        ["menu", "catalogo", "productos", "que venden", "que tienen", "que hay", "precios", "precio", "lista", "carta"];

    private static readonly string[] PalabrasSucursal =
        ["sucursal", "sucursales", "direccion", "direcciones", "donde quedan", "donde estan", "ubicada", "ubicados", "ubicacion", "horarios", "horario", "abren", "cierran", "abierto", "abierta", "cerrado", "hora", "retiro", "retirar", "recoger", "mapa"];

    private static readonly string[] PalabrasPago =
        ["pago", "pagar", "pagos", "tarjeta", "efectivo", "transferencia", "cobran", "cobro", "visa", "mastercard", "seguro"];

    private static readonly string[] PalabrasDelivery =
        ["delivery", "envio", "enviar", "domicilio", "a mi casa", "llevan", "mandan", "zona", "zonas", "cuanto tarda", "pedido minimo"];

    private static readonly string[] PalabrasRedes =
        ["instagram", "facebook", "tiktok", "redes", "whatsapp", "telefono", "llamar", "contacto", "correo", "email"];

    private static readonly string[] PalabrasComoPedir =
        ["como pido", "como compro", "como hago", "hacer un pedido", "hacer pedido", "ordenar", "como funciona", "usar la pagina", "usar esta pagina", "carrito", "tu pedido", "pagina"];

    private static readonly string[] PalabrasSeguirPedido =
        ["seguir", "seguimiento", "rastrear", "mi pedido", "estado del pedido", "donde va", "como va"];

    private static readonly HashSet<string> PalabrasIgnorar =
    [
        "unidad", "unidades", "uds", "funda", "natural", "de", "con", "del", "la", "el", "los", "las",
        "un", "una", "unos", "unas", "para", "por", "que", "como", "cual", "cuales", "cuanto", "cuesta",
        "tienen", "hay", "este", "esta", "eso", "quiero", "dame", "hola", "buenas", "sobre", "16oz", "1lb", "6u"
    ];

    private static readonly Dictionary<string, string[]> SinonimosCategoria = new()
    {
        ["Pan"] = ["pan", "panes", "panaderia", "baguette", "sobao", "casabe"],
        ["Salado"] = ["salado", "salados", "empanada", "empanadas", "pastelito", "pastelitos", "quipe", "quipes", "catibia", "catibias", "croissant", "croissants", "sandwich", "desayuno"],
        ["Pastel"] = ["pastel", "pasteles", "bizcocho", "bizcochos", "torta", "tortas", "reposteria", "cupcake", "cupcakes", "cheesecake"],
        ["Postre"] = ["postre", "postres", "dulce", "dulces", "flan", "quesillo", "majarete", "donut", "donuts", "habichuelas"],
        ["Galleta"] = ["galleta", "galletas", "alfajor", "alfajores", "polvoron", "polvorones"],
        ["Bebida"] = ["bebida", "bebidas", "jugo", "jugos", "batida", "batidas", "cafe", "chocolate", "avena", "tomar", "beber"]
    };

    private static readonly Dictionary<string, int> NumerosEnLetras = new()
    {
        ["un"] = 1, ["una"] = 1, ["uno"] = 1, ["dos"] = 2, ["tres"] = 3, ["cuatro"] = 4, ["cinco"] = 5,
        ["seis"] = 6, ["siete"] = 7, ["ocho"] = 8, ["nueve"] = 9, ["diez"] = 10, ["docena"] = 12, ["media docena"] = 6
    };

    public async Task<RespuestaAsistente> ResponderAsync(
        IReadOnlyList<ChatMensaje> historial, ContextoTienda ctx, CancellationToken ct = default)
    {
        var ultimo = historial.LastOrDefault(m => m.Autor == AutoresChat.Cliente)?.Texto ?? string.Empty;
        var t = Normalizar(ultimo);
        var sinAcciones = new List<AccionCarritoDto>();

        // 1. Pedir una persona
        if (ContieneAlguna(t, PalabrasRepresentante))
            return new RespuestaAsistente("¡Claro! Te comunico con un representante de DulcePan.", true, sinAcciones);

        // 2. Seguimiento de pedido (código WEB-XXXXXX)
        var codigo = CodigoPedidoRegex().Match(ultimo.ToUpperInvariant());
        if (codigo.Success)
        {
            var pedido = await ctx.BuscarPedido(codigo.Value);
            return new RespuestaAsistente(
                pedido is null
                    ? $"No encontré ningún pedido con el código {codigo.Value}. Revisa que esté bien escrito."
                    : DescribirPedido(pedido),
                false, sinAcciones);
        }

        // 3. Productos mencionados (o referencia al último producto mencionado en el historial)
        var coincidencias = BuscarProductos(t, ctx.Productos);
        var producto = coincidencias.Count == 1 ? coincidencias[0] : null;
        var esReferenciaContextual = false;

        if (coincidencias.Count == 0 && (ContieneAlguna(t, PalabrasAgregar) || ContieneAlguna(t, PalabrasDescripcion) || ContieneAlguna(t, ["precio", "cuanto", "hay", "queda"])))
        {
            producto = BuscarProductoEnHistorial(historial, ctx.Productos);
            esReferenciaContextual = producto is not null;
        }

        if (coincidencias.Count > 1 && !esReferenciaContextual)
        {
            var listaOpciones = string.Join("\n", coincidencias.Take(6).Select(FormatearLineaProducto));
            return new RespuestaAsistente(
                $"Tenemos varias opciones parecidas:\n{listaOpciones}\n\nDime cuál prefieres (por ejemplo: \"quiero 1 {coincidencias[0].Nombre}\").",
                false, sinAcciones);
        }

        if (producto is not null)
        {
            var pideAgregar = ContieneAlguna(t, PalabrasAgregar) && !ContieneAlguna(t, PalabrasDescripcion) && !t.StartsWith("hola me interesa");
            if (pideAgregar)
            {
                if (producto.Disponible <= 0)
                    return new RespuestaAsistente(
                        $"Lo siento, ahora mismo {producto.Nombre} está agotado. ¿Te muestro otras opciones de {producto.Categoria}?", false, sinAcciones);

                var cantidad = Math.Clamp(LeerCantidad(t), 1, Math.Min(50, producto.Disponible));
                return new RespuestaAsistente(
                    $"¡Listo! Agregué {cantidad} × {producto.Nombre} ({FormatearPrecio(producto)} c/u) a tu carrito. " +
                    "Cuando quieras, toca «Tu pedido» arriba a la derecha para elegir sucursal y forma de pago.",
                    false,
                    [new AccionCarritoDto(producto.Id, producto.Nombre, producto.Precio, cantidad)]);
            }

            if (ContieneAlguna(t, PalabrasDescripcion))
                return new RespuestaAsistente(DescribirProducto(producto, enfatizarDetalle: true), false, sinAcciones);

            return new RespuestaAsistente(DescribirProducto(producto, enfatizarDetalle: false), false, sinAcciones);
        }

        // 4. Ofertas / descuentos y productos económicos
        if (ContieneAlguna(t, PalabrasDescuento))
            return new RespuestaAsistente(TextoOfertas(ctx), false, sinAcciones);

        if (ContieneAlguna(t, PalabrasBarato))
            return new RespuestaAsistente(TextoEconomicos(ctx), false, sinAcciones);

        // 5. Recomendaciones
        if (ContieneAlguna(t, PalabrasRecomendacion))
            return new RespuestaAsistente(TextoRecomendaciones(t, ctx), false, sinAcciones);

        // 6. Preguntas sobre una categoría o búsqueda por ingrediente/tipo
        var categoriaPedida = DetectarCategoria(t, ctx.Productos);
        if (categoriaPedida is not null)
            return new RespuestaAsistente(TextoCategoria(categoriaPedida, ctx.Productos), false, sinAcciones);

        // 7. Cómo seguir un pedido (sin código)
        if (ContieneAlguna(t, PalabrasSeguirPedido))
        {
            return new RespuestaAsistente(
                "Para ver cómo va tu pedido, toca «Seguir mi pedido» en la barra de arriba y escribe tu código (por ejemplo WEB-7K3P9Q). " +
                "También puedes escribir ese código aquí mismo en el chat y te digo su estado al instante.",
                false, sinAcciones);
        }

        // 8. Información operativa en vivo (delivery, pago, sucursales, contacto)
        if (ContieneAlguna(t, PalabrasDelivery))
            return new RespuestaAsistente(TextoDelivery(ctx), false, sinAcciones);

        if (ContieneAlguna(t, PalabrasSucursal))
            return new RespuestaAsistente(TextoSucursales(ctx), false, sinAcciones);

        if (ContieneAlguna(t, PalabrasPago))
            return new RespuestaAsistente(
                "Puedes pagar de dos formas: en línea con tu tarjeta al confirmar el pedido (en la página segura de la procesadora, " +
                "nosotros nunca vemos los datos de tu tarjeta), o al retirar en la tienda, en efectivo o con tarjeta.",
                false, sinAcciones);

        if (ContieneAlguna(t, PalabrasRedes))
            return new RespuestaAsistente(TextoContacto(ctx.Negocio), false, sinAcciones);

        // 9. Preguntas frecuentes (editadas desde Administración)
        var faq = BuscarFaq(t, ctx.Faq);
        if (faq is not null)
            return new RespuestaAsistente(faq.Respuesta, false, sinAcciones);

        // 10. Cómo usar la página / hacer un pedido
        if (ContieneAlguna(t, PalabrasComoPedir))
        {
            return new RespuestaAsistente(
                "Hacer un pedido es bien fácil:\n" +
                "1. En «El menú de hoy» elige tu sucursal y agrega tus productos (o pídemelos por aquí).\n" +
                "2. Toca «Tu pedido» arriba a la derecha para elegir retiro en sucursal o delivery y la forma de pago.\n" +
                "3. Al confirmar te damos un código WEB-XXXXXX para seguir tu pedido.",
                false, sinAcciones);
        }

        // 11. Menú / catálogo completo o por categoría
        if (ContieneAlguna(t, PalabrasCatalogo))
            return new RespuestaAsistente(TextoCatalogo(ctx), false, sinAcciones);

        if (ContieneAlguna(t, ["gracias", "perfecto", "excelente", "ok gracias", "muchas gracias"]))
            return new RespuestaAsistente("¡Con gusto! Si necesitas algo más, aquí estoy. 🥐", false, sinAcciones);

        if (ContieneAlguna(t, ["hola", "buenas", "buenos dias", "buenas tardes", "buenas noches", "saludos", "ey", "klk"]))
            return new RespuestaAsistente(
                $"¡Hola! Bienvenido a {ctx.Negocio.Nombre}. Puedo ayudarte con el menú, precios, ingredientes, ofertas, " +
                "agregar productos a tu carrito, sucursales, horarios, delivery o revisar tu pedido con el código WEB-XXXXXX. ¿Qué buscas hoy?",
                false, sinAcciones);

        return new RespuestaAsistente(
            "No estoy seguro de haberte entendido. Puedo ayudarte con:\n" +
            "• Productos, precios, ingredientes y ofertas del menú\n" +
            "• Agregar productos al carrito (ej. \"quiero 2 croissants\")\n" +
            "• Cómo pedir en la página, sucursales, horarios, delivery o seguimiento (WEB-XXXXXX)\n\n" +
            "También puedes abrir «Preguntas frecuentes» arriba en el chat o escribir \"representante\" para hablar con una persona.",
            false, sinAcciones);
    }

    // ---------- textos ----------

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
          .Append(p.Disponible > 0 ? $" y está disponible ({p.Disponible} u. en tiendas)." : ", pero ahora mismo está agotado.");

        if (!enfatizarDetalle && !string.IsNullOrWhiteSpace(p.Descripcion))
            sb.Append(' ').Append(p.Descripcion);

        if (p.Disponible > 0)
            sb.Append($" Si lo quieres, escribe \"quiero 1 {p.Nombre}\" y te lo pongo en el carrito.");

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
        sb.Append("\nDime el producto que quieras (ej. \"quiero 2 pan sobao\") y lo agrego a tu carrito.");
        return sb.ToString();
    }

    private static string TextoCategoria(string categoria, List<ProductoTiendaDto> productos)
    {
        var items = productos
            .Where(p => string.Equals(p.Categoria, categoria, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (items.Count == 0)
            return $"Ahora mismo no tenemos productos en la categoría {categoria}.";

        var sb = new StringBuilder($"En {categoria} tenemos:\n");
        foreach (var p in items)
            sb.Append(FormatearLineaProducto(p)).Append('\n');
        sb.Append("\nSi quieres agregar alguno, dime por ejemplo: \"quiero 2 ").Append(items[0].Nombre).Append("\".");
        return sb.ToString();
    }

    private static string TextoOfertas(ContextoTienda ctx)
    {
        var conDescuento = ctx.Productos.Where(p => p.DescuentoPorcentaje > 0 && p.Disponible > 0).ToList();
        if (conDescuento.Count == 0)
            return "Ahora mismo no tenemos productos en oferta especial, pero puedes preguntarme por el menú o por nuestras opciones más económicas.";

        var sb = new StringBuilder("¡Estas son las ofertas que tenemos hoy!\n");
        foreach (var p in conDescuento)
            sb.Append(FormatearLineaProducto(p)).Append('\n');
        sb.Append("\nEscríbeme cuál quieres y te lo agrego al carrito.");
        return sb.ToString();
    }

    private static string TextoEconomicos(ContextoTienda ctx)
    {
        var baratos = ctx.Productos.Where(p => p.Disponible > 0).OrderBy(p => p.Precio).Take(5).ToList();
        if (baratos.Count == 0)
            return "Ahora mismo no hay disponibilidad en el menú.";

        var sb = new StringBuilder("Nuestras opciones más económicas disponibles ahora:\n");
        foreach (var p in baratos)
            sb.Append(FormatearLineaProducto(p)).Append('\n');
        sb.Append("\n¿Te agrego alguno al carrito?");
        return sb.ToString();
    }

    private static string TextoRecomendaciones(string t, ContextoTienda ctx)
    {
        var disponibles = ctx.Productos.Where(p => p.Disponible > 0).ToList();
        if (disponibles.Count == 0) return "Ahora mismo estamos reponiendo inventario. Pregunta a un representante si deseas encargar algo.";

        IEnumerable<ProductoTiendaDto> elegidos;
        if (ContieneAlguna(t, ["dulce", "postre", "merienda", "tarde"]))
            elegidos = disponibles.Where(p => p.Categoria is "Postre" or "Pastel" or "Galleta");
        else if (ContieneAlguna(t, ["salado", "desayuno", "almuerzo", "picadera"]))
            elegidos = disponibles.Where(p => p.Categoria is "Salado" or "Pan");
        else if (ContieneAlguna(t, ["beber", "tomar", "sed", "bebida", "jugo"]))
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

    private static string TextoDelivery(ContextoTienda ctx)
    {
        var d = ctx.Negocio.Delivery;
        if (!d.Activo)
            return "Por ahora no hacemos delivery: haces tu pedido aquí y lo retiras en la sucursal que elijas.\n\n" + TextoSucursales(ctx);

        var texto = $"¡Sí hacemos delivery! Entregamos en {d.Zonas}. El envío cuesta RD$ {d.CostoEnvio.ToString("N2", Num)}";
        if (d.EnvioGratisDesde > 0) texto += $" y es gratis si tus productos suman RD$ {d.EnvioGratisDesde.ToString("N2", Num)} o más";
        texto += $". Tarda aproximadamente {d.TiempoEstimado}.";
        if (d.PedidoMinimo > 0) texto += $" El pedido mínimo es de RD$ {d.PedidoMinimo.ToString("N2", Num)} en productos.";
        return texto + " En tu pedido elige \"Delivery\" y escribe tu dirección.";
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

    // ---------- utilidades ----------

    private static List<ProductoTiendaDto> BuscarProductos(string textoNormalizado, List<ProductoTiendaDto> productos)
    {
        var palabras = Tokenizar(textoNormalizado);
        if (palabras.Count == 0) return [];

        // Coincidencia exacta del nombre completo dentro del texto (prioridad máxima)
        var exactos = productos
            .Where(p => $" {textoNormalizado} ".Contains($" {Normalizar(p.Nombre)} "))
            .OrderByDescending(p => p.Nombre.Length)
            .ToList();
        if (exactos.Count > 0)
            return [exactos[0]];

        var puntuados = new List<(ProductoTiendaDto Producto, int Puntaje, int ClavesTotales)>();
        foreach (var p in productos)
        {
            var claves = Tokenizar(Normalizar(p.Nombre));
            if (claves.Count == 0) continue;

            var puntaje = claves.Count(c => CoincidePalabra(c, palabras));
            if (puntaje > 0)
                puntuados.Add((p, puntaje, claves.Count));
        }

        if (puntuados.Count == 0) return [];

        var maxPuntaje = puntuados.Max(x => x.Puntaje);
        return puntuados
            .Where(x => x.Puntaje == maxPuntaje)
            .OrderBy(x => x.ClavesTotales)
            .Select(x => x.Producto)
            .ToList();
    }

    private static ProductoTiendaDto? BuscarProductoEnHistorial(IReadOnlyList<ChatMensaje> historial, List<ProductoTiendaDto> productos)
    {
        foreach (var m in historial.Reverse().Skip(1).Take(4))
        {
            if (m.Autor == AutoresChat.Sistema) continue;
            var encontrados = BuscarProductos(Normalizar(m.Texto), productos);
            if (encontrados.Count == 1) return encontrados[0];
        }
        return null;
    }

    private static string? DetectarCategoria(string t, List<ProductoTiendaDto> productos)
    {
        var categoriasDisponibles = productos.Select(p => p.Categoria).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var (categoria, sinonimos) in SinonimosCategoria)
        {
            if (categoriasDisponibles.Any(c => c.Equals(categoria, StringComparison.OrdinalIgnoreCase))
                && ContieneAlguna(t, sinonimos))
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
            if (pq.Count == 0) continue;
            var aciertos = pq.Count(c => CoincidePalabra(c, palabrasConsulta));
            if (aciertos == 0) continue;

            var ratio = (double)aciertos / pq.Count;
            if ((aciertos >= 2 || ratio >= 0.5) && ratio > mejorPuntaje)
            {
                mejorPuntaje = ratio;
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

    private static bool CoincidePalabra(string clave, HashSet<string> palabrasUsuario)
    {
        if (palabrasUsuario.Contains(clave)) return true;
        foreach (var w in palabrasUsuario)
        {
            if (w == clave + "s" || w == clave + "es" || clave == w + "s" || clave == w + "es")
                return true;
            if (w.Length >= 4 && clave.Length >= 4 && (clave.StartsWith(w) || w.StartsWith(clave)))
                return true;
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

    private static bool ContieneAlguna(string t, IEnumerable<string> palabras) =>
        palabras.Any(p => $" {t} ".Contains($" {p} "));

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

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiplesEspacios();
}
