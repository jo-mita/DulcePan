namespace DulcePan.Application.Services;

/// <summary>
/// Productos dominicanos que se agregan al catálogo (quipes, catibías, quesillo, habichuelas con dulce, jugos naturales...).
/// Se siembran una sola vez al arrancar la API y nunca tocan un producto que ya exista con el mismo nombre.
/// Las imágenes son ilustraciones sencillas en DulcePan.API/wwwroot/catalogo; se cambian por fotos reales
/// desde ⚙️ Administración → Productos. Las categorías son las mismas de <see cref="CatalogoBase.Categorias"/>.
/// </summary>
public static class CatalogoDominicano
{
    public const string ClaveConfiguracion = "catalogo-dominicano-v1";

    public static readonly (string Nombre, string Categoria, decimal Precio, int Stock, string Imagen, decimal Descuento, string Descripcion)[] Productos =
    [
        ("Quipe", "Salado", 40m, 60, "quipe.jpg", 0m, "Croqueta crujiente de trigo y carne sazonada, como la de la esquina."),
        ("Catibía", "Salado", 40m, 60, "catibia.jpg", 0m, "Bollito de yuca frito, relleno de carne bien sazonada."),
        ("Pastelito de pollo", "Salado", 40m, 60, "pastelito-de-pollo.jpg", 0m, "Masa hojaldrada frita rellena de pollo guisado."),
        ("Pastelito de carne", "Salado", 40m, 60, "pastelito-de-carne.jpg", 0m, "Masa hojaldrada frita rellena de carne guisada."),
        ("Empanada de pizza", "Salado", 55m, 40, "empanada-de-pizza.jpg", 0m, "Empanada al horno con salsa, queso derretido y un toque de orégano."),
        ("Empanada de queso", "Salado", 55m, 40, "empanada-de-queso.jpg", 0m, "Empanada dorada rellena de queso criollo."),
        ("Yaniqueque", "Salado", 50m, 50, "yaniqueque.jpg", 0m, "Tortita de harina frita, crocante por fuera y suave por dentro."),
        ("Sándwich de jamón y queso", "Salado", 110m, 30, "sandwich-de-jamon-y-queso.jpg", 0m, "Pan suave con jamón y queso, listo para el desayuno."),
        ("Pan con salami y queso", "Salado", 130m, 25, "pan-con-salami-y-queso.jpg", 0m, "El desayuno dominicano clásico: salami y queso fritos en pan sobao."),
        ("Casabe", "Pan", 45m, 50, "casabe.jpg", 0m, "Torta crujiente de yuca, tradición taína que no pasa de moda."),
        ("Pan de coco", "Pan", 30m, 60, "pan-de-coco.jpg", 0m, "Pan dulce y suave con coco rallado."),
        ("Funda de pan sobao (6 uds)", "Pan", 70m, 40, "funda-de-pan-sobao-6-uds.jpg", 0m, "Seis panes sobaos, suaves y calientitos, para toda la familia."),
        ("Pan de batata", "Pan", 35m, 40, "pan-de-batata.jpg", 0m, "Pan dulce y húmedo hecho con batata."),
        ("Bizcocho dominicano de ron", "Pastel", 450m, 8, "bizcocho-dominicano-de-ron.jpg", 0m, "El bizcocho de las fiestas: esponjoso, con ron y relleno de merengue."),
        ("Bizcocho de coco", "Pastel", 400m, 8, "bizcocho-de-coco.jpg", 0m, "Bizcocho esponjoso cubierto de coco rallado."),
        ("Pudín de pan", "Pastel", 110m, 25, "pudin-de-pan.jpg", 0m, "Pudín casero de pan con pasas y caramelo."),
        ("Bizcocho relleno de guayaba", "Pastel", 120m, 20, "bizcocho-relleno-de-guayaba.jpg", 0m, "Bizcocho relleno de dulce de guayaba."),
        ("Quesillo", "Postre", 100m, 25, "quesillo.jpg", 0m, "Flan dominicano de leche condensada y queso crema, cremoso y con caramelo."),
        ("Majarete", "Postre", 75m, 30, "majarete.jpg", 0m, "Crema de maíz con leche, canela y coco, servida tibia o fría."),
        ("Habichuelas con dulce", "Postre", 95m, 25, "habichuelas-con-dulce.jpg", 0m, "Postre tradicional de habichuelas rojas, leche y especias, con galletitas."),
        ("Dulce de leche cortada", "Postre", 85m, 25, "dulce-de-leche-cortada.jpg", 0m, "Dulce cremoso de leche cortada con canela y clavo."),
        ("Coquitos", "Postre", 25m, 80, "coquitos.jpg", 0m, "Dulce de coco rallado y azúcar, para un antojo rápido."),
        ("Dulce de coco", "Postre", 45m, 40, "dulce-de-coco.jpg", 0m, "Dulce de coco en almíbar con jengibre y canela."),
        ("Galletas de coco", "Galleta", 25m, 80, "galletas-de-coco.jpg", 0m, "Galletas crujientes con coco rallado."),
        ("Galletas de maicena", "Galleta", 20m, 90, "galletas-de-maicena.jpg", 0m, "Galletitas que se deshacen en la boca."),
        ("Jugo de chinola", "Bebida", 85m, 60, "jugo-de-chinola.jpg", 0m, "Jugo natural de maracuyá, bien frío y sin colorantes."),
        ("Jugo de tamarindo", "Bebida", 80m, 60, "jugo-de-tamarindo.jpg", 0m, "Jugo natural de tamarindo, agridulce y refrescante."),
        ("Batida de lechosa", "Bebida", 95m, 50, "batida-de-lechosa.jpg", 0m, "Batida cremosa de lechosa (papaya) con leche."),
        ("Batida de zapote", "Bebida", 95m, 40, "batida-de-zapote.jpg", 0m, "Batida espesa de zapote con leche y un toque de canela."),
        ("Avena fría", "Bebida", 70m, 60, "avena-fria.jpg", 0m, "Avena dulce y cremosa, con canela, servida bien fría."),
        ("Café dominicano colado", "Bebida", 45m, 200, "cafe-dominicano-colado.jpg", 0m, "Café negro colado, fuerte y aromático, como el de casa."),
    ];
}
