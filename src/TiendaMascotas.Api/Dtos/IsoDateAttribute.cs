using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace TiendaMascotas.Api.Dtos;

/// <summary>Fecha de la URL con el formato yyyy-MM-dd exacto. Por sí solo, ASP.NET acepta también otros.</summary>
public class IsoDateAttribute : ValidationAttribute
{
    private const string Format = "yyyy-MM-dd";

    public override bool IsValid(object? value) =>
        // La falta del dato la comprueba Required.
        value is null || value is string text
            && DateOnly.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    public override string FormatErrorMessage(string name) => $"Escribe una fecha válida con el formato {Format}.";

    /// <summary>Recibe un texto ya validado.</summary>
    public static DateOnly Parse(string text) => DateOnly.ParseExact(text, Format, CultureInfo.InvariantCulture);
}
