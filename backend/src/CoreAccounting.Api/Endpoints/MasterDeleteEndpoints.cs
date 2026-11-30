using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

internal static class MasterDeleteEndpoints
{
    private static readonly HashSet<string> CoreTaxRuleCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "PPH_BADAN_UMUM", "PPH_UMKM_PP55", "PPN_UMUM"
    };

    private static readonly HashSet<string> StandardDepCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "KEL_1", "KEL_2", "KEL_3", "KEL_4", "BGN_PERM", "BGN_NON", "AMORT_1", "AMORT_2"
    };

    public static void MapMasterDeleteEndpoints(this RouteGroupBuilder group)
    {
        group.MapDelete("/tax-regulations/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);
            try
            {
                var entity = await db.TaxRegulations.Include(r => r.Brackets).FirstOrDefaultAsync(r => r.Id == id, ct);
                if (entity is null) return Results.NotFound();

                if (CoreTaxRuleCodes.Contains(entity.RuleCode))
                {
                    var sameCodeCount = await db.TaxRegulations.CountAsync(r => r.RuleCode == entity.RuleCode, ct);
                    if (sameCodeCount <= 1)
                        return Results.BadRequest(new { message = $"Regulasi inti terakhir untuk {entity.RuleCode} tidak dapat dihapus." });
                }

                db.TaxRegulations.Remove(entity);
                AddAudit(db, currentUser, "TAX_REGULATION_DELETED", "TaxRegulation", entity.Id, $"Hapus aturan pajak {entity.RuleCode} ({entity.EffectiveFrom})");
                await db.SaveChangesAsync(ct);
                return Results.NoContent();
            }
            finally
            {
                tenantContext.SetBypassRls(false);
            }
        });

        group.MapDelete("/depreciation-groups/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);
            try
            {
                var entity = await db.FiscalDepreciationGroups.FirstOrDefaultAsync(x => x.Id == id, ct);
                if (entity is null) return Results.NotFound();

                if (StandardDepCodes.Contains(entity.Code))
                    return Results.BadRequest(new { message = $"Kelompok penyusutan standar PMK ({entity.Code}) tidak dapat dihapus." });

                if (await db.FixedAssets.AnyAsync(a => a.DepreciationGroupId == id, ct))
                    return Results.BadRequest(new { message = "Kelompok penyusutan sudah dipakai pada data Aset Tetap dan tidak dapat dihapus." });

                db.FiscalDepreciationGroups.Remove(entity);
                AddAudit(db, currentUser, "DEPRECIATION_GROUP_DELETED", "FiscalDepreciationGroup", entity.Id, $"Hapus kelompok penyusutan {entity.Code} ({entity.NameId})");
                await db.SaveChangesAsync(ct);
                return Results.NoContent();
            }
            finally
            {
                tenantContext.SetBypassRls(false);
            }
        });

        group.MapDelete("/account-types/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);
            try
            {
                var entity = await db.AccountTypes.FirstOrDefaultAsync(x => x.Id == id, ct);
                if (entity is null) return Results.NotFound();

                if (entity.IsSystem)
                    return Results.BadRequest(new { message = $"Tipe akun sistem ({entity.Code}) tidak dapat dihapus." });

                if (await db.Accounts.AnyAsync(a => a.AccountTypeId == id, ct)
                    || await db.CoaTemplateItems.AnyAsync(i => i.AccountTypeCode == entity.Code, ct))
                    return Results.BadRequest(new { message = "Tipe akun masih dipakai oleh akun perusahaan atau template CoA." });

                db.AccountTypes.Remove(entity);
                AddAudit(db, currentUser, "ACCOUNT_TYPE_DELETED", "AccountType", entity.Id, $"Hapus tipe akun {entity.Code} ({entity.NameId})");
                await db.SaveChangesAsync(ct);
                return Results.NoContent();
            }
            finally
            {
                tenantContext.SetBypassRls(false);
            }
        });

        group.MapDelete("/spt-mappings/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);
            try
            {
                var entity = await db.SptAccountMappings.FirstOrDefaultAsync(x => x.Id == id, ct);
                if (entity is null) return Results.NotFound();

                if (await db.Accounts.AnyAsync(a => a.SptMappingId == id, ct)
                    || await db.CoaTemplateItems.AnyAsync(i => i.SptMappingCode == entity.Code, ct))
                    return Results.BadRequest(new { message = "Mapping SPT masih dipakai oleh akun perusahaan atau template CoA." });

                db.SptAccountMappings.Remove(entity);
                AddAudit(db, currentUser, "SPT_MAPPING_DELETED", "SptAccountMapping", entity.Id, $"Hapus mapping SPT {entity.Code} ({entity.NameId})");
                await db.SaveChangesAsync(ct);
                return Results.NoContent();
            }
            finally
            {
                tenantContext.SetBypassRls(false);
            }
        });
    }

    private static void AddAudit(CoreAccountingDbContext db, ICurrentUserService user, string action, string entityName, Guid entityId, string summary) =>
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CompanyId = null,
            UserId = user.UserId,
            ActorName = user.FullName,
            ActorOrigin = user.OriginType,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString(),
            Summary = summary,
            CreatedAt = DateTimeOffset.UtcNow
        });
}
