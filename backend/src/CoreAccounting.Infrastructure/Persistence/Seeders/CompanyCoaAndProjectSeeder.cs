using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Seeders;

public static class CompanyCoaAndProjectSeeder
{
    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");

    public static async Task SeedAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        if (await db.Accounts.AnyAsync(ct)) return;

        var typeMap = await db.AccountTypes.ToDictionaryAsync(x => x.Code, x => x, ct);
        var sptMap = await db.SptAccountMappings.ToDictionaryAsync(x => x.Code, x => x.Id, ct);
        var now = DateTimeOffset.UtcNow;

        SeedCkpAccounts(db, typeMap, sptMap, now);
        SeedCkpProjects(db, now);
        await SeedSbmFromTemplateAsync(db, typeMap, sptMap, now, ct);

        await db.SaveChangesAsync(ct);
    }

    private static void SeedCkpAccounts(
        CoreAccountingDbContext db,
        Dictionary<string, AccountType> typeMap,
        Dictionary<string, Guid> sptMap,
        DateTimeOffset now)
    {
        var created = new Dictionary<string, Account>();

        void Add(string code, string? parentCode, string id, string zh, string typeCode, FiscalCategory? fcOverride, string sptCode)
        {
            var type = typeMap[typeCode];
            Guid? parentId = parentCode != null && created.TryGetValue(parentCode, out var p) ? p.Id : null;
            var acc = new Account
            {
                Id = Guid.NewGuid(),
                CompanyId = CkpId,
                Code = code,
                ParentId = parentId,
                NameId = id,
                NameZh = zh,
                AccountTypeId = type.Id,
                NormalBalance = type.NormalBalance,
                IsHeader = false,
                FiscalCategory = fcOverride ?? type.DefaultFiscalCategory,
                SptMappingId = sptMap.GetValueOrDefault(sptCode),
                IsActive = true,
                CreatedAt = now
            };
            created[code] = acc;
            db.Accounts.Add(acc);
        }

        Add("111", null, "Kas", "库存现金", "CASH", null, "SPT_1A_CA");
        Add("112", null, "Bank BNI", "BNI 银行存款", "BANK", null, "SPT_1A_CA");
        Add("112-1", null, "Bank Mandiri 1350033338888", "曼迪利银行 1350033338888", "BANK", null, "SPT_1A_CA");
        Add("112-1.1", "112-1", "Bank Mandiri 1350020002158", "曼迪利银行 1350020002158", "BANK", null, "SPT_1A_CA");
        Add("112-1.2", "112-1", "Bank Mandiri IPL 1350033318880", "曼迪利物业专户 1350033318880", "BANK", null, "SPT_1A_CA");
        Add("112-2", null, "Bank Permata", "百利银行存款", "BANK", null, "SPT_1A_CA");
        Add("112-3", null, "Bank OCBC", "华侨银行存款", "BANK", null, "SPT_1A_CA");
        Add("113", null, "Piutang Usaha", "应收账款", "AR", null, "SPT_1A_CA");
        Add("114", null, "Persediaan", "存货", "INV", null, "SPT_1A_CA");
        Add("115", null, "Down Payment/ Persekot", "预付账款", "OTHER_CA", null, "SPT_1A_CA");
        Add("116", null, "PPN Masukan", "增值税进项税额", "TAX_PREPAID", null, "SPT_1A_CA");
        Add("117", null, "PPN Keluaran", "增值税销项税额", "TAX_PAYABLE", null, "SPT_1A_CL");
        Add("118", null, "Peralatan kantor", "办公设备", "FA", null, "SPT_1A_FA");
        Add("120", null, "Deposito", "定期存款", "OTHER_CA", null, "SPT_1A_CA");
        Add("121", null, "Perlengkapan Kantor", "办公用品", "OTHER_CA", null, "SPT_1A_CA");
        Add("122", null, "Bangunan", "房屋及建筑物", "FA", null, "SPT_1A_FA");
        Add("123", null, "Kendaraan", "运输设备", "FA", null, "SPT_1A_FA");
        Add("123-1", "123", "Penyusutan Kendaraan", "累计折旧-运输设备", "ACCUM_DEP", null, "SPT_1A_FA");
        Add("210", null, "Hutang Usaha", "应付账款", "AP", null, "SPT_1A_CL");
        Add("211", null, "Hutang Bank", "银行借款", "AP", null, "SPT_1A_CL");
        Add("212", null, "Uang Muka Pelanggan", "预收客户款项", "OTHER_CL", null, "SPT_1A_CL");
        Add("300", null, "Modal", "实收资本", "EQUITY", null, "SPT_1A_EQ");
        Add("311", null, "Prive", "所有者提取", "CONTRA_EQUITY", FiscalCategory.NonDeductible100, "SPT_1A_EQ");
        Add("312", null, "Laba Ditahan", "未分配利润", "EQUITY", null, "SPT_1A_EQ");
        Add("313", null, "Laba Periode Berjalan", "本年利润", "EQUITY", null, "SPT_1A_EQ");
        Add("411", null, "Uang Tanda Jadi", "意向定金收入", "REV", FiscalCategory.FinalTax, "SPT_1B_REV");
        Add("412", null, "Pendapatan Penjualan", "销售收入", "REV", FiscalCategory.FinalTax, "SPT_1B_REV");
        Add("413", null, "Pendapatan Bunga", "银行利息收入", "OTHER_INC", FiscalCategory.FinalTax, "SPT_1B_OTH");
        Add("414", null, "Pendapatan Bunga Deposito", "定期存款利息收入", "OTHER_INC", FiscalCategory.FinalTax, "SPT_1B_OTH");
        Add("415", null, "Pendapatan Custom Bangunan", "定制工程收入", "REV", FiscalCategory.FinalTax, "SPT_1B_REV");
        Add("416", null, "Pendapatan IPL", "物业管理费收入", "REV", FiscalCategory.DeductibleNormal, "SPT_1B_REV");
        Add("417", null, "Pendapatan Indihome", "网络服务代收收入", "REV", FiscalCategory.DeductibleNormal, "SPT_1B_REV");
        Add("500", null, "Pembelian Bahan Bangunan", "建筑材料采购", "PURCHASE", FiscalCategory.FinalTax, "SPT_1B_COGS");
        Add("511", null, "HPP", "主营业务成本", "COGS", FiscalCategory.FinalTax, "SPT_1B_COGS");
        Add("512-1", null, "Biaya Gaji Karyawan", "员工薪酬", "GA_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("512-2", null, "Biaya Gaji Tukang", "施工工人工资", "COGS_DL", FiscalCategory.FinalTax, "SPT_1B_COGS");
        Add("512-3", null, "Biaya Gaji Komisi", "销售佣金费用", "SELL_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("513", null, "Biaya Listrik, Air, Dll", "水电及公用事业费", "GA_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("514", null, "Biaya Pajak", "税务支出（不可抵扣）", "GA_EXP", FiscalCategory.NonDeductible100, "SPT_1B_GA");
        Add("515", null, "Biaya Pajak Bunga Bank", "银行利息预扣税", "OTHER_EXP", FiscalCategory.FinalTax, "SPT_1B_OTH");
        Add("516", null, "Biaya Lain Lain", "其他费用", "GA_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("517", null, "Biaya Operasional", "日常运营费用", "GA_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("518", null, "Biaya Pemeliharaan", "维护修理费用", "GA_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("519", null, "Biaya Penyusutan", "折旧费用", "GA_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("520", null, "Biaya PBB", "土地与建筑税 (PBB)", "GA_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("521", null, "Biaya Adm Bank", "银行手续费", "OTHER_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_OTH");
        Add("522", null, "Biaya perlengkapan kantor", "办公用品费用", "GA_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("523", null, "Biaya Pph 21", "公司承担个人所得税 PPh 21", "GA_EXP", FiscalCategory.NonDeductible100, "SPT_1B_GA");
        Add("524", null, "Biaya Sampah", "垃圾清运费用", "GA_EXP", FiscalCategory.DeductibleNormal, "SPT_1B_GA");
        Add("525", null, "Biaya untuk bangun kos", "出租屋建设支出", "COGS_DL", FiscalCategory.FinalTax, "SPT_1B_COGS");
        Add("526", null, "Biaya denda pajak", "税务罚款与滞纳金", "OTHER_EXP", FiscalCategory.NonDeductible100, "SPT_1B_OTH");
    }

    private static void SeedCkpProjects(CoreAccountingDbContext db, DateTimeOffset now)
    {
        CompanyProject P(Guid cid, string code, string id, string zh, string cat) =>
            new() { Id = Guid.NewGuid(), CompanyId = cid, Code = code, NameId = id, NameZh = zh, Category = cat, IsActive = true, CreatedAt = now };

        var ckpUnits = new[]
        {
            P(CkpId, "KAV-10", "Kavling 10", "10号地块", "Kavling"),
            P(CkpId, "KAV-17", "Kavling 17", "17号地块", "Kavling"),
            P(CkpId, "KAV-21", "Kavling 21", "21号地块", "Kavling"),
            P(CkpId, "KAV-22", "Kavling 22", "22号地块", "Kavling"),
            P(CkpId, "KAV-29", "Kavling 29", "29号地块", "Kavling"),
            P(CkpId, "KAV-38", "Kavling 38", "38号地块", "Kavling"),
            P(CkpId, "KAV-41", "Kavling 41", "41号地块", "Kavling"),
            P(CkpId, "KAV-43", "Kavling 43", "43号地块", "Kavling"),
            P(CkpId, "KAV-47", "Kavling 47", "47号地块", "Kavling"),
            P(CkpId, "KAV-49", "Kavling 49", "49号地块", "Kavling"),
            P(CkpId, "B18", "Unit Blok B18", "B18号住宅", "Unit"),
            P(CkpId, "B30", "Unit Blok B30", "B30号住宅", "Unit"),
            P(CkpId, "C42", "Unit Blok C42", "C42号住宅", "Unit"),
            P(CkpId, "GATE-KANTOR", "Pos Gate & Kantor Pemasaran", "大门岗亭与售楼处", "Fasilitas"),
            P(SbmId, "LINE-A", "Lini Produksi Baja A", "A号钢材生产线", "Pabrik"),
            P(SbmId, "LINE-B", "Lini Produksi Baja B", "B号钢材生产线", "Pabrik"),
            P(SbmId, "QC-WH", "Gudang & Quality Control", "仓储与品控部门", "Gudang"),
            P(SbmId, "OFFICE", "Kantor Pusat Cikarang", "芝卡朗总部办公区", "Kantor")
        };

        db.CompanyProjects.AddRange(ckpUnits);
    }

    private static async Task SeedSbmFromTemplateAsync(
        CoreAccountingDbContext db,
        Dictionary<string, AccountType> typeMap,
        Dictionary<string, Guid> sptMap,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var items = await db.CoaTemplateItems
            .Where(i => i.Template!.Code == "TPL_MANUFACTURING")
            .OrderBy(i => i.SortOrder)
            .ToListAsync(ct);

        var created = new Dictionary<string, Account>();
        foreach (var item in items.Where(i => i.ParentCode == null))
        {
            var t = typeMap[item.AccountTypeCode];
            var acc = new Account
            {
                Id = Guid.NewGuid(),
                CompanyId = SbmId,
                Code = item.Code,
                ParentId = null,
                NameId = item.NameId,
                NameZh = item.NameZh,
                AccountTypeId = t.Id,
                NormalBalance = t.NormalBalance,
                IsHeader = item.IsHeader,
                FiscalCategory = item.FiscalCategory,
                SptMappingId = item.SptMappingCode != null ? sptMap.GetValueOrDefault(item.SptMappingCode) : null,
                IsActive = true,
                CreatedAt = now
            };
            created[item.Code] = acc;
            db.Accounts.Add(acc);
        }

        foreach (var item in items.Where(i => i.ParentCode != null))
        {
            var t = typeMap[item.AccountTypeCode];
            var acc = new Account
            {
                Id = Guid.NewGuid(),
                CompanyId = SbmId,
                Code = item.Code,
                ParentId = created.TryGetValue(item.ParentCode!, out var p) ? p.Id : null,
                NameId = item.NameId,
                NameZh = item.NameZh,
                AccountTypeId = t.Id,
                NormalBalance = t.NormalBalance,
                IsHeader = item.IsHeader,
                FiscalCategory = item.FiscalCategory,
                SptMappingId = item.SptMappingCode != null ? sptMap.GetValueOrDefault(item.SptMappingCode) : null,
                IsActive = true,
                CreatedAt = now
            };
            created[item.Code] = acc;
            db.Accounts.Add(acc);
        }
    }
}
