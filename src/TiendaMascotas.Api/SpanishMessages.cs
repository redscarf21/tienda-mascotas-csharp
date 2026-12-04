using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace TiendaMascotas.Api;

public static class SpanishMessages
{
    /// <summary>Traduce los errores que ASP.NET Core escribe cuando un valor no se puede convertir.</summary>
    public static void UseSpanish(this DefaultModelBindingMessageProvider messages)
    {
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"El valor «{value}» no es válido para {field}.");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"El valor «{value}» no es válido.");
        messages.SetUnknownValueIsInvalidAccessor(field => $"El valor no es válido para {field}.");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor no es válido.");
        messages.SetValueIsInvalidAccessor(value => $"El valor «{value}» no es válido.");
        messages.SetValueMustNotBeNullAccessor(_ => "El valor es obligatorio.");
        messages.SetValueMustBeANumberAccessor(field => $"El campo {field} debe ser un número.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => "El valor debe ser un número.");
        messages.SetMissingBindRequiredValueAccessor(field => $"Falta el campo {field}.");
        messages.SetMissingKeyOrValueAccessor(() => "El valor es obligatorio.");
        messages.SetMissingRequestBodyRequiredValueAccessor(() => "El cuerpo de la petición es obligatorio.");
    }
}
