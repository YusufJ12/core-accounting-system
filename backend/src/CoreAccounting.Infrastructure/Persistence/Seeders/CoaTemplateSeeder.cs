using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Seeders;

public static class CoaTemplateSeeder
{
    public static async Task SeedAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        if (await db.CoaTemplates.AnyAsync(ct)) return;

        CoaTemplateItem Item(Guid tplId, string code, string? parent, string id, string zh, string typeCode, bool isHeader, FiscalCategory fc, string spt, int sort) =>
            new()
            {
                Id = Guid.NewGuid(),
                TemplateId = tplId,
                Code = code,
                ParentCode = parent,
                NameId = id,
                NameZh = zh,
                AccountTypeCode = typeCode,
                IsHeader = isHeader,
                FiscalCategory = fc,
                SptMappingCode = spt,
                SortOrder = sort
            };

        var tplMfg = new CoaTemplate
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333301"),
            Code = "TPL_MANUFACTURING",
            NameId = "Template Perusahaan Manufaktur / Pabrik",
            NameZh = "生产制造企业标准会计科目表",
            IndustryType = IndustryType.Manufacturing,
            DescriptionId = "Mencakup Persediaan Bahan Baku, WIP, Barang Jadi, BTKL, Overhead Pabrik (BOP), serta PPh 22/23/25.",
            DescriptionZh = "包含原材料、在产品、产成品、直接人工、制造费用及预缴所得税科目。"
        };

        var tplTrading = new CoaTemplate
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333302"),
            Code = "TPL_TRADING",
            NameId = "Template Perusahaan Dagang & Distribusi",
            NameZh = "商业贸易与分销企业会计科目表",
            IndustryType = IndustryType.Trading,
            DescriptionId = "Mencakup Persediaan Barang Dagang, Pembelian, Retur/Potongan, HPP, PPN Masukan/Keluaran, & Beban Usaha.",
            DescriptionZh = "包含库存商品、采购、主营业务成本、增值税进项/销项及营业费用科目。"
        };

        var tplService = new CoaTemplate
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333303"),
            Code = "TPL_SERVICE",
            NameId = "Template Perusahaan Jasa",
            NameZh = "服务业企业会计科目表",
            IndustryType = IndustryType.Service,
            DescriptionId = "Struktur ramping untuk perusahaan jasa dengan pemisahan PPh 23 Dibayar di Muka dan Beban Pokok Jasa.",
            DescriptionZh = "适用于服务型企业的精简科目结构，包含预扣PPh 23及服务成本科目。"
        };

        var tplProperty = new CoaTemplate
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333304"),
            Code = "TPL_PROPERTY",
            NameId = "Template Properti & Developer Konstruksi",
            NameZh = "房地产开发与建筑企业会计科目表",
            IndustryType = IndustryType.PropertyConstruction,
            DescriptionId = "Mencakup Uang Tanda Jadi, Pendapatan Final Konstruksi, Pembelian Material, Upah Tukang, & IPL.",
            DescriptionZh = "包含定金、房地产开发收入、材料采购、工程人工及物业费科目。"
        };

        db.CoaTemplates.AddRange(tplMfg, tplTrading, tplService, tplProperty);

        var mfgItems = new List<CoaTemplateItem>
        {
            Item(tplMfg.Id, "111", null, "Kas Operasional", "库存现金", "CASH", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 10),
            Item(tplMfg.Id, "112", null, "Bank Operasional", "银行存款", "BANK", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 20),
            Item(tplMfg.Id, "113", null, "Piutang Usaha", "应收账款", "AR", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 30),
            Item(tplMfg.Id, "114", null, "Persediaan (Header)", "存货汇总", "INV", true, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 40),
            Item(tplMfg.Id, "114-1", "114", "Persediaan Bahan Baku", "原材料", "INV_RM", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 41),
            Item(tplMfg.Id, "114-2", "114", "Persediaan Barang Dalam Proses (WIP)", "在产品", "INV_WIP", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 42),
            Item(tplMfg.Id, "114-3", "114", "Persediaan Barang Jadi", "产成品", "INV_FG", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 43),
            Item(tplMfg.Id, "116-1", null, "PPN Masukan", "增值税进项税额", "TAX_PREPAID", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 50),
            Item(tplMfg.Id, "116-2", null, "PPh Pasal 22 Dibayar di Muka", "预缴所得税 第22条", "TAX_PREPAID", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 51),
            Item(tplMfg.Id, "116-3", null, "PPh Pasal 23 Dibayar di Muka", "预缴所得税 第23条", "TAX_PREPAID", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 52),
            Item(tplMfg.Id, "116-4", null, "PPh Pasal 25 Angsuran Bulanan", "预缴企业所得税 第25条", "TAX_PREPAID", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 53),
            Item(tplMfg.Id, "121", null, "Mesin & Peralatan Pabrik", "机器设备", "FA", false, FiscalCategory.DeductibleNormal, "SPT_1A_FA", 60),
            Item(tplMfg.Id, "121-1", "121", "Akumulasi Penyusutan Mesin Pabrik", "累计折旧-机器设备", "ACCUM_DEP", false, FiscalCategory.DeductibleNormal, "SPT_1A_FA", 61),
            Item(tplMfg.Id, "122", null, "Bangunan Pabrik & Kantor", "房屋及建筑物", "FA", false, FiscalCategory.DeductibleNormal, "SPT_1A_FA", 62),
            Item(tplMfg.Id, "122-1", "122", "Akumulasi Penyusutan Bangunan", "累计折旧-房屋建筑物", "ACCUM_DEP", false, FiscalCategory.DeductibleNormal, "SPT_1A_FA", 63),
            Item(tplMfg.Id, "210", null, "Hutang Usaha", "应付账款", "AP", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 70),
            Item(tplMfg.Id, "215-1", null, "PPN Keluaran", "增值税销项税额", "TAX_PAYABLE", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 71),
            Item(tplMfg.Id, "215-2", null, "Hutang PPh Pasal 21", "应交个人所得税 PPh 21", "TAX_PAYABLE", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 72),
            Item(tplMfg.Id, "215-3", null, "Hutang PPh Pasal 23", "应交预扣税 PPh 23", "TAX_PAYABLE", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 73),
            Item(tplMfg.Id, "300", null, "Modal Disetor", "实收资本", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 80),
            Item(tplMfg.Id, "312", null, "Laba Ditahan", "未分配利润", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 81),
            Item(tplMfg.Id, "313", null, "Laba Periode Berjalan", "本年利润", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 82),
            Item(tplMfg.Id, "410", null, "Pendapatan Penjualan Produk", "主营业务收入", "REV", false, FiscalCategory.DeductibleNormal, "SPT_1B_REV", 90),
            Item(tplMfg.Id, "510", null, "Pemakaian Bahan Baku", "直接材料消耗", "COGS_RM", false, FiscalCategory.DeductibleNormal, "SPT_1B_COGS", 100),
            Item(tplMfg.Id, "520", null, "Upah Tenaga Kerja Langsung (BTKL)", "直接人工费用", "COGS_DL", false, FiscalCategory.DeductibleNormal, "SPT_1B_COGS", 101),
            Item(tplMfg.Id, "531", null, "BOP - Listrik & Energi Pabrik", "制造费用-车间水电动力", "COGS_OH", false, FiscalCategory.DeductibleNormal, "SPT_1B_COGS", 102),
            Item(tplMfg.Id, "532", null, "BOP - Penyusutan Mesin Pabrik", "制造费用-机器折旧", "COGS_OH", false, FiscalCategory.DeductibleNormal, "SPT_1B_COGS", 103),
            Item(tplMfg.Id, "539", null, "Penyesuaian Persediaan WIP & Barang Jadi (HPP)", "生产成本与产成品结转", "COGS", false, FiscalCategory.DeductibleNormal, "SPT_1B_COGS", 104),
            Item(tplMfg.Id, "610", null, "Beban Gaji Staf Kantor", "管理费用-职工薪酬", "GA_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_GA", 110),
            Item(tplMfg.Id, "620", null, "Beban Pemasaran & Pengiriman", "销售费用-推广与运费", "SELL_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_GA", 111),
            Item(tplMfg.Id, "630", null, "Beban Penyusutan Aset Kantor", "管理费用-办公资产折旧", "GA_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_GA", 112),
            Item(tplMfg.Id, "690", null, "Beban Denda & Sanksi Pajak", "税收滞纳金及罚款", "OTHER_EXP", false, FiscalCategory.NonDeductible100, "SPT_1B_OTH", 119),
            Item(tplMfg.Id, "710", null, "Pendapatan Bunga Bank", "银行利息收入", "OTHER_INC", false, FiscalCategory.FinalTax, "SPT_1B_OTH", 120),
            Item(tplMfg.Id, "721", null, "Beban Administrasi Bank", "银行手续费", "OTHER_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_OTH", 121),
            Item(tplMfg.Id, "722", null, "Beban Pajak Bunga Bank", "利息预扣税支出", "OTHER_EXP", false, FiscalCategory.FinalTax, "SPT_1B_OTH", 122)
        };

        var tradingItems = new List<CoaTemplateItem>
        {
            Item(tplTrading.Id, "111", null, "Kas", "库存现金", "CASH", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 10),
            Item(tplTrading.Id, "112", null, "Bank Operasional", "银行存款", "BANK", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 20),
            Item(tplTrading.Id, "113", null, "Piutang Usaha", "应收账款", "AR", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 30),
            Item(tplTrading.Id, "114", null, "Persediaan Barang Dagang", "库存商品", "INV", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 40),
            Item(tplTrading.Id, "116", null, "PPN Masukan", "增值税进项税额", "TAX_PREPAID", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 50),
            Item(tplTrading.Id, "118", null, "Peralatan & Inventaris Kantor", "办公设备", "FA", false, FiscalCategory.DeductibleNormal, "SPT_1A_FA", 60),
            Item(tplTrading.Id, "118-1", "118", "Akumulasi Penyusutan Peralatan", "累计折旧-办公设备", "ACCUM_DEP", false, FiscalCategory.DeductibleNormal, "SPT_1A_FA", 61),
            Item(tplTrading.Id, "210", null, "Hutang Usaha", "应付账款", "AP", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 70),
            Item(tplTrading.Id, "215", null, "PPN Keluaran", "增值税销项税额", "TAX_PAYABLE", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 71),
            Item(tplTrading.Id, "216", null, "Hutang PPh Final UMKM 0,5%", "应交小微企业所得税", "TAX_PAYABLE", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 72),
            Item(tplTrading.Id, "300", null, "Modal", "实收资本", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 80),
            Item(tplTrading.Id, "312", null, "Laba Ditahan", "未分配利润", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 81),
            Item(tplTrading.Id, "313", null, "Laba Periode Berjalan", "本年利润", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 82),
            Item(tplTrading.Id, "410", null, "Pendapatan Penjualan Dagang", "商品销售收入", "REV", false, FiscalCategory.DeductibleNormal, "SPT_1B_REV", 90),
            Item(tplTrading.Id, "500", null, "Pembelian Barang Dagang", "商品采购", "PURCHASE", false, FiscalCategory.DeductibleNormal, "SPT_1B_COGS", 100),
            Item(tplTrading.Id, "511", null, "Harga Pokok Penjualan (HPP)", "主营业务成本", "COGS", false, FiscalCategory.DeductibleNormal, "SPT_1B_COGS", 101),
            Item(tplTrading.Id, "610", null, "Beban Gaji Karyawan", "职工薪酬", "GA_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_GA", 110),
            Item(tplTrading.Id, "620", null, "Beban Sewa & Operasional Toko", "营业与租赁费用", "GA_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_GA", 111),
            Item(tplTrading.Id, "630", null, "Beban Penyusutan", "折旧费用", "GA_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_GA", 112),
            Item(tplTrading.Id, "710", null, "Pendapatan Bunga Bank", "银行利息收入", "OTHER_INC", false, FiscalCategory.FinalTax, "SPT_1B_OTH", 120),
            Item(tplTrading.Id, "721", null, "Beban Administrasi Bank", "银行手续费", "OTHER_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_OTH", 121)
        };

        var serviceItems = new List<CoaTemplateItem>
        {
            Item(tplService.Id, "111", null, "Kas", "库存现金", "CASH", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 10),
            Item(tplService.Id, "112", null, "Bank Operasional", "银行存款", "BANK", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 20),
            Item(tplService.Id, "113", null, "Piutang Jasa", "应收账款", "AR", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 30),
            Item(tplService.Id, "116", null, "PPh 23 Dibayar di Muka", "预扣所得税 PPh 23", "TAX_PREPAID", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 40),
            Item(tplService.Id, "210", null, "Hutang Usaha", "应付账款", "AP", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 50),
            Item(tplService.Id, "215", null, "Hutang PPh 21 & PPh 23", "应交税费", "TAX_PAYABLE", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 51),
            Item(tplService.Id, "300", null, "Modal", "实收资本", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 60),
            Item(tplService.Id, "312", null, "Laba Ditahan", "未分配利润", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 61),
            Item(tplService.Id, "313", null, "Laba Periode Berjalan", "本年利润", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 62),
            Item(tplService.Id, "410", null, "Pendapatan Jasa", "服务收入", "REV", false, FiscalCategory.DeductibleNormal, "SPT_1B_REV", 70),
            Item(tplService.Id, "510", null, "Beban Pokok Jasa & Subkontrak", "主营业务成本-服务支出", "COGS", false, FiscalCategory.DeductibleNormal, "SPT_1B_COGS", 80),
            Item(tplService.Id, "610", null, "Beban Gaji & Tunjangan", "职工薪酬", "GA_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_GA", 90),
            Item(tplService.Id, "620", null, "Beban Operasional Kantor", "日常运营费用", "GA_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_GA", 91),
            Item(tplService.Id, "710", null, "Pendapatan Bunga Bank", "银行利息收入", "OTHER_INC", false, FiscalCategory.FinalTax, "SPT_1B_OTH", 100)
        };

        var propItems = new List<CoaTemplateItem>
        {
            Item(tplProperty.Id, "111", null, "Kas", "库存现金", "CASH", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 10),
            Item(tplProperty.Id, "112", null, "Bank Operasional", "银行存款", "BANK", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 20),
            Item(tplProperty.Id, "114", null, "Persediaan Tanah & Unit", "开发产品存货", "INV", false, FiscalCategory.DeductibleNormal, "SPT_1A_CA", 30),
            Item(tplProperty.Id, "212", null, "Uang Muka Pelanggan", "预收客户款项", "OTHER_CL", false, FiscalCategory.DeductibleNormal, "SPT_1A_CL", 40),
            Item(tplProperty.Id, "300", null, "Modal", "实收资本", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 50),
            Item(tplProperty.Id, "312", null, "Laba Ditahan", "未分配利润", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 51),
            Item(tplProperty.Id, "313", null, "Laba Periode Berjalan", "本年利润", "EQUITY", false, FiscalCategory.DeductibleNormal, "SPT_1A_EQ", 52),
            Item(tplProperty.Id, "412", null, "Pendapatan Penjualan Unit", "房地产销售收入", "REV", false, FiscalCategory.FinalTax, "SPT_1B_REV", 60),
            Item(tplProperty.Id, "500", null, "Pembelian Bahan Bangunan", "建筑材料采购", "PURCHASE", false, FiscalCategory.FinalTax, "SPT_1B_COGS", 70),
            Item(tplProperty.Id, "512-2", null, "Biaya Gaji Tukang", "施工人工费用", "COGS_DL", false, FiscalCategory.FinalTax, "SPT_1B_COGS", 71),
            Item(tplProperty.Id, "610", null, "Biaya Gaji & Operasional Kantor", "管理及办公费用", "GA_EXP", false, FiscalCategory.DeductibleNormal, "SPT_1B_GA", 80)
        };

        db.CoaTemplateItems.AddRange(mfgItems);
        db.CoaTemplateItems.AddRange(tradingItems);
        db.CoaTemplateItems.AddRange(serviceItems);
        db.CoaTemplateItems.AddRange(propItems);
        await db.SaveChangesAsync(ct);
    }
}
