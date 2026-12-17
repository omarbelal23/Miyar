using System.Diagnostics;
using Miyar.Application.Abstractions;

namespace Miyar.Api.Middleware;

/// <summary>
/// One log line per request: method, path, status, how long it took, and who asked.
/// The path is logged without the query string, and no body is logged, so a token or a
/// password can never end up in the log file.
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ICurrentUser currentUser)
    {
        var stopwatch = Stopwatch.StartNew();
        var statusCode = StatusCodes.Status200OK;

        try
        {
            await _next(context);
            statusCode = context.Response.StatusCode;
        }
        catch
        {
            // Only reached if an exception escaped the exception handler below this middleware.
            // Record it as a 500 and let it continue.
            statusCode = StatusCodes.Status500InternalServerError;
            throw;
        }
        finally
        {
            stopwatch.Stop();

            _logger.LogInformation(
                "{Method} {Path} -> {StatusCode} in {ElapsedMs} ms | user {UserId}",
                context.Request.Method,
                context.Request.Path.Value,
                statusCode,
                stopwatch.ElapsedMilliseconds,
                currentUser.UserId?.ToString() ?? "anonymous");
        }
    }
}
