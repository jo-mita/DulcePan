using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;

namespace DulcePan.Application.Services;

/// <summary>
/// Asistente básico por palabras clave. Funciona sin internet ni clave de IA.
/// Se usa cuando no hay clave de Anthropic configurada o si la IA falla.
/// </summary>
public partial class AsistenteReglas : IAsistenteVirtual
{
    public string Nombre => "Asistente básico";

    private static readonly CultureInfo Num = CultureInfo.InvariantCulture;

    private static readonly string[] PalabrasRepresentante =
        ["representante", "humano", "persona", "agente", "empleado", "asesor", "alguien real", "hablar con alguien", "operador", "encargado"];
    private static readonly string[] PalabrasAgregar =
        ["quiero", "agrega", "agregar", "agregame", "anade", "anadir", "dame", "comprar", "compro", "llevar", "llevo", "ponme", "pedir", "pido", "lo quiero", "me das"];
    private static readonly string[] PalabrasCatalogo =
        ["menu", "catalogo", "productos", "que venden", "que tienen", "que hay", "precios", "precio", "cuanto", "lista"];
    private static readonly string[] PalabrasSucursal =
        ["sucursal", "sucursales", "direccion", "donde", "ubicada", "ubicados", "ubicacion", "horarios", "horario", "abren", "cierran", "hora", "retiro", "retirar", "recoger"];
    private static readonly string[] PalabrasPago =
        ["pago", "pagar", "tarjeta", "efectivo", "transferencia", "cobran", "cobro"];
    private static readonly string[] PalabrasDelivery =
        ["delivery", "envio", "enviar", "domicilio", "a mi casa", "llevan", "mandan"];
    private static readonly string[] PalabrasRedes =
        ["instagram", "facebook", "tiktok", "redes", "whatsapp", "telefono", "llamar", "contacto", "correo", "email"];
    private static readonly string[] PalabrasIgnorar =
        ["unidad", "funda", "natural", "de", "con", "del", "16oz", "1lb", "6u"];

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

        // 3. Productos mencionados
        var producto = BuscarProducto(t, ctx.Productos);
        if (producto is not null)
        {
            if (ContieneAlguna(t, PalabrasAgregar))
            {
                if (producto.Disponible <= 0)
                    return new RespuestaAsistente(
                        $"Lo siento, ahora mismo {producto.Nombre} está agotado. ¿Te muestro otra cosa del menú?", false, sinAcciones);

                var cantidad = Math.Clamp(LeerCantidad(t), 1, Math.Min(50, producto.Disponible));
                return new RespuestaAsistente(
                    $"¡Listo! Agregué {cantidad} × {producto.Nombre} (RD$ {producto.Precio.ToString("N2", Num)} c/u) a tu carrito. " +
                    "Cuando quieras, abre el carrito para elegir sucursal y forma de pago.",
                    false,
                    [new AccionCarritoDto(producto.Id, producto.Nombre, producto.Precio, cantidad)]);
            }

            return new RespuestaAsistente(
                $"{producto.Nombre} cuesta RD$ {producto.Precio.ToString("N2", Num)}" +
                (producto.Disponible > 0 ? $" y tenemos disponible. " : " pero ahora mismo está agotado. ") +
                (producto.Disponible > 0 ? $"Si lo quieres, escríbeme por ejemplo: \"quiero 2 {producto.Nombre}\" y te lo agrego al carrito." : ""),
                false, sinAcciones);
        }

        // 4. Temas generales
        if (ContieneAlguna(t, PalabrasDelivery))
            return new RespuestaAsistente(TextoDelivery(ctx), false, sinAcciones);

        if (ContieneAlguna(t, PalabrasPago))
            return new RespuestaAsistente(
                "Puedes pagar de dos formas: en línea con tu tarjeta al hacer el pedido (en la página segura de la procesadora, " +
                "nosotros nunca vemos los datos de tu tarjeta), o al retirar en la tienda, en efectivo o con tarjeta.",
                false, sinAcciones);

        if (ContieneAlguna(t, PalabrasSucursal))
            return new RespuestaAsistente(TextoSucursales(ctx), false, sinAcciones);

        if (ContieneAlguna(t, PalabrasRedes))
            return new RespuestaAsistente(TextoContacto(ctx.Negocio), false, sinAcciones);

        if (ContieneAlguna(t, PalabrasCatalogo))
            return new RespuestaAsistente(TextoCatalogo(ctx), false, sinAcciones);

        if (ContieneAlguna(t, ["gracias", "perfecto", "excelente", "ok gracias"]))
            return new RespuestaAsistente("¡Con gusto! Si necesitas algo más, aquí estoy. 🥐", false, sinAcciones);

        if (ContieneAlguna(t, ["hola", "buenas", "buenos dias", "buenas tardes", "buenas noches", "saludos"]))
            return new RespuestaAsistente(
                $"¡Hola! Bienvenido a {ctx.Negocio.Nombre}. Te puedo mostrar el menú con precios, agregar productos a tu carrito, " +
                "decirte nuestras sucursales y horarios, o revisar un pedido con su código. ¿Qué se te antoja hoy?",
                false, sinAcciones);

        return new RespuestaAsistente(
            "No estoy seguro de haberte entendido. Puedo ayudarte con el menú y precios, agregar productos a tu carrito, " +
            "sucursales y horarios, formas de pago o el estado de un pedido. Si prefieres, escribe \"representante\" y te atiende una persona.",
            false, sinAcciones);
    }

    // ---------- textos ----------

    private static string TextoCatalogo(ContextoTienda ctx)
    {
        var sb = new StringBuilder("Este es nuestro menú de hoy:\n");
        foreach (var grupo in ctx.Productos.GroupBy(p => p.Categoria))
        {
            sb.Append('\n').Append(grupo.Key).Append(":\n");
            foreach (var p in grupo)
                sb.Append("• ").Append(p.Nombre).Append(" — RD$ ").Append(p.Precio.ToString("N2", Num))
                  .Append(p.Disponible > 0 ? "" : " (agotado)").Append('\n');
        }
        sb.Append("\n¿Cuál te agrego al carrito?");
        return sb.ToString();
    }

    private static string TextoSucursales(ContextoTienda ctx)
    {
        var sb = new StringBuilder("Nuestras sucursales:\n");
        foreach (var s in ctx.Sucursales)
            sb.Append("• ").Append(s.Nombre).Append(": ").Append(s.Direccion).Append('\n');
        if (!string.IsNullOrWhiteSpace(ctx.Negocio.Horario))
            sb.Append("Horario: ").Append(ctx.Negocio.Horario).Append('\n');
        sb.Append(ctx.Negocio.AbiertoAhora ? "Ahora mismo estamos abiertos. 🟢" : "Ahora mismo estamos cerrados. 🔴");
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
            return "Por ahora no hacemos delivery: haces tu pedido aquí y lo retiras en la sucursal que elijas. " + TextoSucursales(ctx);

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

    private static ProductoTiendaDto? BuscarProducto(string textoNormalizado, List<ProductoTiendaDto> productos)
    {
        var palabras = textoNormalizado.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        ProductoTiendaDto? mejor = null;
        var mejorPuntaje = 0;

        foreach (var p in productos)
        {
            var claves = Normalizar(p.Nombre)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 3 && !PalabrasIgnorar.Contains(w));

            var puntaje = claves.Count(c => palabras.Contains(c) || palabras.Contains(c + "s") || palabras.Any(w => w.Length >= 4 && c.StartsWith(w)));
            if (puntaje > mejorPuntaje)
            {
                mejorPuntaje = puntaje;
                mejor = p;
            }
        }
        return mejor;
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
