using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class MasterDataEndpoints
{
    public static void MapMasterDataEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/masters").RequireAuthorization();

        group.MapGet("/account-types", async (
            bool? includeInactive,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            tenantContext.SetBypassRls(true);
            var query = db.AccountTypes.AsQueryable();
            if (includeInactive != true) query = query.Where(x => x.IsActive);

            var list = await query
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code)
                .Select(x => ToAccountTypeDto(x))
                .ToListAsync(ct);
            return Results.Ok(list);
        });

        group.MapPost("/account-types", async (
            CreateAccountTypeRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var code = req.Code.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Kode dan nama tipe akun wajib diisi." });

            if (!IsValidSectionForPosition(req.ReportPosition, req.ReportSection))
                return Results.BadRequest(new { message = "Seksi laporan tidak sesuai dengan posisi Neraca atau Laba Rugi." });

            if (await db.AccountTypes.AnyAsync(x => x.Code == code, ct))
                return Results.Conflict(new { message = $"Kode tipe akun {code} sudah ada." });

            var entity = new AccountType
            {
                Id = Guid.NewGuid(),
                Code = code,
                NameId = req.NameId.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim(),
                NormalBalance = req.NormalBalance,
                ReportPosition = req.ReportPosition,
                ReportSection = req.ReportSection,
                DefaultFiscalCategory = req.DefaultFiscalCategory,
                SortOrder = req.SortOrder,
                IsSystem = false,
                IsActive = true
            };

            var now = DateTimeOffset.UtcNow;
            db.AccountTypes.Add(entity);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = null,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "ACCOUNT_TYPE_CREATED",
                EntityName = "AccountType",
                EntityId = entity.Id.ToString(),
                Summary = $"Tambah tipe akun {entity.Code} ({entity.NameId}) -> {entity.ReportSection}",
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/masters/account-types/{entity.Id}", ToAccountTypeDto(entity));
        });

        group.MapPut("/account-types/{id:guid}", async (
            Guid id,
            UpdateAccountTypeRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var entity = await db.AccountTypes.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity is null) return Results.NotFound();

            if (string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Nama tipe akun wajib diisi." });

            if (!entity.IsSystem)
            {
                if (!IsValidSectionForPosition(req.ReportPosition, req.ReportSection))
                    return Results.BadRequest(new { message = "Seksi laporan tidak sesuai dengan posisi Neraca atau Laba Rugi." });

                var inUse = await db.Accounts.AnyAsync(a => a.AccountTypeId == id, ct);
                if (inUse && (req.ReportPosition != entity.ReportPosition || req.NormalBalance != entity.NormalBalance))
                {
                    return Results.BadRequest(new
                    {
                        message = "Posisi laporan dan saldo normal tidak dapat diubah karena tipe akun sudah dipakai pada akun perusahaan."
                    });
                }

                entity.NormalBalance = req.NormalBalance;
                entity.ReportPosition = req.ReportPosition;
                entity.ReportSection = req.ReportSection;
                entity.IsActive = req.IsActive;
            }

            entity.NameId = req.NameId.Trim();
            entity.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim();
            entity.DefaultFiscalCategory = req.DefaultFiscalCategory;
            entity.SortOrder = req.SortOrder;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = null,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "ACCOUNT_TYPE_UPDATED",
                EntityName = "AccountType",
                EntityId = entity.Id.ToString(),
                Summary = $"Perbarui tipe akun {entity.Code} ({entity.NameId})",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);

            return Results.Ok(ToAccountTypeDto(entity));
        });

        group.MapGet("/coa-templates", async (
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var list = await db.CoaTemplates
                .Include(x => x.Items)
                .OrderBy(x => x.IndustryType)
                .Select(x => new CoaTemplateSummaryDto(
                    x.Id, x.Code, x.NameId, x.NameZh, x.IndustryType,
                    x.DescriptionId, x.DescriptionZh, x.Items.Count))
                .ToListAsync(ct);
            return Results.Ok(list);
        });

        group.MapGet("/spt-mappings", async (
            ICurrentUserService currentUser, CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            tenantContext.SetBypassRls(true);

            var list = await db.SptAccountMappings
                .OrderBy(x => x.SortOrder).ThenBy(x => x.Code)
                .Select(x => new SptAccountMappingDto(x.Id, x.Code, x.NameId, x.NameZh, x.ReportPosition, x.SortOrder))
                .ToListAsync(ct);
            return Results.Ok(list);
        });

        group.MapPost("/spt-mappings", async (
            SaveSptMappingRequest req, ICurrentUserService currentUser, CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);

            var code = req.Code.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Kode dan nama mapping SPT wajib diisi." });
            if (await db.SptAccountMappings.AnyAsync(x => x.Code == code, ct))
                return Results.Conflict(new { message = $"Kode mapping SPT {code} sudah ada." });

            var entity = new SptAccountMapping
            {
                Id = Guid.NewGuid(), Code = code, NameId = req.NameId.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim(),
                ReportPosition = req.ReportPosition, SortOrder = req.SortOrder
            };
            db.SptAccountMappings.Add(entity);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(), CompanyId = null, UserId = currentUser.UserId,
                ActorName = currentUser.FullName, ActorOrigin = currentUser.OriginType,
                Action = "SPT_MAPPING_CREATED", EntityName = "SptAccountMapping", EntityId = entity.Id.ToString(),
                Summary = $"Tambah mapping SPT {entity.Code} ({entity.NameId})", CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/masters/spt-mappings/{entity.Id}", new SptAccountMappingDto(entity.Id, entity.Code, entity.NameId, entity.NameZh, entity.ReportPosition, entity.SortOrder));
        });

        group.MapPut("/spt-mappings/{id:guid}", async (
            Guid id, SaveSptMappingRequest req, ICurrentUserService currentUser, CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);

            var entity = await db.SptAccountMappings.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity is null) return Results.NotFound();
            var code = req.Code.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Kode dan nama mapping SPT wajib diisi." });
            if (code != entity.Code && await db.SptAccountMappings.AnyAsync(x => x.Code == code && x.Id != id, ct))
                return Results.Conflict(new { message = $"Kode mapping SPT {code} sudah dipakai." });

            entity.Code = code;
            entity.NameId = req.NameId.Trim();
            entity.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim();
            entity.ReportPosition = req.ReportPosition;
            entity.SortOrder = req.SortOrder;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(), CompanyId = null, UserId = currentUser.UserId,
                ActorName = currentUser.FullName, ActorOrigin = currentUser.OriginType,
                Action = "SPT_MAPPING_UPDATED", EntityName = "SptAccountMapping", EntityId = entity.Id.ToString(),
                Summary = $"Perbarui mapping SPT {entity.Code} ({entity.NameId})", CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new SptAccountMappingDto(entity.Id, entity.Code, entity.NameId, entity.NameZh, entity.ReportPosition, entity.SortOrder));
        });

        group.MapMasterDeleteEndpoints();
        group.MapCoaTemplateCrudEndpoints();
    }

    private static bool IsValidSectionForPosition(ReportPosition pos, ReportSection sec) => pos switch
    {
        ReportPosition.BalanceSheet => sec is ReportSection.CurrentAsset or ReportSection.FixedAsset
            or ReportSection.ContraAsset or ReportSection.CurrentLiability or ReportSection.LongTermLiability
            or ReportSection.Equity or ReportSection.ContraEquity,
        ReportPosition.IncomeStatement => sec is ReportSection.OperatingRevenue or ReportSection.CogsPurchase
            or ReportSection.CogsDirect or ReportSection.CogsRawMaterial or ReportSection.CogsDirectLabor
            or ReportSection.CogsOverhead or ReportSection.SellingExpense or ReportSection.GeneralAdminExpense
            or ReportSection.OtherIncome or ReportSection.OtherExpense or ReportSection.IncomeTaxExpense,
        _ => false
    };

    private static AccountTypeDto ToAccountTypeDto(AccountType x) => new(
        x.Id, x.Code, x.NameId, x.NameZh, x.NormalBalance, x.ReportPosition,
        x.ReportSection, x.DefaultFiscalCategory, x.SortOrder, x.IsSystem, x.IsActive);
}
