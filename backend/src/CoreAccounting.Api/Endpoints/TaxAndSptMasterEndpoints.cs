using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class TaxAndSptMasterEndpoints
{
    private static readonly HashSet<string> StandardDepCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "KEL_1", "KEL_2", "KEL_3", "KEL_4", "BGN_PERM", "BGN_NON", "AMORT_1", "AMORT_2"
    };

    public static void MapTaxAndSptMasterEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/masters").RequireAuthorization();

        group.MapGet("/tax-regulations", async (
            DateOnly? asOfDate, ICurrentUserService currentUser, CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            tenantContext.SetBypassRls(true);

            IQueryable<TaxRegulation> query = db.TaxRegulations.Include(r => r.Brackets);
            if (asOfDate.HasValue)
            {
                var d = asOfDate.Value;
                query = query.Where(r => r.EffectiveFrom <= d && (r.EffectiveTo == null || r.EffectiveTo >= d));
            }

            var list = await query.OrderBy(r => r.RuleCode).ThenByDescending(r => r.EffectiveFrom).ToListAsync(ct);
            return Results.Ok(list.Select(ToRegulationDto).ToList());
        });

        group.MapPost("/tax-regulations", async (
            CreateTaxRegulationRequest req, ICurrentUserService currentUser, CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);

            var ruleCode = req.RuleCode.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(ruleCode) || string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "RuleCode dan Nama Regulasi wajib diisi." });

            if (req.EffectiveTo.HasValue && req.EffectiveTo.Value < req.EffectiveFrom)
                return Results.BadRequest(new { message = "Tanggal berlaku s/d tidak boleh lebih awal dari tanggal mulai." });

            if (await db.TaxRegulations.AnyAsync(r => r.RuleCode == ruleCode && r.EffectiveFrom == req.EffectiveFrom, ct))
                return Results.Conflict(new { message = $"Regulasi {ruleCode} pada tanggal {req.EffectiveFrom} sudah terdaftar." });

            var priorOpen = await db.TaxRegulations
                .Where(r => r.RuleCode == ruleCode && r.EffectiveTo == null && r.EffectiveFrom < req.EffectiveFrom)
                .ToListAsync(ct);
            foreach (var oldRule in priorOpen) oldRule.EffectiveTo = req.EffectiveFrom.AddDays(-1);

            var now = DateTimeOffset.UtcNow;
            var entity = new TaxRegulation
            {
                Id = Guid.NewGuid(),
                RuleCode = ruleCode,
                NameId = req.NameId.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim(),
                RegulationRef = req.RegulationRef.Trim(),
                EffectiveFrom = req.EffectiveFrom,
                EffectiveTo = req.EffectiveTo,
                StandardRatePercent = req.StandardRatePercent,
                SmallTurnoverLimit = req.SmallTurnoverLimit,
                FacilityTurnoverCap = req.FacilityTurnoverCap,
                FacilityDiscountPercent = req.FacilityDiscountPercent,
                DppFactorNumerator = req.DppFactorNumerator <= 0 ? 1 : req.DppFactorNumerator,
                DppFactorDenominator = req.DppFactorDenominator <= 0 ? 1 : req.DppFactorDenominator,
                PkpRoundingUnit = req.PkpRoundingUnit <= 0 ? 1m : req.PkpRoundingUnit,
                Notes = req.Notes?.Trim(),
                CreatedAt = now,
                Brackets = req.Brackets?.Select(b => new TaxRateBracket
                {
                    Id = Guid.NewGuid(), TierOrder = b.TierOrder, MinAmount = b.MinAmount, MaxAmount = b.MaxAmount, RatePercent = b.RatePercent
                }).ToList() ?? []
            };

            db.TaxRegulations.Add(entity);
            AddAudit(db, currentUser, "TAX_REGULATION_CREATED", "TaxRegulation", entity.Id, $"Tambah aturan pajak {entity.RuleCode} ({entity.EffectiveFrom})", now);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/masters/tax-regulations/{entity.Id}", ToRegulationDto(entity));
        });

        group.MapPut("/tax-regulations/{id:guid}", async (
            Guid id, UpdateTaxRegulationRequest req, ICurrentUserService currentUser, CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);

            var entity = await db.TaxRegulations.Include(r => r.Brackets).FirstOrDefaultAsync(r => r.Id == id, ct);
            if (entity is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Nama Regulasi wajib diisi." });
            if (req.EffectiveTo.HasValue && req.EffectiveTo.Value < req.EffectiveFrom)
                return Results.BadRequest(new { message = "Tanggal berlaku s/d tidak boleh lebih awal dari tanggal mulai." });

            entity.NameId = req.NameId.Trim();
            entity.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim();
            entity.RegulationRef = req.RegulationRef.Trim();
            entity.EffectiveFrom = req.EffectiveFrom;
            entity.EffectiveTo = req.EffectiveTo;
            entity.StandardRatePercent = req.StandardRatePercent;
            entity.SmallTurnoverLimit = req.SmallTurnoverLimit;
            entity.FacilityTurnoverCap = req.FacilityTurnoverCap;
            entity.FacilityDiscountPercent = req.FacilityDiscountPercent;
            entity.DppFactorNumerator = req.DppFactorNumerator <= 0 ? 1 : req.DppFactorNumerator;
            entity.DppFactorDenominator = req.DppFactorDenominator <= 0 ? 1 : req.DppFactorDenominator;
            entity.PkpRoundingUnit = req.PkpRoundingUnit <= 0 ? 1m : req.PkpRoundingUnit;
            entity.Notes = req.Notes?.Trim();
            if (entity.Brackets.Count == 1) entity.Brackets.First().RatePercent = req.StandardRatePercent;

            AddAudit(db, currentUser, "TAX_REGULATION_UPDATED", "TaxRegulation", entity.Id, $"Perbarui aturan pajak {entity.RuleCode} ({entity.RegulationRef})", DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToRegulationDto(entity));
        });

        group.MapGet("/depreciation-groups", async (
            ICurrentUserService currentUser, CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            tenantContext.SetBypassRls(true);

            var list = await db.FiscalDepreciationGroups
                .OrderBy(x => x.AssetKind).ThenBy(x => x.UsefulLifeYears)
                .Select(x => new FiscalDepreciationGroupDto(
                    x.Id, x.Code, x.NameId, x.NameZh, x.AssetKind, x.UsefulLifeYears,
                    x.StraightLineRatePercent, x.DecliningBalanceRatePercent,
                    x.EffectiveFrom, x.EffectiveTo, x.RegulationRef))
                .ToListAsync(ct);
            return Results.Ok(list);
        });

        group.MapPost("/depreciation-groups", async (
            SaveDepreciationGroupRequest req, ICurrentUserService currentUser, CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);

            var code = req.Code.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Kode dan nama kelompok penyusutan wajib diisi." });
            if (req.UsefulLifeYears is < 1 or > 50)
                return Results.BadRequest(new { message = "Masa manfaat harus antara 1 s/d 50 tahun." });
            if (await db.FiscalDepreciationGroups.AnyAsync(x => x.Code == code, ct))
                return Results.Conflict(new { message = $"Kode kelompok penyusutan {code} sudah terdaftar." });

            var slRate = req.StraightLineRatePercent is > 0m and <= 100m
                ? Math.Round(req.StraightLineRatePercent.Value, 4, MidpointRounding.AwayFromZero)
                : Math.Round(100m / req.UsefulLifeYears, 4, MidpointRounding.AwayFromZero);
            decimal? dbRate = req.AssetKind == DepreciationAssetKind.Building
                ? null
                : (req.DecliningBalanceRatePercent is > 0m and <= 100m ? Math.Round(req.DecliningBalanceRatePercent.Value, 4, MidpointRounding.AwayFromZero) : null);

            var entity = new FiscalDepreciationGroup
            {
                Id = Guid.NewGuid(), Code = code, NameId = req.NameId.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim(),
                AssetKind = req.AssetKind, UsefulLifeYears = req.UsefulLifeYears,
                StraightLineRatePercent = slRate, DecliningBalanceRatePercent = dbRate,
                EffectiveFrom = req.EffectiveFrom, EffectiveTo = req.EffectiveTo,
                RegulationRef = string.IsNullOrWhiteSpace(req.RegulationRef) ? "PMK No. 72 Tahun 2023" : req.RegulationRef.Trim()
            };

            db.FiscalDepreciationGroups.Add(entity);
            AddAudit(db, currentUser, "DEPRECIATION_GROUP_CREATED", "FiscalDepreciationGroup", entity.Id, $"Tambah kelompok penyusutan {entity.Code} ({entity.UsefulLifeYears} thn)", DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/masters/depreciation-groups/{entity.Id}", ToDepGroupDto(entity));
        });

        group.MapPut("/depreciation-groups/{id:guid}", async (
            Guid id, SaveDepreciationGroupRequest req, ICurrentUserService currentUser, CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);

            var entity = await db.FiscalDepreciationGroups.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Nama kelompok penyusutan wajib diisi." });

            var hasEntries = await db.AssetDepreciationEntries.AnyAsync(e => e.FixedAsset!.DepreciationGroupId == id, ct);
            var lockStructure = StandardDepCodes.Contains(entity.Code) || hasEntries;
            if (!lockStructure)
            {
                if (req.UsefulLifeYears is < 1 or > 50)
                    return Results.BadRequest(new { message = "Masa manfaat harus antara 1 s/d 50 tahun." });
                entity.AssetKind = req.AssetKind;
                entity.UsefulLifeYears = req.UsefulLifeYears;
                entity.StraightLineRatePercent = req.StraightLineRatePercent is > 0m and <= 100m
                    ? Math.Round(req.StraightLineRatePercent.Value, 4, MidpointRounding.AwayFromZero)
                    : Math.Round(100m / req.UsefulLifeYears, 4, MidpointRounding.AwayFromZero);
                entity.DecliningBalanceRatePercent = req.AssetKind == DepreciationAssetKind.Building
                    ? null
                    : (req.DecliningBalanceRatePercent is > 0m and <= 100m ? Math.Round(req.DecliningBalanceRatePercent.Value, 4, MidpointRounding.AwayFromZero) : null);
            }

            entity.NameId = req.NameId.Trim();
            entity.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim();
            entity.EffectiveFrom = req.EffectiveFrom;
            entity.EffectiveTo = req.EffectiveTo;
            entity.RegulationRef = string.IsNullOrWhiteSpace(req.RegulationRef) ? entity.RegulationRef : req.RegulationRef.Trim();

            AddAudit(db, currentUser, "DEPRECIATION_GROUP_UPDATED", "FiscalDepreciationGroup", entity.Id, $"Perbarui kelompok penyusutan {entity.Code}", DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToDepGroupDto(entity));
        });
    }

    private static void AddAudit(CoreAccountingDbContext db, ICurrentUserService user, string action, string entityName, Guid entityId, string summary, DateTimeOffset now) =>
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(), CompanyId = null, UserId = user.UserId,
            ActorName = user.FullName, ActorOrigin = user.OriginType,
            Action = action, EntityName = entityName, EntityId = entityId.ToString(), Summary = summary, CreatedAt = now
        });

    private static TaxRegulationDto ToRegulationDto(TaxRegulation r) => new(
        r.Id, r.RuleCode, r.NameId, r.NameZh, r.RegulationRef, r.EffectiveFrom, r.EffectiveTo,
        r.StandardRatePercent, r.SmallTurnoverLimit, r.FacilityTurnoverCap, r.FacilityDiscountPercent,
        r.DppFactorNumerator, r.DppFactorDenominator, r.PkpRoundingUnit, r.Notes,
        r.Brackets.OrderBy(b => b.TierOrder).Select(b => new TaxRateBracketDto(b.Id, b.TierOrder, b.MinAmount, b.MaxAmount, b.RatePercent)).ToList());

    private static FiscalDepreciationGroupDto ToDepGroupDto(FiscalDepreciationGroup x) => new(
        x.Id, x.Code, x.NameId, x.NameZh, x.AssetKind, x.UsefulLifeYears,
        x.StraightLineRatePercent, x.DecliningBalanceRatePercent,
        x.EffectiveFrom, x.EffectiveTo, x.RegulationRef);
}
