namespace Miyar.Api.Middleware;

/// <summary>
/// Gives every request one id and puts it on every log line and on the response.
/// If the caller already sent an id (a gateway or the frontend), that id is kept,
/// so one click in the browser can be followed across systems.
/// </summary>
public class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CorrelationId";

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);

        context.Items[ItemKey] = correlationId;

        // Set before the pipeline runs, so the id is on the response even when something
        // downstream answers early (401, 403) or throws.
        context.Response.Headers[HeaderName] = correlationId;

        // A formatted scope (not a dictionary) so every logging provider renders it as
        // "CorrelationId:<value>" on the same line as the message.
        using (_logger.BeginScope("CorrelationId:{CorrelationId}", correlationId))
        {
            await _next(context);
        }
    }

    private static string ResolveCorrelationId(HttpContext context)
    {
        var incoming = context.Request.Headers[HeaderName].ToString();

        // Only accept a sane value from outside: a header is user input.
        if (!string.IsNullOrWhiteSpace(incoming) && incoming.Length <= 64)
        {
            return incoming.Trim();
        }

        return Guid.NewGuid().ToString("N");
    }
}
