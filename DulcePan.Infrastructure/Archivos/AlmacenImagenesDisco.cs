using System.Security.Cryptography;
using DulcePan.Application.Interfaces;

namespace DulcePan.Infrastructure.Archivos;

/// <summary>
/// Guarda las imágenes subidas en una carpeta del servidor (DulcePan.API/wwwroot/uploads).
/// Revisa el contenido real del archivo (no solo la extensión) y le pone un nombre aleatorio.
/// </summary>
public class AlmacenImagenesDisco(string carpeta) : IAlmacenImagenes
{
    public const long TamanoMaximo = 5 * 1024 * 1024; // 5 MB

    public async Task<string> GuardarAsync(Stream contenido, long tamano, CancellationToken ct = default)
    {
        if (tamano <= 0) throw new InvalidOperationException("El archivo está vacío.");
        if (tamano > TamanoMaximo) throw new InvalidOperationException("La imagen pesa más de 5 MB. Usa una más liviana.");

        using var memoria = new MemoryStream();
        await contenido.CopyToAsync(memoria, ct);
        if (memoria.Length > TamanoMaximo) throw new InvalidOperationException("La imagen pesa más de 5 MB. Usa una más liviana.");

        var bytes = memoria.ToArray();
        var extension = DetectarTipo(bytes)
            ?? throw new InvalidOperationException("Solo se aceptan imágenes JPG, PNG o WEBP.");

        Directory.CreateDirectory(carpeta);
        var nombre = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant() + extension;
        await File.WriteAllBytesAsync(Path.Combine(carpeta, nombre), bytes, ct);
        return "/uploads/" + nombre;
    }

    private static string? DetectarTipo(byte[] b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
        if (b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A) return ".png";
        if (b.Length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return ".webp";
        return null;
    }
}
