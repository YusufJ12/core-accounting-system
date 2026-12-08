using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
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
            await db.Database.CloseConnectionAsync();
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

        // Enforce access check BEFORE existence check for non-supervisors to prevent company UUID enumeration.
        if (!currentUser.IsInternalSupervisor)
        {
            var hasAccess = await db.UserCompanyAccesses
                .AsNoTracking()
                .AnyAsync(
                    a => a.UserId == currentUser.UserId
                        && a.CompanyId == companyId
                        && a.Company != null
                        && a.Company.IsActive,
                    context.RequestAborted);

            if (!hasAccess && currentUser.OriginType == UserOriginType.InternalFirm)
            {
                var hasAll = await JournalAccountingService.HasAllCompaniesAccessAsync(db, currentUser.UserId, context.RequestAborted);
                if (hasAll)
                {
                    hasAccess = await db.Companies.AsNoTracking()
                        .AnyAsync(c => c.Id == companyId && c.IsActive, context.RequestAborted);
                }
            }

            if (!hasAccess)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { message = "Anda tidak memiliki hak akses ke perusahaan ini." });
                return;
            }
        }
        else
        {
            var companyExists = await db.Companies
                .AsNoTracking()
                .AnyAsync(c => c.Id == companyId && c.IsActive, context.RequestAborted);

            if (!companyExists)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsJsonAsync(new { message = "Perusahaan tidak ditemukan." });
                return;
            }
        }

        // Bind exact tenant context under coreacc_app role before executing downstream queries.
        tenantContext.SetCompany(companyId);
        await db.Database.CloseConnectionAsync();

        await next(context);
    }
}
