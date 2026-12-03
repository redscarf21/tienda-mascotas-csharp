using System.Globalization;
using TiendaMascotas.Core;

namespace TiendaMascotas.ConsoleApp;

/// <summary>El usuario dejó vacía una respuesta y se cancela la operación.</summary>
public class CancelledException : Exception;

/// <summary>Se terminó la entrada (por ejemplo, Ctrl+Z) y el programa debe cerrarse.</summary>
public class EndOfInputException : Exception;

/// <summary>Preguntas que se repiten hasta recibir un dato válido.</summary>
public static class ConsoleInput
{
    public static string Read(string label)
    {
        Console.Write($"{label}: ");
        return Console.ReadLine()?.Trim() ?? throw new EndOfInputException();
    }

    public static string Text(string label)
    {
        var text = Read($"{label} (vacío cancela)");
        return text.Length > 0 ? text : throw new CancelledException();
    }

    public static int Integer(string label, int? current = null) =>
        Parse(label, current?.ToString(), (string text, out int value) =>
            int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value),
            "Escribe un número entero.");

    public static long Amount(string label, long? currentCents = null) =>
        Parse(label, currentCents is { } cents ? (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture) : null,
            (string text, out long value) => Money.TryParse(text, out value),
            "Escribe un monto como 12.50, con punto y hasta dos decimales.");

    /// <summary>Fecha opcional: un guion significa que no vence.</summary>
    public static DateOnly? ExpirationDate(string label, string? current = null) =>
        Parse($"{label} (aaaa-mm-dd, o - si no vence)", current, (string text, out DateOnly? value) =>
        {
            value = null;
            if (text == "-")
                return true;
            var valid = DateOnly.TryParseExact(
                text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);
            if (valid)
                value = date;
            return valid;
        }, "Escribe una fecha como 2027-03-15, o -.");

    public static bool Confirm(string label)
    {
        while (true)
        {
            switch (Read($"{label} (s/n)").ToLowerInvariant())
            {
                case "s": return true;
                case "n": return false;
                default: Console.WriteLine("Responde s o n."); break;
            }
        }
    }

    private delegate bool TryParse<T>(string text, out T value);

    private static T Parse<T>(string label, string? current, TryParse<T> tryParse, string help)
    {
        while (true)
        {
            var text = Read(current is null ? $"{label} (vacío cancela)" : $"{label} [{current}]");
            if (text.Length == 0)
                text = current ?? throw new CancelledException();
            if (tryParse(text, out var value))
                return value;
            Console.WriteLine(help);
        }
    }
}
