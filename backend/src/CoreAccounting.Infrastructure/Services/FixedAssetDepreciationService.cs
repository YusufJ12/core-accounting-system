using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public static class FixedAssetDepreciationService
{
    public static decimal ComputeMonthlyFiscalDepreciation(
        FixedAsset asset,
        FiscalDepreciationGroup group,
        int targetYear,
        int targetMonth,
        ICollection<AssetDepreciationEntry> existingEntries)
    {
        if (asset.Status != FixedAssetStatus.Active) return 0m;
        var periodStart = new DateOnly(targetYear, targetMonth, 1);
        var acqMonth = new DateOnly(asset.AcquisitionDate.Year, asset.AcquisitionDate.Month, 1);
        if (periodStart < acqMonth) return 0m;
        if (existingEntries.Any(e => e.Year == targetYear && e.Month == targetMonth)) return 0m;

        var usefulMonths = group.UsefulLifeYears * 12;
        var priorCount = asset.InitialDepreciatedMonths + existingEntries.Count(e => new DateOnly(e.Year, e.Month, 1) < periodStart);
        var priorAccum = asset.InitialAccumulatedDepreciation + existingEntries.Sum(e => e.DepreciationAmount);
        if (priorCount >= usefulMonths || priorAccum >= asset.AcquisitionCost) return 0m;

        var remainingCost = asset.AcquisitionCost - priorAccum;
        if (asset.DepreciationMethod == DepreciationMethod.StraightLine)
        {
            if (priorCount == usefulMonths - 1) return remainingCost;
            var monthly = Math.Round(asset.AcquisitionCost / usefulMonths, 2, MidpointRounding.AwayFromZero);
            return Math.Min(remainingCost, monthly);
        }

        var dbRate = (group.DecliningBalanceRatePercent ?? group.StraightLineRatePercent * 2m) / 100m;
        var endMonth = acqMonth.AddMonths(usefulMonths - 1);
        var monthsLeft = usefulMonths - priorCount;
        if (targetYear >= endMonth.Year || monthsLeft <= 1)
        {
            if (monthsLeft <= 1) return remainingCost;
            return Math.Min(remainingCost, Math.Round(remainingCost / monthsLeft, 2, MidpointRounding.AwayFromZero));
        }

        var priorYearsAccum = asset.InitialAccumulatedDepreciation + existingEntries.Where(e => e.Year < targetYear).Sum(e => e.DepreciationAmount);
        var janBookValue = Math.Max(0m, asset.AcquisitionCost - priorYearsAccum);
        var dbMonthly = Math.Round((janBookValue * dbRate) / 12m, 2, MidpointRounding.AwayFromZero);
        return Math.Min(remainingCost, dbMonthly);
    }

    public static async Task<(string? Error, RunDepreciationResultDto? Result)> RunMonthlyDepreciationAsync(
        CoreAccountingDbContext db,
        Guid companyId,
        int year,
        int month,
        Guid userId,
        string userName,
        UserOriginType userOrigin,
        CancellationToken ct)
    {
        var periodDate = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, periodDate, ct);
        if (periodErr != null) return (periodErr, null);

        var assets = await db.FixedAssets
            .Include(a => a.DepreciationGroup)
            .Include(a => a.AssetAccount)
            .Include(a => a.AccumDepAccount)
            .Include(a => a.DepExpenseAccount)
            .Include(a => a.DepreciationEntries)
            .Where(a => a.Status == FixedAssetStatus.Active)
            .OrderBy(a => a.AssetCode)
            .ToListAsync(ct);

        var planned = new List<(FixedAsset Asset, decimal Amount, decimal NewAccum, decimal NewNbv)>();
        foreach (var asset in assets)
        {
            if (asset.DepreciationGroup is null) continue;
            var alreadyHasLater = asset.DepreciationEntries.Any(e => e.PeriodDate > periodDate);
            var alreadyThisMonth = asset.DepreciationEntries.Any(e => e.Year == year && e.Month == month);
            if (!alreadyThisMonth && alreadyHasLater && asset.AcquisitionDate <= periodDate)
            {
                return ($"Sudah terdapat penyusutan setelah {month:D2}/{year} untuk aset {asset.AssetCode}. Batalkan penyusutan bulan yang lebih baru terlebih dahulu agar nilai buku tetap kronologis.", null);
            }
            var amt = ComputeMonthlyFiscalDepreciation(asset, asset.DepreciationGroup, year, month, asset.DepreciationEntries);
            if (amt <= 0m) continue;
            var newAccum = asset.InitialAccumulatedDepreciation + asset.DepreciationEntries.Sum(e => e.DepreciationAmount) + amt;
            planned.Add((asset, amt, newAccum, Math.Max(0m, asset.AcquisitionCost - newAccum)));
        }

        if (planned.Count == 0)
            return (null, new RunDepreciationResultDto(0, 0m, null, null));

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var jvId = Guid.NewGuid();
        var jvNum = await JournalAccountingService.NextJournalNumberAsync(db, "DEP", year, month, ct, companyId);
        var now = DateTimeOffset.UtcNow;
        var total = planned.Sum(x => x.Amount);

        var lines = new List<JournalLine>();
        var lineNo = 1;
        foreach (var item in planned)
        {
            lines.Add(new JournalLine
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                JournalEntryId = jvId,
                LineNo = lineNo++,
                AccountId = item.Asset.DepExpenseAccountId,
                ProjectId = item.Asset.ProjectId,
                Description = $"Penyusutan {item.Asset.AssetCode} ({item.Asset.Allocation})",
                Debit = item.Amount,
                Credit = 0m
            });
        }

        foreach (var grp in planned.GroupBy(p => p.Asset.AccumDepAccountId))
        {
            lines.Add(new JournalLine
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                JournalEntryId = jvId,
                LineNo = lineNo++,
                AccountId = grp.Key,
                Description = $"Akumulasi Penyusutan {month:D2}/{year}",
                Debit = 0m,
                Credit = grp.Sum(x => x.Amount)
            });
        }

        db.JournalEntries.Add(new JournalEntry
        {
            Id = jvId,
            CompanyId = companyId,
            JournalNumber = jvNum,
            EntryDate = periodDate,
            Year = year,
            Month = month,
            ReferenceNo = $"DEP-{year}-{month:D2}",
            SourceType = JournalSourceType.DepreciationAuto,
            Status = JournalStatus.Posted,
            Description = $"Penyusutan Aset Tetap Fiskal Otomatis Periode {month:D2}/{year}",
            TotalDebit = total,
            TotalCredit = total,
            CreatedByUserId = userId,
            CreatedByName = userName,
            CreatedByOrigin = userOrigin,
            ReviewedByUserId = userId,
            ReviewedByName = userName,
            ReviewedAt = now,
            CreatedAt = now,
            UpdatedAt = now,
            Lines = lines
        });

        foreach (var item in planned)
        {
            db.AssetDepreciationEntries.Add(new AssetDepreciationEntry
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                FixedAssetId = item.Asset.Id,
                Year = year,
                Month = month,
                PeriodDate = periodDate,
                DepreciationAmount = item.Amount,
                AccumulatedAfter = item.NewAccum,
                BookValueAfter = item.NewNbv,
                JournalEntryId = jvId,
                CreatedAt = now
            });
        }

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            UserId = userId,
            ActorName = userName,
            ActorOrigin = userOrigin,
            Action = "DEPRECIATION_RUN",
            EntityName = "JournalEntry",
            EntityId = jvId.ToString(),
            Summary = $"Posting penyusutan otomatis {month:D2}/{year}: {planned.Count} aset, total Rp {total:N2}",
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (null, new RunDepreciationResultDto(planned.Count, total, jvId, jvNum));
    }

    public static Task<(string? Error, FixedAssetDto? Asset)> DisposeAssetAsync(
        CoreAccountingDbContext db, Guid companyId, Guid assetId, DisposeFixedAssetRequest req,
        Guid userId, string userName, UserOriginType userOrigin, CancellationToken ct) =>
        FixedAssetDisposalService.DisposeAssetAsync(db, companyId, assetId, req, userId, userName, userOrigin, ct);

    public static FixedAssetDto ToDto(FixedAsset a)
    {
        var accum = a.InitialAccumulatedDepreciation + a.DepreciationEntries.Sum(e => e.DepreciationAmount);
        var nbv = a.Status == FixedAssetStatus.Disposed ? 0m : Math.Max(0m, a.AcquisitionCost - accum);
        return new FixedAssetDto(
            a.Id,
            a.AssetCode,
            a.NameId,
            a.NameZh,
            a.DepreciationGroupId,
            a.DepreciationGroup?.Code ?? string.Empty,
            a.DepreciationGroup?.NameId ?? string.Empty,
            a.DepreciationGroup?.UsefulLifeYears ?? 0,
            a.DepreciationGroup?.AssetKind ?? DepreciationAssetKind.TangibleNonBuilding,
            a.DepreciationMethod,
            a.Allocation,
            a.AcquisitionDate,
            a.AcquisitionCost,
            a.SalvageValue,
            a.AssetAccountId,
            a.AssetAccount?.Code ?? string.Empty,
            a.AccumDepAccountId,
            a.AccumDepAccount?.Code ?? string.Empty,
            a.DepExpenseAccountId,
            a.DepExpenseAccount?.Code ?? string.Empty,
            a.ProjectId,
            a.Project?.Code,
            a.Status,
            accum,
            nbv,
            a.DisposedDate,
            a.DisposalProceeds,
            a.DisposalGainLoss,
            a.DepreciationEntries
                .OrderByDescending(e => e.Year)
                .ThenByDescending(e => e.Month)
                .Select(e => new AssetDepreciationEntryDto(
                    e.Id, e.Year, e.Month, e.PeriodDate, e.DepreciationAmount,
                    e.AccumulatedAfter, e.BookValueAfter, e.JournalEntryId, e.JournalEntry?.JournalNumber))
                .ToList(),
            a.InitialAccumulatedDepreciation,
            a.InitialDepreciatedMonths);
    }
}
