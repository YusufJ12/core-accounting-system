using System.Text.Json;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Seeders;

public static class Phase5SampleDataSeeder
{
    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");

    public static async Task SeedAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;

        if (!await db.FixedAssets.AnyAsync(ct))
        {
            var groups = await db.FiscalDepreciationGroups.ToDictionaryAsync(g => g.Code, g => g.Id, ct);
            var sbmAcc = await db.Accounts.Where(a => a.CompanyId == SbmId).ToDictionaryAsync(a => a.Code, a => a.Id, ct);
            var ckpAcc = await db.Accounts.Where(a => a.CompanyId == CkpId).ToDictionaryAsync(a => a.Code, a => a.Id, ct);

            if (sbmAcc.ContainsKey("121") && sbmAcc.ContainsKey("532") && sbmAcc.ContainsKey("630"))
            {
                db.FixedAssets.AddRange(
                    new FixedAsset
                    {
                        Id = Guid.NewGuid(),
                        CompanyId = SbmId,
                        AssetCode = "FA-SBM-001",
                        NameId = "Mesin CNC Pemotong Baja (Lini A)",
                        NameZh = "A线数控钢材切割机",
                        DepreciationGroupId = groups["KEL_2"],
                        DepreciationMethod = DepreciationMethod.StraightLine,
                        Allocation = AssetCostAllocation.FactoryOverhead,
                        AcquisitionDate = new DateOnly(2026, 2, 1),
                        AcquisitionCost = 960_000_000m,
                        SalvageValue = 0m,
                        AssetAccountId = sbmAcc["121"],
                        AccumDepAccountId = sbmAcc["121-1"],
                        DepExpenseAccountId = sbmAcc["532"],
                        Status = FixedAssetStatus.Active,
                        CreatedAt = now
                    },
                    new FixedAsset
                    {
                        Id = Guid.NewGuid(),
                        CompanyId = SbmId,
                        AssetCode = "FA-SBM-002",
                        NameId = "Server & Perangkat Akuntansi Kantor",
                        NameZh = "办公室服务器及财务设备",
                        DepreciationGroupId = groups["KEL_1"],
                        DepreciationMethod = DepreciationMethod.StraightLine,
                        Allocation = AssetCostAllocation.GeneralAdmin,
                        AcquisitionDate = new DateOnly(2026, 2, 1),
                        AcquisitionCost = 48_000_000m,
                        SalvageValue = 0m,
                        AssetAccountId = sbmAcc["121"],
                        AccumDepAccountId = sbmAcc["121-1"],
                        DepExpenseAccountId = sbmAcc["630"],
                        Status = FixedAssetStatus.Active,
                        CreatedAt = now
                    });
            }

            if (ckpAcc.ContainsKey("123") && ckpAcc.ContainsKey("123-1") && ckpAcc.ContainsKey("519"))
            {
                db.FixedAssets.Add(new FixedAsset
                {
                    Id = Guid.NewGuid(),
                    CompanyId = CkpId,
                    AssetCode = "FA-CKP-001",
                    NameId = "Kendaraan Operasional Lapangan",
                    NameZh = "项目现场工程用车",
                    DepreciationGroupId = groups["KEL_2"],
                    DepreciationMethod = DepreciationMethod.StraightLine,
                    Allocation = AssetCostAllocation.GeneralAdmin,
                    AcquisitionDate = new DateOnly(2026, 2, 1),
                    AcquisitionCost = 240_000_000m,
                    SalvageValue = 0m,
                    AssetAccountId = ckpAcc["123"],
                    AccumDepAccountId = ckpAcc["123-1"],
                    DepExpenseAccountId = ckpAcc["519"],
                    Status = FixedAssetStatus.Active,
                    CreatedAt = now
                });
            }
        }

        if (!await db.TaxLossCarryforwards.AnyAsync(ct))
        {
            db.TaxLossCarryforwards.Add(new TaxLossCarryforward
            {
                Id = Guid.NewGuid(),
                CompanyId = SbmId,
                LossYear = 2024,
                ExpiresInYear = 2029,
                InitialLossAmount = 115_000_000m,
                UsedAmountPriorYears = 15_000_000m,
                Notes = "Sisa rugi fiskal SPT Tahunan PPh Badan 2024 (kompensasi 5 tahun s/d 2029)",
                CreatedAt = now
            });
        }

        if (!await db.AnnualTaxWorksheets.AnyAsync(ct))
        {
            var manualRows = new List<ManualFiscalAdjustmentDto>
            {
                new(
                    "ADJ-2026-01",
                    "Koreksi Positif Jamuan Tanpa Daftar Nominatif (SE-27/PJ.22/1986)",
                    "SE-27/PJ.22/1986",
                    15_000_000m,
                    0m)
            };

            db.AnnualTaxWorksheets.Add(new AnnualTaxWorksheet
            {
                Id = Guid.NewGuid(),
                CompanyId = SbmId,
                TaxYear = 2026,
                ManualAdjustmentsJson = JsonSerializer.Serialize(manualRows),
                CreditPph22 = 0m,
                CreditPph23 = 12_000_000m,
                CreditPph24 = 0m,
                CreditPph25 = 35_000_000m,
                Notes = "Kertas kerja proyeksi SPT Tahunan PPh Badan 2026 PT. Sinar Baja Manufaktur",
                IsLocked = false,
                UpdatedByName = "Budi Santoso, BKP",
                UpdatedAt = now
            });
        }

        await db.SaveChangesAsync(ct);
    }
}
