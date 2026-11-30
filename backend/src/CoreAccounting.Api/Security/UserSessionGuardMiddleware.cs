using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Security;

public sealed class UserSessionGuardMiddleware(RequestDelegate next)
{
    private static readonly string[] ExemptPrefixes =
    [
        "/api/health",
        "/api/auth/login",
        "/api/system-settings/public",
        "/api/system-settings/favicon"
    ];

    public async Task InvokeAsync(
        HttpContext context,
        ICurrentUserService currentUser,
        IUserSessionCache sessionCache,
        CoreAccountingDbContext db)
    {
        if (!currentUser.IsAuthenticated)
        {
            await next(context);
            return;
        }

        var path = context.Request.Path.Value ?? string.Empty;
        if (ExemptPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            await next(context);
            return;
        }

        if (currentUser.UserId == Guid.Empty || currentUser.TokenVersion <= 0)
        {
            await RejectUnauthorizedAsync(context);
            return;
        }

        if (!sessionCache.TryGet(currentUser.UserId, out var state))
        {
            state = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == currentUser.UserId)
                .Select(u => new LiveUserSessionState(
                    u.IsActive,
                    u.OriginType,
                    u.SystemRole,
                    u.TokenVersion))
                .FirstOrDefaultAsync(context.RequestAborted);

            if (state is not null)
            {
                sessionCache.Set(currentUser.UserId, state);
            }
        }

        var isValid = state is not null
            && state.IsActive
            && state.TokenVersion == currentUser.TokenVersion
            && state.OriginType == currentUser.OriginType
            && state.SystemRole == currentUser.SystemRole;

        if (!isValid)
        {
            await RejectUnauthorizedAsync(context);
            return;
        }

        await next(context);
    }

    private static async Task RejectUnauthorizedAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new
        {
            message = "Sesi Anda tidak valid atau telah diakhiri. Silakan login kembali."
        });
    }
}
