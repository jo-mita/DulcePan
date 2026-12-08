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
        var n = await LeerAsync<NegocioOptions>(ClaveNegocio) ?? Copiar(negocioPorDefecto);
        if (n.HorarioSemanal is null || n.HorarioSemanal.Count != 7) n.HorarioSemanal = HorarioDia.PorDefecto();
        if (!EstadosTienda.Todos.Contains(n.EstadoTienda)) n.EstadoTienda = EstadosTienda.Auto;
        return n;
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
            HorarioSemanal = ValidarHorario(n.HorarioSemanal),
            EstadoTienda = EstadosTienda.Todos.Contains(n.EstadoTienda) ? n.EstadoTienda
                : throw new InvalidOperationException("El estado de la tienda no es válido."),
            Instagram = Enlace(n.Instagram, "Instagram"),
            Facebook = Enlace(n.Facebook, "Facebook"),
            TikTok = Enlace(n.TikTok, "TikTok")
        };
        limpio.Horario = DescribirHorario(limpio.HorarioSemanal);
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
        HorarioSemanal = n.HorarioSemanal.Select(d => new HorarioDia { Dia = d.Dia, Abierto = d.Abierto, Abre = d.Abre, Cierra = d.Cierra }).ToList(),
        EstadoTienda = n.EstadoTienda,
        Instagram = n.Instagram, Facebook = n.Facebook, TikTok = n.TikTok
    };

    // ---------------- Horario ----------------

    public static readonly string[] NombresDias = ["Domingo", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado"];
    private static readonly TimeSpan OffsetRd = TimeSpan.FromHours(-4); // República Dominicana no cambia la hora

    private static List<HorarioDia> ValidarHorario(List<HorarioDia>? dias)
    {
        if (dias is null || dias.Count != 7 || dias.Select(d => d.Dia).Distinct().Count() != 7 || dias.Any(d => d.Dia is < 0 or > 6))
            throw new InvalidOperationException("El horario debe tener los 7 días de la semana.");
        var limpio = new List<HorarioDia>();
        foreach (var d in dias.OrderBy(d => d.Dia))
        {
            if (d.Abierto)
            {
                if (!TimeOnly.TryParseExact(d.Abre, "HH:mm", out var abre) || !TimeOnly.TryParseExact(d.Cierra, "HH:mm", out var cierra))
                    throw new InvalidOperationException($"Revisa las horas del {NombresDias[d.Dia].ToLowerInvariant()}.");
                if (cierra <= abre)
                    throw new InvalidOperationException($"El {NombresDias[d.Dia].ToLowerInvariant()} la hora de cierre debe ser después de la de apertura.");
            }
            limpio.Add(new HorarioDia { Dia = d.Dia, Abierto = d.Abierto, Abre = d.Abre, Cierra = d.Cierra });
        }
        return limpio;
    }

    /// <summary>¿Está abierta ahora? Respeta el botón del admin; en "auto" usa el horario del día (hora de RD).</summary>
    public static bool EstaAbierta(NegocioOptions n, DateTime utcAhora)
    {
        if (n.EstadoTienda == EstadosTienda.Abierto) return true;
        if (n.EstadoTienda == EstadosTienda.Cerrado) return false;
        var local = utcAhora.Add(OffsetRd);
        var hoy = n.HorarioSemanal.FirstOrDefault(d => d.Dia == (int)local.DayOfWeek);
        if (hoy is null || !hoy.Abierto) return false;
        if (!TimeOnly.TryParseExact(hoy.Abre, "HH:mm", out var abre) || !TimeOnly.TryParseExact(hoy.Cierra, "HH:mm", out var cierra)) return false;
        var ahora = TimeOnly.FromDateTime(local);
        return ahora >= abre && ahora < cierra;
    }

    public static int DiaDeHoy(DateTime utcAhora) => (int)utcAhora.Add(OffsetRd).DayOfWeek;

    /// <summary>"Lunes a sábado: 6:00 a.m. a 9:00 p.m. · Domingo: 7:00 a.m. a 1:00 p.m." (para el chat y textos cortos).</summary>
    public static string DescribirHorario(List<HorarioDia> dias)
    {
        // Lunes primero, domingo al final
        var orden = dias.OrderBy(d => d.Dia == 0 ? 7 : d.Dia).ToList();
        string Horas(HorarioDia d) => d.Abierto ? $"{Hora12(d.Abre)} a {Hora12(d.Cierra)}" : "cerrado";
        var partes = new List<string>();
        var i = 0;
        while (i < orden.Count)
        {
            var j = i;
            while (j + 1 < orden.Count && Horas(orden[j + 1]) == Horas(orden[i])) j++;
            var nombre = i == j
                ? NombresDias[orden[i].Dia]
                : $"{NombresDias[orden[i].Dia]} a {NombresDias[orden[j].Dia].ToLowerInvariant()}";
            partes.Add($"{nombre}: {Horas(orden[i])}");
            i = j + 1;
        }
        return string.Join(" · ", partes);
    }

    public static string Hora12(string hhmm)
    {
        if (!TimeOnly.TryParseExact(hhmm, "HH:mm", out var t)) return hhmm;
        var h = t.Hour % 12 == 0 ? 12 : t.Hour % 12;
        return $"{h}:{t.Minute:00} {(t.Hour < 12 ? "a.m." : "p.m.")}";
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorHex();

    // /uploads/... = fotos subidas desde el admin; /catalogo/... = fotos de los productos de la app de escritorio
    [GeneratedRegex(@"^(/uploads/[a-f0-9]{32}\.(jpg|png|webp)|/catalogo/[a-z0-9-]{1,60}\.(jpg|png|svg|webp))$")]
    private static partial Regex ImagenPropia();
}
