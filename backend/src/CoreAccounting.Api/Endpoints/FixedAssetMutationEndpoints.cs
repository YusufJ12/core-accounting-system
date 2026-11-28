using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class FixedAssetMutationEndpoints
{
    public static void MapFixedAssetMutationEndpoints(this RouteGroupBuilder group)
    {
        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateFixedAssetRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!JournalAccountingService.CanMutateTransactions(role)) return Results.Forbid();

            if (string.IsNullOrWhiteSpace(req.NameId) || req.AcquisitionCost <= 0m)
                return Results.BadRequest(new { message = "Nama aset dan nilai perolehan > 0 wajib diisi." });

            var asset = await db.FixedAssets
                .Include(a => a.DepreciationEntries)
                .FirstOrDefaultAsync(a => a.Id == id, ct);
            if (asset is null) return Results.NotFound();
            if (asset.Status == FixedAssetStatus.Disposed)
                return Results.BadRequest(new { message = "Aset yang sudah dilepas tidak dapat diubah." });

            var grp = await db.FiscalDepreciationGroups.FirstOrDefaultAsync(g => g.Id == req.DepreciationGroupId, ct);
            if (grp is null) return Results.BadRequest(new { message = "Kelompok penyusutan fiskal tidak valid." });

            var effectiveMethod = grp.AssetKind == DepreciationAssetKind.Building
                ? DepreciationMethod.StraightLine
                : req.DepreciationMethod;
            if (grp.AssetKind == DepreciationAssetKind.Building && req.DepreciationMethod == DepreciationMethod.DecliningBalance)
                return Results.BadRequest(new { message = "Sesuai Pasal 11 UU PPh, Bangunan hanya dapat menggunakan metode Garis Lurus." });

            var newCost = Math.Round(req.AcquisitionCost, 4, MidpointRounding.AwayFromZero);
            var newSalvage = Math.Round(Math.Max(0m, req.SalvageValue), 4, MidpointRounding.AwayFromZero);

            if (asset.DepreciationEntries.Count > 0)
            {
                var scheduleChanged = asset.DepreciationGroupId != grp.Id
                    || asset.DepreciationMethod != effectiveMethod
                    || asset.AcquisitionDate != req.AcquisitionDate
                    || asset.AcquisitionCost != newCost
                    || asset.SalvageValue != newSalvage;

                if (scheduleChanged)
                {
                    return Results.BadRequest(new
                    {
                        message = "Aset sudah memiliki riwayat penyusutan. Batalkan penyusutan terkait terlebih dahulu jika ingin mengubah kelompok, metode, tanggal, atau harga perolehan."
                    });
                }
            }
            else
            {
                asset.DepreciationGroupId = grp.Id;
                asset.DepreciationMethod = effectiveMethod;
                asset.AcquisitionDate = req.AcquisitionDate;
                asset.AcquisitionCost = newCost;
                asset.SalvageValue = newSalvage;
            }

            asset.NameId = req.NameId.Trim();
            asset.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim();
            asset.Allocation = req.Allocation;
            asset.AssetAccountId = req.AssetAccountId;
            asset.AccumDepAccountId = req.AccumDepAccountId;
            asset.DepExpenseAccountId = req.DepExpenseAccountId;
            asset.ProjectId = req.ProjectId;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "FIXED_ASSET_UPDATED",
                EntityName = "FixedAsset",
                EntityId = asset.Id.ToString(),
                Summary = $"Memperbarui aset tetap {asset.AssetCode} - {asset.NameId}",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);

            var loaded = await db.FixedAssets
                .Include(a => a.DepreciationGroup)
                .Include(a => a.AssetAccount)
                .Include(a => a.AccumDepAccount)
                .Include(a => a.DepExpenseAccount)
                .Include(a => a.Project)
                .Include(a => a.DepreciationEntries).ThenInclude(e => e.JournalEntry)
                .AsNoTracking()
                .FirstAsync(a => a.Id == asset.Id, ct);

            return Results.Ok(FixedAssetDepreciationService.ToDto(loaded));
        });

        group.MapDelete("/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!JournalAccountingService.CanMutateTransactions(role)) return Results.Forbid();

            var asset = await db.FixedAssets
                .Include(a => a.DepreciationEntries)
                .FirstOrDefaultAsync(a => a.Id == id, ct);
            if (asset is null) return Results.NotFound();
            if (asset.Status == FixedAssetStatus.Disposed)
                return Results.BadRequest(new { message = "Aset yang sudah dilepas tidak dapat dihapus." });
            if (asset.DepreciationEntries.Count > 0)
                return Results.BadRequest(new { message = "Aset sudah memiliki riwayat penyusutan. Batalkan penyusutan bulanan terlebih dahulu." });

            db.FixedAssets.Remove(asset);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "FIXED_ASSET_DELETED",
                EntityName = "FixedAsset",
                EntityId = asset.Id.ToString(),
                Summary = $"Menghapus aset tetap {asset.AssetCode} - {asset.NameId}",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }
}
