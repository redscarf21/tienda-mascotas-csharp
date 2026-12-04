using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace TiendaMascotas.Api.Dtos;

/// <summary>Rechaza una lista con elementos null, que ASP.NET deja pasar sin validar.</summary>
public class NoNullItemsAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        // La falta de la lista la comprueba Required.
        value is not IEnumerable items || items.Cast<object?>().All(item => item is not null);
}
