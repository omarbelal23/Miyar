using System.Diagnostics;
using Miyar.Application.Abstractions;

namespace Miyar.Api.Middleware;

/// <summary>
/// One log line per request: method, path, status, how long it took, and who asked.
/// The path is logged without the query string, and no body is logged, so a token or a
/// password can never end up in the log file.
///
/// Failures also go to a file beside the backups. The console on this host is not kept, so a
/// request that failed on somebody's phone left no trace anywhere: the only evidence was their
/// memory of a red box. A 5xx, or a request that took longer than two seconds, now writes one
/// line to data/logs/api-YYYYMMDD.log with the correlation id, so the next report can be answered
/// with the status code that produced it instead of a guess.
/// </summary>
public class RequestLoggingMiddleware
{
    private static readonly SemaphoreSlim FileLock = new(1, 1);
    private const long MaxLogBytes = 2 * 1024 * 1024;
    private const int SlowRequestMs = 2000;

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;
    private readonly string _logDirectory;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger,
        IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _logDirectory = Path.Combine(environment.ContentRootPath, "data", "logs");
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

            var elapsed = stopwatch.ElapsedMilliseconds;
            var path = context.Request.Path.Value ?? "/";

            _logger.LogInformation(
                "{Method} {Path} -> {StatusCode} in {ElapsedMs} ms | user {UserId}",
                context.Request.Method,
                path,
                statusCode,
                elapsed,
                currentUser.UserId?.ToString() ?? "anonymous");

            if (statusCode >= 500 || elapsed > SlowRequestMs)
            {
                var correlationId = context.Response.Headers["X-Correlation-ID"].ToString();
                var line = string.Join('\t',
                    DateTime.UtcNow.ToString("O"),
                    context.Request.Method,
                    path,
                    statusCode.ToString(),
                    $"{elapsed}ms",
                    currentUser.UserId?.ToString() ?? "anonymous",
                    correlationId,
                    context.Request.Headers.UserAgent.ToString());

                await AppendAsync(line);
            }
        }
    }

    private async Task AppendAsync(string line)
    {
        if (!await FileLock.WaitAsync(0))
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(_logDirectory);
            var file = Path.Combine(_logDirectory, $"api-{DateTime.Now:yyyyMMdd}.log");

            if (File.Exists(file) && new FileInfo(file).Length > MaxLogBytes)
            {
                return;
            }

            await File.AppendAllTextAsync(file, line + Environment.NewLine);
        }
        catch
        {
            // A log that cannot be written must never break the request that produced it.
        }
        finally
        {
            FileLock.Release();
        }
    }
}
