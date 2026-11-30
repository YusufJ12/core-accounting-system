using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Seeders;

public static class CompanyWorksheetTemplateSeeder
{
    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");

    public static async Task SeedAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        if (await db.WorksheetTemplates.AnyAsync(ct)) return;
        var now = DateTimeOffset.UtcNow;

        var ckpAcc = await db.Accounts.Where(a => a.CompanyId == CkpId).ToDictionaryAsync(a => a.Code, a => a.Id, ct);
        var sbmAcc = await db.Accounts.Where(a => a.CompanyId == SbmId).ToDictionaryAsync(a => a.Code, a => a.Id, ct);

        WorksheetColumn Col(Guid coId, Guid tplId, int ord, string hId, string hZh, string code, WorksheetDirection dir, Dictionary<string, Guid> map) =>
            new()
            {
                Id = Guid.NewGuid(),
                CompanyId = coId,
                TemplateId = tplId,
                ColumnOrder = ord,
                HeaderId = hId,
                HeaderZh = hZh,
                ContraAccountId = map[code],
                Direction = dir
            };

        var tpl1Id = Guid.NewGuid();
        var tpl1 = new WorksheetTemplate
        {
            Id = tpl1Id,
            CompanyId = CkpId,
            Code = "WS_MANDIRI_8888",
            NameId = "Rekening Koran Mandiri 1350033338888",
            NameZh = "曼迪利银行主户流水底稿 1350033338888",
            PrimaryAccountId = ckpAcc["112-1"],
            Description = "Rekap mutasi rekening koran Mandiri utama (Tarik Tunai, UTJ/NUP, Custom, Angsuran, Deposito, Bunga/Adm Bank).",
            IsActive = true,
            CreatedAt = now,
            Columns =
            [
                Col(CkpId, tpl1Id, 1, "Tarik Tunai", "提取现金", "111", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl1Id, 2, "NUP / UTJ", "意向定金", "411", WorksheetDirection.Inflow, ckpAcc),
                Col(CkpId, tpl1Id, 3, "Custom Bangunan", "定制工程款", "415", WorksheetDirection.Inflow, ckpAcc),
                Col(CkpId, tpl1Id, 4, "Angsuran / DP", "分期销售款", "412", WorksheetDirection.Inflow, ckpAcc),
                Col(CkpId, tpl1Id, 5, "Pendapatan IPL", "物业管理费", "416", WorksheetDirection.Inflow, ckpAcc),
                Col(CkpId, tpl1Id, 6, "Pencairan Deposito", "定期存款转回", "120", WorksheetDirection.Inflow, ckpAcc),
                Col(CkpId, tpl1Id, 7, "Bunga Bank", "利息收入", "413", WorksheetDirection.Inflow, ckpAcc),
                Col(CkpId, tpl1Id, 8, "Biaya Adm Bank", "银行手续费", "521", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl1Id, 9, "Pajak Bunga Bank", "利息预扣税", "515", WorksheetDirection.Outflow, ckpAcc)
            ]
        };

        var tpl2Id = Guid.NewGuid();
        var tpl2 = new WorksheetTemplate
        {
            Id = tpl2Id,
            CompanyId = CkpId,
            Code = "WS_MANDIRI_IPL",
            NameId = "Rekening Koran Mandiri IPL 1350033318880",
            NameZh = "曼迪利物业专户流水底稿 1350033318880",
            PrimaryAccountId = ckpAcc["112-1.2"],
            Description = "Rekap penerimaan IPL cluster & biaya/bunga rekening IPL.",
            IsActive = true,
            CreatedAt = now,
            Columns =
            [
                Col(CkpId, tpl2Id, 1, "Pendapatan IPL", "物业管理费", "416", WorksheetDirection.Inflow, ckpAcc),
                Col(CkpId, tpl2Id, 2, "Bunga Bank", "利息收入", "413", WorksheetDirection.Inflow, ckpAcc),
                Col(CkpId, tpl2Id, 3, "Biaya Adm Bank", "银行手续费", "521", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl2Id, 4, "Pajak Bunga Bank", "利息预扣税", "515", WorksheetDirection.Outflow, ckpAcc)
            ]
        };

        var tpl3Id = Guid.NewGuid();
        var tpl3 = new WorksheetTemplate
        {
            Id = tpl3Id,
            CompanyId = CkpId,
            Code = "WS_KAS_BIAYA",
            NameId = "Rekap Kas Keluar & Biaya Proyek",
            NameZh = "现金支出与工程费用底稿",
            PrimaryAccountId = ckpAcc["111"],
            Description = "Kertas kerja pengeluaran kas harian (Material, Gaji Karyawan, Upah Tukang, Komisi, Operasional, Pajak).",
            IsActive = true,
            CreatedAt = now,
            Columns =
            [
                Col(CkpId, tpl3Id, 1, "Pembelian Material", "建材采购", "500", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl3Id, 2, "Gaji Karyawan", "员工薪酬", "512-1", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl3Id, 3, "Gaji Tukang", "施工工资", "512-2", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl3Id, 4, "Gaji Komisi", "销售佣金", "512-3", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl3Id, 5, "Listrik & Air", "水电公用费", "513", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl3Id, 6, "Biaya Lain-Lain", "其他费用", "516", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl3Id, 7, "Biaya Operasional", "运营费用", "517", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl3Id, 8, "Perlengkapan Kantor", "办公用品", "522", WorksheetDirection.Outflow, ckpAcc),
                Col(CkpId, tpl3Id, 9, "Biaya PPh 21", "代缴个税 PPh21", "523", WorksheetDirection.Outflow, ckpAcc)
            ]
        };

        var tplSbmId = Guid.NewGuid();
        var tplSbm = new WorksheetTemplate
        {
            Id = tplSbmId,
            CompanyId = SbmId,
            Code = "WS_SBM_KAS",
            NameId = "Rekap Kas Operasional & Pabrik",
            NameZh = "工厂与日常现金支出底稿",
            PrimaryAccountId = sbmAcc["111"],
            Description = "Input cepat pengeluaran kas pabrik & operasional PT. Sinar Baja Manufaktur.",
            IsActive = true,
            CreatedAt = now,
            Columns =
            [
                Col(SbmId, tplSbmId, 1, "Pemakaian Bahan Baku", "直接材料消耗", "510", WorksheetDirection.Outflow, sbmAcc),
                Col(SbmId, tplSbmId, 2, "Upah BTKL Pabrik", "直接人工费用", "520", WorksheetDirection.Outflow, sbmAcc),
                Col(SbmId, tplSbmId, 3, "BOP Listrik Pabrik", "车间水电动力", "531", WorksheetDirection.Outflow, sbmAcc),
                Col(SbmId, tplSbmId, 4, "Gaji Staf Kantor", "管理费用-薪酬", "610", WorksheetDirection.Outflow, sbmAcc)
            ]
        };

        db.WorksheetTemplates.AddRange(tpl1, tpl2, tpl3, tplSbm);
        await db.SaveChangesAsync(ct);
    }
}
