using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.Sqlite;
using TiendaMascotas.Core;

namespace TiendaMascotas.Api.Middleware;

/// <summary>Convierte las excepciones en ProblemDetails. El detalle técnico solo va al registro.</summary>
public class ErrorHandler(IProblemDetailsService problems, ILogger<ErrorHandler> logger) : IExceptionHandler
{
    // Códigos de SQLite: ocupada, bloqueada, solo lectura, error de disco, dañada, llena, no se abre y no es una base.
    private static readonly HashSet<int> Unavailable = [5, 6, 8, 10, 11, 13, 14, 26];

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception error, CancellationToken cancellation)
    {
        var (status, detail) = Describe(error);
        if (status >= StatusCodes.Status500InternalServerError)
            logger.LogError(error, "Error {Status} en {Method} {Path}", status, context.Request.Method, context.Request.Path);

        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = status, Detail = detail }
        });
    }

    private static (int Status, string? Detail) Describe(Exception error) => error switch
    {
        NotFoundException => (StatusCodes.Status404NotFound, error.Message),
        ConflictException => (StatusCodes.Status409Conflict, error.Message),
        BusinessException => (StatusCodes.Status400BadRequest, error.Message),
        SqliteException sqlite when Unavailable.Contains(sqlite.SqliteErrorCode) =>
            (StatusCodes.Status503ServiceUnavailable, null),
        BadHttpRequestException request => (request.StatusCode, null),
        _ => (StatusCodes.Status500InternalServerError, null)
    };
}
