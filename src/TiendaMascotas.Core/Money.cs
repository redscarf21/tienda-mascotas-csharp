using System.Globalization;
using System.Text.RegularExpressions;

namespace TiendaMascotas.Core;

/// <summary>Convierte entre céntimos (como se guarda) y soles (como se muestra).</summary>
public static class Money
{
    // Hasta seis cifras enteras y, si hay decimales, uno o dos.
    private static readonly Regex ValidAmount = new(@"^[0-9]{1,6}(\.[0-9]{1,2})?\z");

    public static bool TryParse(string? text, out long cents)
    {
        cents = 0;
        text = text?.Trim();
        if (text is null || !ValidAmount.IsMatch(text))
            return false;

        cents = (long)(decimal.Parse(text, CultureInfo.InvariantCulture) * 100);
        return true;
    }

    public static string Format(long cents)
    {
        var sign = cents < 0 ? "-" : "";
        return sign + "S/ " + (Math.Abs(cents) / 100m).ToString("0.00", CultureInfo.InvariantCulture);
    }
}
