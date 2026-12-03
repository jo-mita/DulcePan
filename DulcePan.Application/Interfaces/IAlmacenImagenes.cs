namespace DulcePan.Application.Interfaces;

/// <summary>Guarda las fotos que se suben desde el admin (productos y portada).</summary>
public interface IAlmacenImagenes
{
    /// <summary>Guarda la imagen y devuelve su dirección pública (por ejemplo /uploads/abc.jpg).</summary>
    Task<string> GuardarAsync(Stream contenido, long tamano, CancellationToken ct = default);
}
