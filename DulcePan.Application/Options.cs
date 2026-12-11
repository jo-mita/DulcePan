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
    /// <summary>Texto corto del horario. Se genera solo a partir de <see cref="HorarioSemanal"/> al guardar.</summary>
    public string Horario { get; set; } = string.Empty;
    /// <summary>Horario de cada día de la semana (0 = domingo … 6 = sábado).</summary>
    public List<HorarioDia> HorarioSemanal { get; set; } = HorarioDia.PorDefecto();
    /// <summary>"auto" = abre y cierra según el horario; "abierto" o "cerrado" = forzado desde el admin.</summary>
    public string EstadoTienda { get; set; } = EstadosTienda.Auto;
    public string Instagram { get; set; } = string.Empty;
    public string Facebook { get; set; } = string.Empty;
    public string TikTok { get; set; } = string.Empty;
}

/// <summary>Horario de un día. Las horas van en formato 24 h "HH:mm" (hora de República Dominicana).</summary>
public class HorarioDia
{
    public int Dia { get; set; }              // 0 = domingo … 6 = sábado (igual que DayOfWeek)
    public bool Abierto { get; set; } = true;
    public string Abre { get; set; } = "06:00";
    public string Cierra { get; set; } = "21:00";

    public static List<HorarioDia> PorDefecto() =>
    [
        new() { Dia = 0, Abierto = true, Abre = "07:00", Cierra = "13:00" },
        new() { Dia = 1 }, new() { Dia = 2 }, new() { Dia = 3 },
        new() { Dia = 4 }, new() { Dia = 5 }, new() { Dia = 6 },
    ];
}

public static class EstadosTienda
{
    public const string Auto = "auto";
    public const string Abierto = "abierto";
    public const string Cerrado = "cerrado";
    public static readonly string[] Todos = [Auto, Abierto, Cerrado];
}

/// <summary>Configuración del asistente con IA (sección "AsistenteIA" de appsettings.json).</summary>
public class AsistenteIAOptions
{
    /// <summary>Clave de la API de Anthropic (Claude). Si está vacía, puede usarse Ollama local o el asistente por reglas.</summary>
    public string ApiKey { get; set; } = string.Empty;
    public string Modelo { get; set; } = "claude-haiku-5-5";
    public int MaxTokens { get; set; } = 700;

    /// <summary>Activa el uso de Ollama local cuando no hay ApiKey de Claude (o como respaldo si Claude falla).</summary>
    public bool OllamaActivo { get; set; } = false;
    public string OllamaUrl { get; set; } = "http://localhost:11434";
    public string OllamaModelo { get; set; } = "qwen3:8b";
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
