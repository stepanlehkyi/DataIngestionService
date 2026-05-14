using DataIngestionService.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DataIngestionService.Infrastructure;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is DomainValidationException vex)
        {
            logger.LogWarning(exception, "Domain validation failed");
            await WriteProblemAsync(httpContext, StatusCodes.Status400BadRequest, "Validation failed", vex.Errors, cancellationToken);
            return true;
        }

        logger.LogError(exception, "Unhandled exception");
        await WriteProblemAsync(
            httpContext,
            StatusCodes.Status500InternalServerError,
            "An unexpected error occurred.",
            null,
            cancellationToken);
        return true;
    }

    private static async Task WriteProblemAsync(
        HttpContext httpContext,
        int status,
        string title,
        IReadOnlyList<string>? errors,
        CancellationToken cancellationToken)
    {
        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = errors is { Count: > 0 } ? string.Join("; ", errors) : null,
            Instance = httpContext.Request.Path
        };

        if (errors is not null)
            problem.Extensions["errors"] = errors;

        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
    }
}
