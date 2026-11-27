using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Security;

public sealed class TenantContextMiddleware(RequestDelegate next)
{
    private static readonly string[] TenantScopedPrefixes =
    [
        "/api/periods",
        "/api/audit-logs",
        "/api/accounts",
        "/api/projects",
        "/api/opening-balances",
        "/api/journals",
        "/api/worksheets",
        "/api/imports",
        "/api/reports",
        "/api/inventory-closings",
        "/api/fixed-assets",
        "/api/tax-worksheets",
        "/api/exports"
    ];

    public async Task InvokeAsync(
        HttpContext context,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        CoreAccountingDbContext db)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        var requiresTenant = TenantScopedPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));

        if (!requiresTenant)
        {
            tenantContext.SetBypassRls(true);
            await next(context);
            return;
        }

        if (!currentUser.IsAuthenticated || currentUser.UserId == Guid.Empty)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var headerVal = context.Request.Headers["X-Company-Id"].FirstOrDefault();
        if (!Guid.TryParse(headerVal, out var companyId))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { message = "Header X-Company-Id wajib diisi dengan UUID perusahaan yang valid." });
            return;
        }

        tenantContext.SetBypassRls(true);
        var companyExists = await db.Companies.AnyAsync(c => c.Id == companyId && c.IsActive);
        if (!companyExists)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(new { message = "Perusahaan tidak ditemukan." });
            return;
        }

        if (!currentUser.IsInternalSupervisor)
        {
            var hasAccess = await db.UserCompanyAccesses
                .AnyAsync(a => a.UserId == currentUser.UserId && a.CompanyId == companyId);

            if (!hasAccess)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { message = "Anda tidak memiliki hak akses ke perusahaan ini." });
                return;
            }
        }

        // Reset connection or set exact tenant context before executing downstream queries
        tenantContext.SetCompany(companyId);
        await db.Database.CloseConnectionAsync();

        await next(context);
    }
}
