using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public static class FixedAssetDisposalService
{
    public static async Task<(string? Error, FixedAssetDto? Asset)> DisposeAssetAsync(
        CoreAccountingDbContext db,
        Guid companyId,
        Guid assetId,
        DisposeFixedAssetRequest req,
        Guid userId,
        string userName,
        UserOriginType userOrigin,
        CancellationToken ct)
    {
        var asset = await db.FixedAssets
            .Include(a => a.DepreciationGroup)
            .Include(a => a.AssetAccount)
            .Include(a => a.AccumDepAccount)
            .Include(a => a.DepExpenseAccount)
            .Include(a => a.Project)
            .Include(a => a.DepreciationEntries).ThenInclude(e => e.JournalEntry)
            .FirstOrDefaultAsync(a => a.Id == assetId, ct);
        if (asset is null) return ("Aset tetap tidak ditemukan.", null);
        if (asset.Status == FixedAssetStatus.Disposed) return ("Aset tetap ini sudah dilepas.", null);
        if (req.DisposalDate < asset.AcquisitionDate)
            return ("Tanggal pelepasan tidak boleh lebih awal dari tanggal perolehan aset.", null);
        if (asset.DepreciationEntries.Any(e => e.Year > req.DisposalDate.Year || (e.Year == req.DisposalDate.Year && e.Month > req.DisposalDate.Month)))
            return ("Aset sudah memiliki riwayat penyusutan setelah bulan pelepasan. Batalkan penyusutan bulan terkait terlebih dahulu.", null);

        var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, req.DisposalDate, ct);
        if (periodErr != null) return (periodErr, null);

        var proceedsAcc = await db.Accounts.FirstOrDefaultAsync(a => a.Id == req.ProceedsAccountId && !a.IsHeader && a.IsActive, ct);
        var gainLossAcc = await db.Accounts.FirstOrDefaultAsync(a => a.Id == req.GainLossAccountId && !a.IsHeader && a.IsActive, ct);
        if (proceedsAcc is null || gainLossAcc is null)
            return ("Akun kas/bank penerimaan atau akun laba/rugi pelepasan tidak valid.", null);

        var proceeds = Math.Round(req.DisposalProceeds, 4, MidpointRounding.AwayFromZero);
        if (proceeds < 0m) return ("Nilai jual/pelepasan tidak boleh negatif.", null);

        var accum = asset.InitialAccumulatedDepreciation + asset.DepreciationEntries.Sum(e => e.DepreciationAmount);
        var nbv = Math.Max(0m, asset.AcquisitionCost - accum);
        var gainLoss = proceeds - nbv;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var jvId = Guid.NewGuid();
        var jvNum = await JournalAccountingService.NextJournalNumberAsync(db, "DIS", req.DisposalDate.Year, req.DisposalDate.Month, ct, companyId);
        var now = DateTimeOffset.UtcNow;

        var lines = new List<JournalLine>();
        var lineNo = 1;
        if (proceeds > 0m)
        {
            lines.Add(new JournalLine
            {
                Id = Guid.NewGuid(), CompanyId = companyId, JournalEntryId = jvId, LineNo = lineNo++,
                AccountId = proceedsAcc.Id, Description = $"Hasil pelepasan {asset.AssetCode}", Debit = proceeds, Credit = 0m
            });
        }
        if (accum > 0m)
        {
            lines.Add(new JournalLine
            {
                Id = Guid.NewGuid(), CompanyId = companyId, JournalEntryId = jvId, LineNo = lineNo++,
                AccountId = asset.AccumDepAccountId, Description = $"Hapus akumulasi penyusutan {asset.AssetCode}", Debit = accum, Credit = 0m
            });
        }
        if (gainLoss < 0m)
        {
            lines.Add(new JournalLine
            {
                Id = Guid.NewGuid(), CompanyId = companyId, JournalEntryId = jvId, LineNo = lineNo++,
                AccountId = gainLossAcc.Id, Description = $"Rugi pelepasan aset {asset.AssetCode}", Debit = Math.Abs(gainLoss), Credit = 0m
            });
        }

        lines.Add(new JournalLine
        {
            Id = Guid.NewGuid(), CompanyId = companyId, JournalEntryId = jvId, LineNo = lineNo++,
            AccountId = asset.AssetAccountId, Description = $"Pengeluaran harga perolehan {asset.AssetCode}", Debit = 0m, Credit = asset.AcquisitionCost
        });

        if (gainLoss > 0m)
        {
            lines.Add(new JournalLine
            {
                Id = Guid.NewGuid(), CompanyId = companyId, JournalEntryId = jvId, LineNo = lineNo++,
                AccountId = gainLossAcc.Id, Description = $"Laba pelepasan aset {asset.AssetCode}", Debit = 0m, Credit = gainLoss
            });
        }

        var td = lines.Sum(l => l.Debit);
        db.JournalEntries.Add(new JournalEntry
        {
            Id = jvId,
            CompanyId = companyId,
            JournalNumber = jvNum,
            EntryDate = req.DisposalDate,
            Year = req.DisposalDate.Year,
            Month = req.DisposalDate.Month,
            ReferenceNo = $"DISPOSAL-{asset.AssetCode}",
            SourceType = JournalSourceType.DepreciationAuto,
            Status = JournalStatus.Posted,
            Description = string.IsNullOrWhiteSpace(req.Notes) ? $"Pelepasan aset {asset.AssetCode} - {asset.NameId}" : req.Notes.Trim(),
            TotalDebit = td,
            TotalCredit = lines.Sum(l => l.Credit),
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

        asset.Status = FixedAssetStatus.Disposed;
        asset.DisposedDate = req.DisposalDate;
        asset.DisposalProceeds = proceeds;
        asset.DisposalGainLoss = gainLoss;
        asset.DisposalJournalEntryId = jvId;

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            UserId = userId,
            ActorName = userName,
            ActorOrigin = userOrigin,
            Action = "ASSET_DISPOSED",
            EntityName = "FixedAsset",
            EntityId = asset.Id.ToString(),
            Summary = $"Pelepasan aset {asset.AssetCode} ({jvNum}): Proceeds Rp {proceeds:N2}, Gain/Loss Rp {gainLoss:N2}",
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (null, FixedAssetDepreciationService.ToDto(asset));
    }

    public static async Task<(string? Error, FixedAssetDto? Asset)> UndoDisposeAssetAsync(
        CoreAccountingDbContext db,
        Guid companyId,
        Guid assetId,
        Guid userId,
        string userName,
        UserOriginType userOrigin,
        CancellationToken ct)
    {
        var asset = await db.FixedAssets
            .Include(a => a.DepreciationGroup)
            .Include(a => a.AssetAccount)
            .Include(a => a.AccumDepAccount)
            .Include(a => a.DepExpenseAccount)
            .Include(a => a.Project)
            .Include(a => a.DepreciationEntries).ThenInclude(e => e.JournalEntry)
            .FirstOrDefaultAsync(a => a.Id == assetId, ct);
        if (asset is null) return ("Aset tetap tidak ditemukan.", null);
        if (asset.Status != FixedAssetStatus.Disposed)
            return ("Aset tetap ini belum dilepas.", null);

        if (asset.DisposedDate.HasValue)
        {
            var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, asset.DisposedDate.Value, ct);
            if (periodErr != null) return (periodErr, null);
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var oldDate = asset.DisposedDate;
        if (asset.DisposalJournalEntryId.HasValue)
        {
            var jv = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == asset.DisposalJournalEntryId.Value, ct);
            if (jv != null) db.JournalEntries.Remove(jv);
        }

        asset.Status = FixedAssetStatus.Active;
        asset.DisposedDate = null;
        asset.DisposalProceeds = null;
        asset.DisposalGainLoss = null;
        asset.DisposalJournalEntryId = null;

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            UserId = userId,
            ActorName = userName,
            ActorOrigin = userOrigin,
            Action = "ASSET_DISPOSAL_UNDONE",
            EntityName = "FixedAsset",
            EntityId = asset.Id.ToString(),
            Summary = $"Batalkan pelepasan aset {asset.AssetCode} - {asset.NameId} (tgl disposal semula {oldDate:yyyy-MM-dd})",
            CreatedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (null, FixedAssetDepreciationService.ToDto(asset));
    }
}
