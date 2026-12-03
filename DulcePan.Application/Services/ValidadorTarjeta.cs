using System.Text.RegularExpressions;

namespace DulcePan.Application.Services;

public static class ValidadorTarjeta
{
    public static string Limpiar(string? numero) =>
        new string((numero ?? string.Empty).Where(char.IsDigit).ToArray());

    public static string Ultimos4(string numero)
    {
        var n = Limpiar(numero);
        return n.Length <= 4 ? n : n[^4..];
    }

    public static bool LuhnValido(string numero)
    {
        var n = Limpiar(numero);
        if (n.Length < 13 || n.Length > 19) return false;

        int suma = 0;
        bool doblar = false;
        for (int i = n.Length - 1; i >= 0; i--)
        {
            int d = n[i] - '0';
            if (doblar)
            {
                d *= 2;
                if (d > 9) d -= 9;
            }
            suma += d;
            doblar = !doblar;
        }
        return suma % 10 == 0;
    }

    /// <summary>Devuelve el mensaje de error, o null si los datos son válidos.</summary>
    public static string? Validar(string? numero, string? vencimiento, string? cvv, string? titular, DateTime? hoy = null)
    {
        if (string.IsNullOrWhiteSpace(titular))
            return "Escribe el nombre del titular de la tarjeta.";

        if (!LuhnValido(numero ?? string.Empty))
            return "El número de tarjeta no es válido.";

        var m = Regex.Match((vencimiento ?? string.Empty).Trim(), @"^(\d{2})\s*/?\s*(\d{2})$");
        if (!m.Success)
            return "La fecha de vencimiento debe tener el formato MM/AA.";

        int mes = int.Parse(m.Groups[1].Value);
        int anio = 2000 + int.Parse(m.Groups[2].Value);
        if (mes < 1 || mes > 12)
            return "El mes de vencimiento no es válido.";

        var ahora = hoy ?? DateTime.Now;
        if (new DateTime(anio, mes, 1).AddMonths(1) <= new DateTime(ahora.Year, ahora.Month, 1).AddDays(0))
            return "La tarjeta está vencida.";

        var codigo = (cvv ?? string.Empty).Trim();
        if (codigo.Length < 3 || codigo.Length > 4 || !codigo.All(char.IsDigit))
            return "El CVV debe tener 3 o 4 dígitos.";

        return null;
    }
}
