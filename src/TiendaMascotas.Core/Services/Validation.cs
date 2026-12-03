namespace TiendaMascotas.Core.Services;

internal static class Validation
{
    public const int MaxTextLength = 100;
    public const int MaxPresentationLength = 60;

    public static string RequiredText(string? text, string field)
    {
        text = text?.Trim() ?? "";
        if (text.Length == 0)
            throw new BusinessException($"El campo {field} es obligatorio.");
        if (text.Length > MaxTextLength)
            throw new BusinessException($"El campo {field} admite hasta {MaxTextLength} caracteres.");
        return text;
    }

    public static string? OptionalText(string? text, string field, int maxLength)
    {
        text = text?.Trim() ?? "";
        if (text.Length > maxLength)
            throw new BusinessException($"El campo {field} admite hasta {maxLength} caracteres.");
        return text.Length == 0 ? null : text;
    }

    // Los códigos se guardan en mayúsculas, así "ali-001" y "ALI-001" son el mismo.
    public static string Code(string? code) => RequiredText(code, "código").ToUpperInvariant();
}
