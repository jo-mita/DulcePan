using System.Text.Json;
using System.Text.RegularExpressions;
using DulcePan.Application.DTOs;
using DulcePan.Application.Interfaces;
using DulcePan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DulcePan.Application.Services;

/// <summary>
/// Datos del negocio y apariencia de la tienda, editables desde el admin.
/// Si nunca se han guardado, se usan los valores de appsettings.json.
/// </summary>
public partial class ConfiguracionService(IDulcePanDbContext db, NegocioOptions negocioPorDefecto)
{
    private const string ClaveNegocio = "Negocio";
    private const string ClaveApariencia = "Apariencia";

    public static readonly string[] Paletas = ["clasica", "chocolate", "pistacho", "fresa", "noche", "personalizada"];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static AparienciaDto AparienciaPorDefecto =>
        new(null, false, "clasica", "#0E6E74", "#FFD447", "#3A2415");

    // ---------------- Negocio ----------------

    public async Task<NegocioOptions> ObtenerNegocioAsync()
    {
        var guardado = await LeerAsync<NegocioOptions>(ClaveNegocio);
        return guardado ?? Copiar(negocioPorDefecto);
    }

    public async Task<NegocioOptions> GuardarNegocioAsync(NegocioOptions n)
    {
        var limpio = new NegocioOptions
        {
            Nombre = Texto(n.Nombre, 60, "el nombre del negocio", obligatorio: true),
            Eslogan = Texto(n.Eslogan, 120, "el eslogan"),
            Descripcion = Texto(n.Descripcion, 400, "la descripción"),
            Telefono = Texto(n.Telefono, 30, "el teléfono"),
            WhatsApp = new string(Texto(n.WhatsApp, 20, "el WhatsApp").Where(char.IsDigit).ToArray()),
            Email = Texto(n.Email, 80, "el correo"),
            Horario = Texto(n.Horario, 200, "el horario"),
            Instagram = Enlace(n.Instagram, "Instagram"),
            Facebook = Enlace(n.Facebook, "Facebook"),
            TikTok = Enlace(n.TikTok, "TikTok")
        };
        if (limpio.Email.Length > 0 && !limpio.Email.Contains('@'))
            throw new InvalidOperationException("El correo no es válido.");

        await EscribirAsync(ClaveNegocio, limpio);
        return limpio;
    }

    // ---------------- Apariencia ----------------

    public async Task<AparienciaDto> ObtenerAparienciaAsync() =>
        await LeerAsync<AparienciaDto>(ClaveApariencia) ?? AparienciaPorDefecto;

    public async Task<AparienciaDto> GuardarAparienciaAsync(AparienciaDto a)
    {
        if (!Paletas.Contains(a.Paleta))
            throw new InvalidOperationException("Paleta no válida.");
        foreach (var color in new[] { a.ColorPrincipal, a.ColorAcento, a.ColorOscuro })
            if (!ColorHex().IsMatch(color ?? string.Empty))
                throw new InvalidOperationException("Los colores deben tener el formato #RRGGBB.");
        if (a.PortadaImagenUrl is not null && !EsImagenPropia(a.PortadaImagenUrl))
            throw new InvalidOperationException("La imagen de portada no es válida.");

        var limpio = a with
        {
            ColorPrincipal = a.ColorPrincipal.ToUpperInvariant(),
            ColorAcento = a.ColorAcento.ToUpperInvariant(),
            ColorOscuro = a.ColorOscuro.ToUpperInvariant()
        };
        await EscribirAsync(ClaveApariencia, limpio);
        return limpio;
    }

    /// <summary>Solo se aceptan imágenes subidas al propio sistema.</summary>
    public static bool EsImagenPropia(string url) => ImagenPropia().IsMatch(url);

    // ---------------- Ayudantes ----------------

    private async Task<T?> LeerAsync<T>(string clave) where T : class
    {
        var fila = await db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == clave);
        if (fila is null) return null;
        try
        {
            return JsonSerializer.Deserialize<T>(fila.Valor, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task EscribirAsync<T>(string clave, T valor)
    {
        var json = JsonSerializer.Serialize(valor, Json);
        var fila = await db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == clave);
        if (fila is null)
            db.Configuraciones.Add(new Configuracion { Clave = clave, Valor = json });
        else
        {
            fila.Valor = json;
            fila.ActualizadoUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
    }

    private static string Texto(string? valor, int max, string campo, bool obligatorio = false)
    {
        var v = (valor ?? string.Empty).Trim();
        if (obligatorio && v.Length == 0) throw new InvalidOperationException($"Escribe {campo}.");
        if (v.Length > max) throw new InvalidOperationException($"{char.ToUpper(campo[0]) + campo[1..]} es demasiado largo (máximo {max} caracteres).");
        return v;
    }

    private static string Enlace(string? valor, string red)
    {
        var v = (valor ?? string.Empty).Trim();
        if (v.Length == 0) return v;
        if (v.Length > 200 || !Uri.TryCreate(v, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException($"El enlace de {red} debe empezar con https://");
        return v;
    }

    private static NegocioOptions Copiar(NegocioOptions n) => new()
    {
        Nombre = n.Nombre, Eslogan = n.Eslogan, Descripcion = n.Descripcion, Telefono = n.Telefono,
        WhatsApp = n.WhatsApp, Email = n.Email, Horario = n.Horario,
        Instagram = n.Instagram, Facebook = n.Facebook, TikTok = n.TikTok
    };

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorHex();

    // /uploads/... = fotos subidas desde el admin; /catalogo/... = fotos de los productos de la app de escritorio
    [GeneratedRegex(@"^(/uploads/[a-f0-9]{32}\.(jpg|png|webp)|/catalogo/[a-z0-9-]{1,60}\.(png|svg))$")]
    private static partial Regex ImagenPropia();
}
