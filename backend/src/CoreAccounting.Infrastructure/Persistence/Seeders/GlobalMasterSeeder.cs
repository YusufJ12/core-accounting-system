using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Seeders;

public static class GlobalMasterSeeder
{
    public static async Task SeedAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        if (!await db.AccountTypes.AnyAsync(ct))
        {
            SeedAccountTypes(db);
        }

        if (!await db.TaxRegulations.AnyAsync(ct))
        {
            SeedTaxRegulations(db);
        }

        if (!await db.FiscalDepreciationGroups.AnyAsync(ct))
        {
            SeedDepreciationGroups(db);
        }

        if (!await db.SptAccountMappings.AnyAsync(ct))
        {
            SeedSptMappings(db);
        }

        await db.SaveChangesAsync(ct);
    }

    private static void SeedAccountTypes(CoreAccountingDbContext db)
    {
        AccountType T(string code, string id, string zh, NormalBalance nb, ReportPosition pos, ReportSection sec, FiscalCategory fc, int sort) =>
            new()
            {
                Id = Guid.NewGuid(),
                Code = code,
                NameId = id,
                NameZh = zh,
                NormalBalance = nb,
                ReportPosition = pos,
                ReportSection = sec,
                DefaultFiscalCategory = fc,
                SortOrder = sort,
                IsSystem = true,
                IsActive = true
            };

        db.AccountTypes.AddRange(
            T("CASH", "Kas", "库存现金", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 10),
            T("BANK", "Bank", "银行存款", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 20),
            T("AR", "Piutang Usaha", "应收账款", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 30),
            T("INV", "Persediaan Umum", "存货", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 40),
            T("INV_RM", "Persediaan Bahan Baku", "原材料", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 41),
            T("INV_WIP", "Persediaan Barang Dalam Proses", "在产品", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 42),
            T("INV_FG", "Persediaan Barang Jadi", "产成品", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 43),
            T("TAX_PREPAID", "Pajak Dibayar di Muka", "预交及待抵扣税费", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 50),
            T("OTHER_CA", "Aktiva Lancar Lainnya", "其他流动资产", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 60),
            T("FA", "Aset Tetap", "固定资产", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.FixedAsset, FiscalCategory.DeductibleNormal, 70),
            T("ACCUM_DEP", "Akumulasi Penyusutan", "累计折旧", NormalBalance.Credit, ReportPosition.BalanceSheet, ReportSection.ContraAsset, FiscalCategory.DeductibleNormal, 80),
            T("INTANGIBLE", "Aset Tak Berwujud", "无形资产", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.FixedAsset, FiscalCategory.DeductibleNormal, 85),
            T("AP", "Hutang Usaha", "应付账款", NormalBalance.Credit, ReportPosition.BalanceSheet, ReportSection.CurrentLiability, FiscalCategory.DeductibleNormal, 90),
            T("TAX_PAYABLE", "Hutang Pajak", "应交税费", NormalBalance.Credit, ReportPosition.BalanceSheet, ReportSection.CurrentLiability, FiscalCategory.DeductibleNormal, 100),
            T("OTHER_CL", "Hutang Lancar Lainnya", "其他流动负债", NormalBalance.Credit, ReportPosition.BalanceSheet, ReportSection.CurrentLiability, FiscalCategory.DeductibleNormal, 110),
            T("LONG_LIAB", "Hutang Jangka Panjang", "长期借款", NormalBalance.Credit, ReportPosition.BalanceSheet, ReportSection.LongTermLiability, FiscalCategory.DeductibleNormal, 120),
            T("EQUITY", "Modal & Laba Ditahan", "实收资本与留存收益", NormalBalance.Credit, ReportPosition.BalanceSheet, ReportSection.Equity, FiscalCategory.DeductibleNormal, 130),
            T("CONTRA_EQUITY", "Prive / Dividen", "所有者提取与股利", NormalBalance.Debit, ReportPosition.BalanceSheet, ReportSection.ContraEquity, FiscalCategory.NonDeductible100, 140),
            T("REV", "Pendapatan Usaha", "营业收入", NormalBalance.Credit, ReportPosition.IncomeStatement, ReportSection.OperatingRevenue, FiscalCategory.DeductibleNormal, 150),
            T("PURCHASE", "Pembelian", "采购成本", NormalBalance.Debit, ReportPosition.IncomeStatement, ReportSection.CogsPurchase, FiscalCategory.DeductibleNormal, 160),
            T("COGS", "Harga Pokok Penjualan (HPP)", "营业成本", NormalBalance.Debit, ReportPosition.IncomeStatement, ReportSection.CogsDirect, FiscalCategory.DeductibleNormal, 170),
            T("COGS_RM", "Pemakaian Bahan Baku", "直接材料成本", NormalBalance.Debit, ReportPosition.IncomeStatement, ReportSection.CogsRawMaterial, FiscalCategory.DeductibleNormal, 171),
            T("COGS_DL", "Tenaga Kerja Langsung (BTKL)", "直接人工成本", NormalBalance.Debit, ReportPosition.IncomeStatement, ReportSection.CogsDirectLabor, FiscalCategory.DeductibleNormal, 172),
            T("COGS_OH", "Overhead Pabrik (BOP)", "制造费用", NormalBalance.Debit, ReportPosition.IncomeStatement, ReportSection.CogsOverhead, FiscalCategory.DeductibleNormal, 173),
            T("SELL_EXP", "Beban Penjualan", "销售费用", NormalBalance.Debit, ReportPosition.IncomeStatement, ReportSection.SellingExpense, FiscalCategory.DeductibleNormal, 180),
            T("GA_EXP", "Beban Umum & Operasional", "管理及营业费用", NormalBalance.Debit, ReportPosition.IncomeStatement, ReportSection.GeneralAdminExpense, FiscalCategory.DeductibleNormal, 190),
            T("OTHER_INC", "Pendapatan Luar Usaha", "营业外收入", NormalBalance.Credit, ReportPosition.IncomeStatement, ReportSection.OtherIncome, FiscalCategory.DeductibleNormal, 200),
            T("OTHER_EXP", "Beban Luar Usaha", "营业外支出", NormalBalance.Debit, ReportPosition.IncomeStatement, ReportSection.OtherExpense, FiscalCategory.DeductibleNormal, 210),
            T("TAX_EXP", "Beban Pajak Penghasilan", "所得税费用", NormalBalance.Debit, ReportPosition.IncomeStatement, ReportSection.IncomeTaxExpense, FiscalCategory.NonDeductible100, 220)
        );
    }

    private static void SeedTaxRegulations(CoreAccountingDbContext db)
    {
        var now = DateTimeOffset.UtcNow;

        var pphBadan = new TaxRegulation
        {
            Id = Guid.NewGuid(),
            RuleCode = "PPH_BADAN_UMUM",
            NameId = "Tarif PPh Badan Umum & Diskon Pasal 31E",
            NameZh = "一般企业所得税税率及第31E条减免",
            RegulationRef = "UU No. 7 Tahun 2021 (UU HPP)",
            EffectiveFrom = new DateOnly(2022, 1, 1),
            EffectiveTo = null,
            StandardRatePercent = 22.0000m,
            SmallTurnoverLimit = 4_800_000_000m,
            FacilityTurnoverCap = 50_000_000_000m,
            FacilityDiscountPercent = 50.0000m,
            DppFactorNumerator = 1,
            DppFactorDenominator = 1,
            PkpRoundingUnit = 1000m,
            Notes = "Tarif 22%; omzet s/d 4,8M diskon 50% (11%); omzet 4,8M-50M proporsional.",
            CreatedAt = now,
            Brackets = [new TaxRateBracket { Id = Guid.NewGuid(), TierOrder = 1, MinAmount = 0m, MaxAmount = null, RatePercent = 22.0000m }]
        };

        var umkmPp55 = new TaxRegulation
        {
            Id = Guid.NewGuid(),
            RuleCode = "PPH_UMKM_PP55",
            NameId = "PPh Final UMKM 0,5% dari Omzet Bruto",
            NameZh = "小微企业最终所得税（营业额 0.5%）",
            RegulationRef = "PP No. 55 Tahun 2022",
            EffectiveFrom = new DateOnly(2022, 1, 1),
            EffectiveTo = null,
            StandardRatePercent = 0.5000m,
            SmallTurnoverLimit = 4_800_000_000m,
            DppFactorNumerator = 1,
            DppFactorDenominator = 1,
            PkpRoundingUnit = 1m,
            Notes = "Berlaku untuk omzet tahunan di bawah Rp 4,8 Miliar sesuai jangka waktu PT (3 thn) / CV (4 thn).",
            CreatedAt = now
        };

        var ppn2022 = new TaxRegulation
        {
            Id = Guid.NewGuid(),
            RuleCode = "PPN_STANDARD",
            NameId = "PPN Umum 11% (DPP 100%)",
            NameZh = "一般增值税 11%（全额计税基础）",
            RegulationRef = "UU No. 7 Tahun 2021 (UU HPP)",
            EffectiveFrom = new DateOnly(2022, 4, 1),
            EffectiveTo = new DateOnly(2024, 12, 31),
            StandardRatePercent = 11.0000m,
            DppFactorNumerator = 1,
            DppFactorDenominator = 1,
            PkpRoundingUnit = 1m,
            Notes = "Tarif PPN 11% berlaku April 2022 s/d Desember 2024.",
            CreatedAt = now
        };

        var ppn2025 = new TaxRegulation
        {
            Id = Guid.NewGuid(),
            RuleCode = "PPN_STANDARD",
            NameId = "PPN 12% dengan DPP Nilai Lain 11/12",
            NameZh = "增值税 12%（计税基础按 11/12 折算）",
            RegulationRef = "PMK No. 131 Tahun 2024",
            EffectiveFrom = new DateOnly(2025, 1, 1),
            EffectiveTo = null,
            StandardRatePercent = 12.0000m,
            DppFactorNumerator = 11,
            DppFactorDenominator = 12,
            PkpRoundingUnit = 1m,
            Notes = "Untuk barang non-mewah, tarif efektif 12% x (11/12) = 11%.",
            CreatedAt = now
        };

        var pphProperti = new TaxRegulation
        {
            Id = Guid.NewGuid(),
            RuleCode = "PPH_FINAL_PROPERTI",
            NameId = "PPh Final Pengalihan Hak Tanah & Bangunan",
            NameZh = "房地产转让最终所得税",
            RegulationRef = "PP No. 34 Tahun 2016",
            EffectiveFrom = new DateOnly(2016, 9, 8),
            EffectiveTo = null,
            StandardRatePercent = 2.5000m,
            DppFactorNumerator = 1,
            DppFactorDenominator = 1,
            PkpRoundingUnit = 1m,
            Notes = "2,5% untuk rumah/ruko umum; 1% untuk rumah sederhana/subsidi.",
            CreatedAt = now
        };

        var pphBunga = new TaxRegulation
        {
            Id = Guid.NewGuid(),
            RuleCode = "PPH_FINAL_BUNGA_BANK",
            NameId = "PPh Final Bunga Bank & Deposito",
            NameZh = "银行存款及定期利息最终预扣税",
            RegulationRef = "PP No. 131 Tahun 2000",
            EffectiveFrom = new DateOnly(2001, 1, 1),
            EffectiveTo = null,
            StandardRatePercent = 20.0000m,
            DppFactorNumerator = 1,
            DppFactorDenominator = 1,
            PkpRoundingUnit = 1m,
            Notes = "Dipotong langsung 20% oleh bank.",
            CreatedAt = now
        };

        db.TaxRegulations.AddRange(pphBadan, umkmPp55, ppn2022, ppn2025, pphProperti, pphBunga);
    }

    private static void SeedDepreciationGroups(CoreAccountingDbContext db)
    {
        var eff = new DateOnly(2023, 1, 1);
        const string refPmk = "UU HPP & PMK No. 72 Tahun 2023";
        FiscalDepreciationGroup G(string code, string id, string zh, DepreciationAssetKind kind, int life, decimal sl, decimal? dbRate) =>
            new()
            {
                Id = Guid.NewGuid(),
                Code = code,
                NameId = id,
                NameZh = zh,
                AssetKind = kind,
                UsefulLifeYears = life,
                StraightLineRatePercent = sl,
                DecliningBalanceRatePercent = dbRate,
                EffectiveFrom = eff,
                EffectiveTo = null,
                RegulationRef = refPmk
            };

        db.FiscalDepreciationGroups.AddRange(
            G("KEL_1", "Kelompok 1 - Bukan Bangunan (4 Tahun)", "第一类非房屋资产（4年）", DepreciationAssetKind.TangibleNonBuilding, 4, 25.0000m, 50.0000m),
            G("KEL_2", "Kelompok 2 - Bukan Bangunan (8 Tahun)", "第二类非房屋资产（8年）", DepreciationAssetKind.TangibleNonBuilding, 8, 12.5000m, 25.0000m),
            G("KEL_3", "Kelompok 3 - Bukan Bangunan (16 Tahun)", "第三类非房屋资产（16年）", DepreciationAssetKind.TangibleNonBuilding, 16, 6.2500m, 12.5000m),
            G("KEL_4", "Kelompok 4 - Bukan Bangunan (20 Tahun)", "第四类非房屋资产（20年）", DepreciationAssetKind.TangibleNonBuilding, 20, 5.0000m, 10.0000m),
            G("BGN_PERM", "Bangunan Permanen (20 Tahun)", "永久性建筑物（20年）", DepreciationAssetKind.Building, 20, 5.0000m, null),
            G("BGN_NON", "Bangunan Tidak Permanen (10 Tahun)", "非永久性建筑物（10年）", DepreciationAssetKind.Building, 10, 10.0000m, null),
            G("AMORT_1", "Amortisasi Tak Berwujud Kel. 1 (4 Tahun)", "第一类无形资产摊销（4年）", DepreciationAssetKind.Intangible, 4, 25.0000m, 50.0000m),
            G("AMORT_2", "Amortisasi Tak Berwujud Kel. 2 (8 Tahun)", "第二类无形资产摊销（8年）", DepreciationAssetKind.Intangible, 8, 12.5000m, 25.0000m)
        );
    }

    private static void SeedSptMappings(CoreAccountingDbContext db)
    {
        SptAccountMapping M(string code, string id, string zh, ReportPosition pos, int sort) =>
            new() { Id = Guid.NewGuid(), Code = code, NameId = id, NameZh = zh, ReportPosition = pos, SortOrder = sort };

        db.SptAccountMappings.AddRange(
            M("SPT_1A_CA", "Aset Lancar (Kas, Bank, Piutang, Persediaan)", "流动资产", ReportPosition.BalanceSheet, 10),
            M("SPT_1A_FA", "Aset Tetap & Akumulasi Penyusutan", "固定资产及累计折旧", ReportPosition.BalanceSheet, 20),
            M("SPT_1A_CL", "Kewajiban Lancar & Hutang Pajak", "流动负债与应交税费", ReportPosition.BalanceSheet, 30),
            M("SPT_1A_EQ", "Modal & Laba Ditahan", "所有者权益", ReportPosition.BalanceSheet, 40),
            M("SPT_1B_REV", "Peredaran Usaha", "营业收入", ReportPosition.IncomeStatement, 50),
            M("SPT_1B_COGS", "Harga Pokok Penjualan / Produksi", "营业成本", ReportPosition.IncomeStatement, 60),
            M("SPT_1B_GA", "Biaya Usaha Lainnya (Gaji, Sewa, Penyusutan, Adm)", "营业及管理费用", ReportPosition.IncomeStatement, 70),
            M("SPT_1B_OTH", "Penghasilan & Biaya dari Luar Usaha", "营业外收支", ReportPosition.IncomeStatement, 80),
            M("SPT_1B_TAX", "Beban Pajak Penghasilan", "所得税费用", ReportPosition.IncomeStatement, 90)
        );
    }
}
