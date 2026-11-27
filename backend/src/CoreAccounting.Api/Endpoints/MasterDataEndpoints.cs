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
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            tenantContext.SetBypassRls(true);
            var list = await db.AccountTypes
                .Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .Select(x => new AccountTypeDto(
                    x.Id, x.Code, x.NameId, x.NameZh, x.NormalBalance, x.ReportPosition,
                    x.ReportSection, x.DefaultFiscalCategory, x.SortOrder, x.IsSystem, x.IsActive))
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

            db.AccountTypes.Add(entity);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/masters/account-types/{entity.Id}", new AccountTypeDto(
                entity.Id, entity.Code, entity.NameId, entity.NameZh, entity.NormalBalance,
                entity.ReportPosition, entity.ReportSection, entity.DefaultFiscalCategory,
                entity.SortOrder, entity.IsSystem, entity.IsActive));
        });

        group.MapGet("/tax-regulations", async (
            DateOnly? asOfDate,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            IQueryable<TaxRegulation> query = db.TaxRegulations.Include(r => r.Brackets);

            if (asOfDate.HasValue)
            {
                var d = asOfDate.Value;
                query = query.Where(r => r.EffectiveFrom <= d && (r.EffectiveTo == null || r.EffectiveTo >= d));
            }

            var list = await query
                .OrderBy(r => r.RuleCode)
                .ThenByDescending(r => r.EffectiveFrom)
                .ToListAsync(ct);

            var result = list.Select(r => new TaxRegulationDto(
                r.Id, r.RuleCode, r.NameId, r.NameZh, r.RegulationRef, r.EffectiveFrom, r.EffectiveTo,
                r.StandardRatePercent, r.SmallTurnoverLimit, r.FacilityTurnoverCap, r.FacilityDiscountPercent,
                r.DppFactorNumerator, r.DppFactorDenominator, r.PkpRoundingUnit, r.Notes,
                r.Brackets.OrderBy(b => b.TierOrder)
                    .Select(b => new TaxRateBracketDto(b.Id, b.TierOrder, b.MinAmount, b.MaxAmount, b.RatePercent))
                    .ToList()
            )).ToList();

            return Results.Ok(result);
        });

        group.MapPost("/tax-regulations", async (
            CreateTaxRegulationRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var ruleCode = req.RuleCode.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(ruleCode) || string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "RuleCode dan Nama Regulasi wajib diisi." });

            if (await db.TaxRegulations.AnyAsync(r => r.RuleCode == ruleCode && r.EffectiveFrom == req.EffectiveFrom, ct))
                return Results.Conflict(new { message = $"Regulasi {ruleCode} pada tanggal {req.EffectiveFrom} sudah terdaftar." });

            // Automatically close any open-ended older version of the same RuleCode
            var priorOpen = await db.TaxRegulations
                .Where(r => r.RuleCode == ruleCode && r.EffectiveTo == null && r.EffectiveFrom < req.EffectiveFrom)
                .ToListAsync(ct);

            foreach (var oldRule in priorOpen)
            {
                oldRule.EffectiveTo = req.EffectiveFrom.AddDays(-1);
            }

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
                CreatedAt = DateTimeOffset.UtcNow,
                Brackets = req.Brackets?.Select(b => new TaxRateBracket
                {
                    Id = Guid.NewGuid(),
                    TierOrder = b.TierOrder,
                    MinAmount = b.MinAmount,
                    MaxAmount = b.MaxAmount,
                    RatePercent = b.RatePercent
                }).ToList() ?? []
            };

            db.TaxRegulations.Add(entity);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/masters/tax-regulations/{entity.Id}", new TaxRegulationDto(
                entity.Id, entity.RuleCode, entity.NameId, entity.NameZh, entity.RegulationRef,
                entity.EffectiveFrom, entity.EffectiveTo, entity.StandardRatePercent,
                entity.SmallTurnoverLimit, entity.FacilityTurnoverCap, entity.FacilityDiscountPercent,
                entity.DppFactorNumerator, entity.DppFactorDenominator, entity.PkpRoundingUnit, entity.Notes,
                entity.Brackets.Select(b => new TaxRateBracketDto(b.Id, b.TierOrder, b.MinAmount, b.MaxAmount, b.RatePercent)).ToList()));
        });

        group.MapGet("/depreciation-groups", async (
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var list = await db.FiscalDepreciationGroups
                .OrderBy(x => x.AssetKind)
                .ThenBy(x => x.UsefulLifeYears)
                .Select(x => new FiscalDepreciationGroupDto(
                    x.Id, x.Code, x.NameId, x.NameZh, x.AssetKind, x.UsefulLifeYears,
                    x.StraightLineRatePercent, x.DecliningBalanceRatePercent,
                    x.EffectiveFrom, x.EffectiveTo, x.RegulationRef))
                .ToListAsync(ct);
            return Results.Ok(list);
        });

        group.MapGet("/spt-mappings", async (
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var list = await db.SptAccountMappings
                .OrderBy(x => x.SortOrder)
                .Select(x => new SptAccountMappingDto(x.Id, x.Code, x.NameId, x.NameZh, x.ReportPosition, x.SortOrder))
                .ToListAsync(ct);
            return Results.Ok(list);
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
    }
}
