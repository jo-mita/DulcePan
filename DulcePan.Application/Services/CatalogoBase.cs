namespace DulcePan.Application.Services;

/// <summary>
/// Catálogo de la app de escritorio de DulcePan (46 productos con foto y descuentos), tal como viene en esa app.
/// Se agrega una sola vez al arrancar la API; no borra ni cambia los productos que ya existen.
/// Las fotos están en DulcePan.API/wwwroot/catalogo.
/// </summary>
public static class CatalogoBase
{
    public const string ClaveConfiguracion = "catalogo-base-app-v1";

    /// <summary>Categoría de la app de escritorio → categoría en el sistema web (las que ya existían se reutilizan).</summary>
    public static readonly Dictionary<string, (string Nombre, string Icono)> Categorias = new()
    {
        ["Pan"] = ("Panadería", "🥖"),
        ["Pastel"] = ("Repostería", "🎂"),
        ["Bebida"] = ("Bebidas", "🥤"),
        ["Galleta"] = ("Galletas", "🍪"),
        ["Salado"] = ("Salado", "🥐"),
        ["Postre"] = ("Postres", "🍮"),
    };

    public static readonly (string Nombre, string Categoria, decimal Precio, int Stock, string Imagen, decimal Descuento)[] Productos =
    [
        ("Pan de agua", "Pan", 8m, 150, "pan-de-agua.jpg", 0m),
        ("Pan sobao", "Pan", 12m, 120, "pan-sobao.jpg", 0m),
        ("Pan de mantequilla", "Pan", 10m, 110, "pan-de-mantequilla.jpg", 0m),
        ("Pan de hamburguesa", "Pan", 20m, 90, "pan-de-hamburguesa.jpg", 0m),
        ("Pan de maíz", "Pan", 25m, 70, "pan-de-maiz.jpg", 0m),
        ("Pan de queso", "Pan", 35m, 60, "pan-de-queso.jpg", 0m),
        ("Mallorca", "Pan", 55m, 40, "mallorca.jpg", 0m),
        ("Baguette francesa", "Pan", 65m, 45, "baguette-francesa.jpg", 0m),
        ("Pan de ajo", "Pan", 75m, 35, "pan-de-ajo.jpg", 0m),
        ("Pan integral", "Pan", 125m, 30, "pan-integral.jpg", 0m),
        ("Pan de molde blanco", "Pan", 135m, 40, "pan-de-molde-blanco.jpg", 0m),
        ("Pan de centeno", "Pan", 150m, 20, "pan-de-centeno.jpg", 0m),
        ("Pan trenza", "Pan", 95m, 25, "pan-trenza.jpg", 0m),
        ("Croissant", "Salado", 45m, 40, "croissant.jpg", 10m),
        ("Croissant de jamón y queso", "Salado", 90m, 30, "croissant-de-jamon-y-queso.jpg", 0m),
        ("Croissant de chocolate", "Salado", 70m, 30, "croissant-de-chocolate.jpg", 0m),
        ("Empanada de pollo", "Salado", 60m, 50, "empanada-de-pollo.jpg", 0m),
        ("Empanada de carne", "Salado", 60m, 50, "empanada-de-carne.jpg", 0m),
        ("Pastelito de queso", "Salado", 35m, 60, "pastelito-de-queso.jpg", 0m),
        ("Pastelito de guayaba", "Salado", 35m, 60, "pastelito-de-guayaba.jpg", 0m),
        ("Bizcocho de vainilla", "Pastel", 350m, 12, "bizcocho-de-vainilla.jpg", 20m),
        ("Bizcocho de chocolate", "Pastel", 380m, 10, "bizcocho-de-chocolate.jpg", 0m),
        ("Bizcocho dominicano de piña", "Pastel", 420m, 8, "bizcocho-dominicano-de-pina.jpg", 0m),
        ("Tres leches", "Pastel", 130m, 25, "tres-leches.jpg", 0m),
        ("Cheesecake de fresa", "Pastel", 150m, 20, "cheesecake-de-fresa.jpg", 0m),
        ("Red velvet", "Pastel", 140m, 18, "red-velvet.jpg", 0m),
        ("Pastel de zanahoria", "Pastel", 130m, 18, "pastel-de-zanahoria.jpg", 0m),
        ("Brazo gitano", "Pastel", 190m, 14, "brazo-gitano.jpg", 0m),
        ("Cupcake de vainilla", "Pastel", 65m, 40, "cupcake-de-vainilla.jpg", 10m),
        ("Cupcake de chocolate", "Pastel", 65m, 40, "cupcake-de-chocolate.jpg", 0m),
        ("Galletas de avena", "Galleta", 25m, 90, "galletas-de-avena.jpg", 10m),
        ("Galletas de chispas de chocolate", "Galleta", 30m, 90, "galletas-de-chispas-de-chocolate.jpg", 0m),
        ("Galletas de mantequilla", "Galleta", 20m, 100, "galletas-de-mantequilla.jpg", 0m),
        ("Galletas de jengibre", "Galleta", 25m, 70, "galletas-de-jengibre.jpg", 0m),
        ("Alfajores", "Galleta", 35m, 60, "alfajores.jpg", 0m),
        ("Polvorones", "Galleta", 20m, 80, "polvorones.jpg", 0m),
        ("Flan de vainilla", "Postre", 80m, 25, "flan-de-vainilla.jpg", 0m),
        ("Flan de coco", "Postre", 90m, 25, "flan-de-coco.jpg", 0m),
        ("Arroz con leche", "Postre", 70m, 30, "arroz-con-leche.jpg", 0m),
        ("Donut glaseada", "Postre", 40m, 50, "donut-glaseada.jpg", 15m),
        ("Donut de chocolate", "Postre", 45m, 50, "donut-de-chocolate.jpg", 0m),
        ("Café americano", "Bebida", 50m, 200, "cafe-americano.jpg", 0m),
        ("Café con leche", "Bebida", 65m, 200, "cafe-con-leche.jpg", 0m),
        ("Chocolate caliente", "Bebida", 70m, 150, "chocolate-caliente.jpg", 0m),
        ("Jugo de naranja natural", "Bebida", 90m, 80, "jugo-de-naranja-natural.jpg", 0m),
        ("Morir soñando", "Bebida", 95m, 80, "morir-sonando.jpg", 0m),
    ];
}
