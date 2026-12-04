using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TiendaMascotas.Api.Middleware;

/// <summary>Título y detalle en español para cualquier error.</summary>
public static class Problems
{
    // Nombre del parámetro del cuerpo en todos los controladores.
    private const string BodyParameter = "request";

    public static void Customize(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        var (title, detail) = Describe(problem.Status ?? context.HttpContext.Response.StatusCode);
        problem.Title = title;
        problem.Detail ??= problem is HttpValidationProblemDetails or ValidationProblemDetails
            ? "Revisa los datos indicados en errors."
            : detail;
        // Permite buscar el error en el registro sin mostrar nada interno.
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    }

    /// <summary>Errores de validación. Los del lector de JSON se cambian por un mensaje en español.</summary>
    public static IActionResult Validation(ActionContext context)
    {
        // Si el JSON no se pudo leer, ASP.NET también da el cuerpo por ausente. Ese aviso sobra.
        if (context.ModelState.Any(entry => entry.Key != BodyParameter && entry.Value?.Errors.Count > 0))
            context.ModelState.Remove(BodyParameter);

        foreach (var (_, entry) in context.ModelState)
        {
            for (var index = 0; index < entry.Errors.Count; index++)
            {
                if (entry.Errors[index].ErrorMessage.Length == 0)
                    entry.Errors[index] = new("El JSON está mal formado o el valor no es válido.");
            }
        }
        var controller = context.HttpContext.RequestServices
            .GetRequiredService<Microsoft.AspNetCore.Mvc.Infrastructure.ProblemDetailsFactory>();
        var problem = controller.CreateValidationProblemDetails(context.HttpContext, context.ModelState, StatusCodes.Status400BadRequest);
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }

    private static (string Title, string Detail) Describe(int status) => status switch
    {
        400 => ("Petición no válida", "La petición no se entiende."),
        404 => ("No encontrado", "Lo que pides no existe."),
        405 => ("Método no permitido", "Esta ruta no admite ese método."),
        409 => ("Conflicto", "La operación choca con el estado actual."),
        413 => ("Petición demasiado grande", "El cuerpo de la petición es demasiado grande."),
        415 => ("Formato no admitido", "El cuerpo debe ser JSON."),
        503 => ("Servicio no disponible", "La base de datos no está disponible. Intenta de nuevo."),
        >= 500 => ("Error interno", "Ocurrió un error inesperado."),
        _ => ("Error", "No se pudo completar la petición.")
    };
}
