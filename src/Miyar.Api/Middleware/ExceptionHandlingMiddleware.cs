using System.Text.Encodings.Web;
using System.Text.Json;
using Miyar.Application.Localization;
using Miyar.Domain.Common;

namespace Miyar.Api.Middleware;

/// <summary>
/// Turns domain exceptions into HTTP responses in one place, in the language the caller asked
/// for. Exceptions carry a message key, so the same throw produces Arabic or English text
/// depending on Accept-Language.
/// </summary>
public class ExceptionHandlingMiddleware
{
    // Arabic must come back as Arabic, not as \u063A\u064A... escapes.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ILanguageContext language)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            await WriteAsync(context, exception, language.Current);
        }
    }

    private async Task WriteAsync(HttpContext context, Exception exception, Language language)
    {
        var (status, titleKey) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, MessageKeys.TitleValidation),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, MessageKeys.TitleUnauthorized),
            ForbiddenException => (StatusCodes.Status403Forbidden, MessageKeys.TitleForbidden),
            NotFoundException => (StatusCodes.Status404NotFound, MessageKeys.TitleNotFound),
            ConflictException => (StatusCodes.Status409Conflict, MessageKeys.TitleConflict),
            _ => (StatusCodes.Status500InternalServerError, MessageKeys.TitleServerError)
        };

        var isServerError = status == StatusCodes.Status500InternalServerError;

        if (isServerError)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogInformation("Request rejected with {Status}: {Key}", status,
                exception is MiyarException miyar ? miyar.MessageKey : exception.GetType().Name);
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

        var detail = exception is MiyarException known
            ? Messages.Get(known.MessageKey, language, known.Args.ToArray())
            : isServerError
                ? Messages.Get("error.unexpected", language)
                : exception.Message;

        var payload = new Dictionary<string, object?>
        {
            ["status"] = status,
            ["title"] = Messages.Get(titleKey, language),
            ["detail"] = detail,
            ["language"] = language.ToString().ToLowerInvariant(),
            ["correlationId"] = context.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var cid) ? cid : null
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
