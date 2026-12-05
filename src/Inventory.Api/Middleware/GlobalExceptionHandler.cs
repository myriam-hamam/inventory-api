using Inventory.Application.Common;
using Inventory.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Inventory.Api.Middleware;

/// <summary>Turns exceptions into ProblemDetails. Unknown errors are logged but never leaked to the client.</summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title, detail) = Map(exception);

        if (status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                context.Request.Method, context.Request.Path);
        else
            logger.LogInformation("Request rejected with {Status}: {Detail}", status, detail);

        var factory = context.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateProblemDetails(context, status, title, detail: detail);

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", ct);
        return true;
    }

    private static (int Status, string Title, string Detail) Map(Exception exception) => exception switch
    {
        NotFoundException e => (StatusCodes.Status404NotFound, "Resource not found", e.Message),
        InsufficientStockException e => (StatusCodes.Status409Conflict, "Insufficient stock", e.Message),
        ConflictException e => (StatusCodes.Status409Conflict, "Conflict", e.Message),
        BadRequestException e => (StatusCodes.Status400BadRequest, "Bad request", e.Message),
        DomainException e => (StatusCodes.Status400BadRequest, "Invalid operation", e.Message),
        AuthenticationFailedException e => (StatusCodes.Status401Unauthorized, "Authentication failed", e.Message),
        BadHttpRequestException e => (e.StatusCode, "Bad request", "The request is malformed."),

        // Database-level safety nets for races the service checks can't fully prevent.
        DbUpdateConcurrencyException =>
            (StatusCodes.Status409Conflict, "Concurrent update", "The resource was changed by another request. Retry."),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
            (StatusCodes.Status409Conflict, "Conflict", "A record with the same unique value already exists."),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } =>
            (StatusCodes.Status409Conflict, "Conflict", "The record is referenced by other data."),

        _ => (StatusCodes.Status500InternalServerError, "Unexpected error", "An unexpected error occurred.")
    };
}
