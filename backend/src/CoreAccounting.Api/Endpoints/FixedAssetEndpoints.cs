using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class FixedAssetEndpoints
{
    public static void MapFixedAssetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/fixed-assets").RequireAuthorization();

        group.MapGet("/", async (
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (role == CompanyRole.ClientInput) return Results.Forbid();

            var list = await db.FixedAssets
                .Include(a => a.DepreciationGroup)
                .Include(a => a.AssetAccount)
                .Include(a => a.AccumDepAccount)
                .Include(a => a.DepExpenseAccount)
                .Include(a => a.Project)
                .Include(a => a.DepreciationEntries).ThenInclude(e => e.JournalEntry)
                .OrderBy(a => a.AssetCode)
                .AsNoTracking()
                .ToListAsync(ct);

            return Results.Ok(list.Select(FixedAssetDepreciationService.ToDto).ToList());
        });

        group.MapPost("/", async (
            CreateFixedAssetRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

            var code = req.AssetCode.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.NameId) || req.AcquisitionCost <= 0m)
                return Results.BadRequest(new { message = "Kode Aset, Nama Aset, dan Nilai Perolehan > 0 wajib diisi." });

            if (await db.FixedAssets.AnyAsync(a => a.AssetCode == code, ct))
                return Results.Conflict(new { message = $"Kode aset {code} sudah terdaftar." });

            var grp = await db.FiscalDepreciationGroups.FirstOrDefaultAsync(g => g.Id == req.DepreciationGroupId, ct);
            if (grp is null) return Results.BadRequest(new { message = "Kelompok penyusutan fiskal tidak valid." });

            if (grp.AssetKind == DepreciationAssetKind.Building && req.DepreciationMethod == DepreciationMethod.DecliningBalance)
                return Results.BadRequest(new { message = "Sesuai Pasal 11 UU PPh, Bangunan hanya dapat menggunakan metode Garis Lurus." });

            var fkErr = await JournalAccountingService.ValidateActiveLeafAccountsAndProjectAsync(
                db, [req.AssetAccountId, req.AccumDepAccountId, req.DepExpenseAccountId], req.ProjectId, ct);
            if (fkErr != null) return Results.BadRequest(new { message = fkErr });

            var initAccum = Math.Round(req.InitialAccumulatedDepreciation, 4, MidpointRounding.AwayFromZero);
            var acqCost = Math.Round(req.AcquisitionCost, 4, MidpointRounding.AwayFromZero);
            if (initAccum < 0m || initAccum > acqCost)
                return Results.BadRequest(new { message = "Akumulasi penyusutan awal harus berada di antara 0 dan Harga Perolehan." });
            if (req.InitialDepreciatedMonths < 0 || req.InitialDepreciatedMonths > grp.UsefulLifeYears * 12)
                return Results.BadRequest(new { message = $"Jumlah bulan penyusutan awal tidak boleh melebihi masa manfaat ({grp.UsefulLifeYears * 12} bulan)." });

            var asset = new FixedAsset
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                AssetCode = code,
                NameId = req.NameId.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim(),
                DepreciationGroupId = grp.Id,
                DepreciationMethod = req.DepreciationMethod,
                Allocation = req.Allocation,
                AcquisitionDate = req.AcquisitionDate,
                AcquisitionCost = acqCost,
                SalvageValue = Math.Round(Math.Max(0m, req.SalvageValue), 4, MidpointRounding.AwayFromZero),
                InitialAccumulatedDepreciation = initAccum,
                InitialDepreciatedMonths = req.InitialDepreciatedMonths,
                AssetAccountId = req.AssetAccountId,
                AccumDepAccountId = req.AccumDepAccountId,
                DepExpenseAccountId = req.DepExpenseAccountId,
                ProjectId = req.ProjectId,
                Status = FixedAssetStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.FixedAssets.Add(asset);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "FIXED_ASSET_CREATED",
                EntityName = "FixedAsset",
                EntityId = asset.Id.ToString(),
                Summary = $"Tambah aset tetap {asset.AssetCode} - {asset.NameId} (Rp {asset.AcquisitionCost:N2})",
                CreatedAt = asset.CreatedAt
            });
            await db.SaveChangesAsync(ct);

            var loaded = await db.FixedAssets
                .Include(a => a.DepreciationGroup)
                .Include(a => a.AssetAccount)
                .Include(a => a.AccumDepAccount)
                .Include(a => a.DepExpenseAccount)
                .Include(a => a.Project)
                .Include(a => a.DepreciationEntries)
                .FirstAsync(a => a.Id == asset.Id, ct);

            return Results.Created($"/api/fixed-assets/{asset.Id}", FixedAssetDepreciationService.ToDto(loaded));
        });

        group.MapPost("/run-depreciation", async (
            RunMonthlyDepreciationRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            var (err, res) = await FixedAssetDepreciationService.RunMonthlyDepreciationAsync(
                db, companyId, req.Year, req.Month,
                currentUser.UserId, currentUser.FullName, currentUser.OriginType, ct);

            return err != null ? Results.BadRequest(new { message = err }) : Results.Ok(res);
        });

        group.MapDelete("/depreciation", async (
            int year,
            int month,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            if (month is < 1 or > 12) return Results.BadRequest(new { message = "Bulan tidak valid." });

            var cutoff = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
            var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, cutoff, ct);
            if (periodErr != null) return Results.BadRequest(new { message = periodErr });

            var entries = await db.AssetDepreciationEntries
                .Include(e => e.FixedAsset)
                .Where(e => e.Year == year && e.Month == month)
                .ToListAsync(ct);
            if (entries.Count == 0)
                return Results.BadRequest(new { message = "Tidak ada penyusutan pada periode ini." });
            if (entries.Any(e => e.FixedAsset?.Status == FixedAssetStatus.Disposed))
                return Results.BadRequest(new { message = "Tidak dapat membatalkan penyusutan karena salah satu aset sudah dilepas." });

            var assetIds = entries.Select(e => e.FixedAssetId).Distinct().ToHashSet();
            if (await db.AssetDepreciationEntries.AnyAsync(e => assetIds.Contains(e.FixedAssetId) && e.PeriodDate > cutoff, ct))
                return Results.BadRequest(new { message = "Batalkan penyusutan bulan yang lebih baru terlebih dahulu agar nilai buku konsisten." });

            var jvIds = entries.Where(e => e.JournalEntryId.HasValue).Select(e => e.JournalEntryId!.Value).Distinct().ToHashSet();
            var jvs = await db.JournalEntries
                .Where(j => jvIds.Contains(j.Id) && j.SourceType == JournalSourceType.DepreciationAuto)
                .ToListAsync(ct);
            var reversedTotal = entries.Sum(e => e.DepreciationAmount);

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            db.AssetDepreciationEntries.RemoveRange(entries);
            db.JournalEntries.RemoveRange(jvs);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(), CompanyId = companyId, UserId = currentUser.UserId,
                ActorName = currentUser.FullName, ActorOrigin = currentUser.OriginType,
                Action = "DEPRECIATION_REVERSED", EntityName = "JournalEntry",
                EntityId = jvs.FirstOrDefault()?.Id.ToString(),
                Summary = $"Batalkan penyusutan {month:D2}/{year}: {entries.Count} aset, Rp {reversedTotal:N2}",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Ok(new { reversedCount = entries.Count });
        });

        group.MapPost("/{id:guid}/dispose", async (
            Guid id,
            DisposeFixedAssetRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            var (err, asset) = await FixedAssetDepreciationService.DisposeAssetAsync(
                db, companyId, id, req,
                currentUser.UserId, currentUser.FullName, currentUser.OriginType, ct);

            return err != null ? Results.BadRequest(new { message = err }) : Results.Ok(asset);
        });

        group.MapFixedAssetMutationEndpoints();
    }
}
