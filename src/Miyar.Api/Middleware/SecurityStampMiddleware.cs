using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Miyar.Infrastructure.Identity;
using Miyar.Infrastructure.Persistence;

namespace Miyar.Api.Middleware;

/// <summary>
/// Checks every authenticated request against the account as it is right now: the account must
/// still exist, still be active, and still carry the security stamp the token was issued with.
/// Without this, deactivating an account or moving somebody to another department only takes
/// effect when their token expires, which used to be eight hours.
/// </summary>
public class SecurityStampMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityStampMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, MiyarDbContext db)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var idText = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var stamp = context.User.FindFirstValue(JwtTokenService.SecurityStampClaim);

            if (!int.TryParse(idText, out var userId) || string.IsNullOrEmpty(stamp))
            {
                await Reject(context, "token-missing-claims");
                return;
            }

            var account = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.IsActive, u.SecurityStamp })
                .FirstOrDefaultAsync(context.RequestAborted);

            if (account is null || !account.IsActive || !string.Equals(account.SecurityStamp, stamp, StringComparison.Ordinal))
            {
                await Reject(context, "stale-or-inactive-account");
                return;
            }
        }

        await _next(context);
    }

    private static async Task Reject(HttpContext context, string reason)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers["X-Token-Invalid"] = reason;
        await context.Response.WriteAsJsonAsync(new
        {
            status = 401,
            title = "انتهت الجلسة",
            detail = "الجلسة لم تعد صالحة. سجّل الدخول من جديد.",
            language = "ar"
        });
    }
}
