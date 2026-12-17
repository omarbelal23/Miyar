using System.Text.Json;
using Miyar.Domain.Common;

namespace Miyar.Api.Middleware;

/// <summary>
/// Turns domain exceptions into HTTP responses in one place, so no controller needs a try/catch
/// and no exception type leaks a stack trace to the client.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            await WriteAsync(context, exception);
        }
    }

    private async Task WriteAsync(HttpContext context, Exception exception)
    {
        var (status, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Validation failed"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogInformation("Request rejected with {Status}: {Message}", status, exception.Message);
        }

        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";

        // Clear() drops the headers too, including the correlation id. Put it back, so a failed
        // request can still be matched to its log lines by the client or by support.
        if (context.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var correlationId) &&
            correlationId is string id)
        {
            context.Response.Headers[CorrelationIdMiddleware.HeaderName] = id;
        }

        var payload = new Dictionary<string, object?>
        {
            ["status"] = status,
            ["title"] = title,
            ["detail"] = status == StatusCodes.Status500InternalServerError
                ? "An unexpected error happened. Please contact the administrator."
                : exception.Message
        };

        if (exception is ValidationException validation && validation.Errors.Count > 0)
        {
            payload["errors"] = validation.Errors;
        }

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
