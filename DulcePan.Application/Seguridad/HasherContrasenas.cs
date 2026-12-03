using System.Security.Cryptography;
using System.Text;

namespace DulcePan.Application.Seguridad;

/// <summary>
/// Cifrado de contraseñas con PBKDF2-SHA256 (210.000 vueltas y sal aleatoria por usuario).
/// La contraseña nunca se guarda: solo esta "huella", que no se puede revertir.
/// </summary>
public static class HasherContrasenas
{
    private const int Iteraciones = 210_000;
    private const int LargoSal = 16;
    private const int LargoHash = 32;
    private const string Prefijo = "PBKDF2-SHA256";

    public static string Hash(string contrasena)
    {
        var sal = RandomNumberGenerator.GetBytes(LargoSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(contrasena), sal, Iteraciones, HashAlgorithmName.SHA256, LargoHash);
        return $"{Prefijo}${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verificar(string contrasena, string guardado)
    {
        var partes = (guardado ?? string.Empty).Split('$');
        if (partes.Length != 4 || partes[0] != Prefijo || !int.TryParse(partes[1], out var iteraciones))
            return false;

        try
        {
            var sal = Convert.FromBase64String(partes[2]);
            var esperado = Convert.FromBase64String(partes[3]);
            var calculado = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(contrasena ?? string.Empty), sal, iteraciones, HashAlgorithmName.SHA256, esperado.Length);
            return CryptographicOperations.FixedTimeEquals(calculado, esperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>Devuelve el problema de la contraseña, o null si está bien.</summary>
    public static string? ValidarPolitica(string? contrasena)
    {
        if (string.IsNullOrEmpty(contrasena) || contrasena.Length < 8)
            return "La contraseña debe tener al menos 8 caracteres.";
        if (contrasena.Length > 128)
            return "La contraseña es demasiado larga.";
        if (!contrasena.Any(char.IsLetter) || !contrasena.Any(char.IsDigit))
            return "La contraseña debe tener letras y números.";
        return null;
    }
}
