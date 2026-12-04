using System.Buffers;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TiendaMascotas.Core;

namespace TiendaMascotas.Api.Dtos;

/// <summary>Importe en soles recibido en JSON, ya convertido a céntimos. Si no es válido, Cents es null.</summary>
[JsonConverter(typeof(AmountConverter))]
public readonly record struct Amount(long? Cents);

/// <summary>Usa el texto del número tal como llegó. Así 12.505 se rechaza en lugar de redondearse.</summary>
public class AmountConverter : JsonConverter<Amount>
{
    public override Amount Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.Number)
        {
            // Skip falla si el JSON llega por partes; aquí el valor ya está completo.
            reader.TrySkip();
            return new Amount(null);
        }
        var bytes = reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan.ToArray();
        return new Amount(Money.TryParse(Encoding.UTF8.GetString(bytes), out var cents) ? cents : null);
    }

    public override void Write(Utf8JsonWriter writer, Amount value, JsonSerializerOptions options) =>
        throw new NotSupportedException("Amount solo se usa para leer.");
}

/// <summary>Exige un importe válido. Por defecto, mayor que cero.</summary>
public class ValidAmountAttribute : ValidationAttribute
{
    public bool AllowZero { get; init; }

    public override bool IsValid(object? value) =>
        // La falta del dato la comprueba Required.
        value is null || value is Amount { Cents: { } cents } && (cents > 0 || AllowZero);

    public override string FormatErrorMessage(string name) =>
        $"Escribe un importe {(AllowZero ? "desde 0" : "mayor que 0")} y hasta 999999.99, con dos decimales como máximo.";
}
