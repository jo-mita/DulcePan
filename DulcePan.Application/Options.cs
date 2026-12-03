namespace DulcePan.Application;

/// <summary>Datos públicos del negocio que se muestran en la tienda web (sección "Negocio" de appsettings.json).</summary>
public class NegocioOptions
{
    public string Nombre { get; set; } = "DulcePan";
    public string Eslogan { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string WhatsApp { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Horario { get; set; } = string.Empty;
    public string Instagram { get; set; } = string.Empty;
    public string Facebook { get; set; } = string.Empty;
    public string TikTok { get; set; } = string.Empty;
}

/// <summary>Configuración del asistente con IA (sección "AsistenteIA" de appsettings.json).</summary>
public class AsistenteIAOptions
{
    /// <summary>Clave de la API de Anthropic (Claude). Si está vacía, se usa el asistente básico sin IA.</summary>
    public string ApiKey { get; set; } = string.Empty;
    public string Modelo { get; set; } = "claude-haiku-5-5";
    public int MaxTokens { get; set; } = 700;
}

/// <summary>Delivery de la tienda web (sección "Delivery" de appsettings.json).</summary>
public class DeliveryOptions
{
    /// <summary>Apagado, la tienda solo ofrece retiro en sucursal.</summary>
    public bool Activo { get; set; } = true;
    /// <summary>Costo del envío en RD$.</summary>
    public decimal CostoEnvio { get; set; } = 150m;
    /// <summary>Si los productos suman esto o más, el envío es gratis. 0 = nunca es gratis.</summary>
    public decimal EnvioGratisDesde { get; set; } = 1500m;
    /// <summary>Compra mínima (solo productos) para pedir delivery. 0 = sin mínimo.</summary>
    public decimal PedidoMinimo { get; set; } = 300m;
    public string TiempoEstimado { get; set; } = "35 a 60 minutos";
    /// <summary>Texto libre con las zonas donde se entrega.</summary>
    public string Zonas { get; set; } = "Santo Domingo y zonas cercanas a nuestras sucursales";
}
