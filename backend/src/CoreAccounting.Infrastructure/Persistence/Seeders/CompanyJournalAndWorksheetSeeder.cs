using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Seeders;

public static class CompanyJournalAndWorksheetSeeder
{
    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly Guid AccntId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid ClientAdminId = Guid.Parse("22222222-2222-2222-2222-222222222203");

    public static async Task SeedAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        await SeedWorksheetTemplatesAsync(db, ct);
        await SeedJournalsAsync(db, ct);
    }

    private static async Task SeedWorksheetTemplatesAsync(CoreAccountingDbContext db, CancellationToken ct)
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

    private static async Task SeedJournalsAsync(CoreAccountingDbContext db, CancellationToken ct)
    {
        if (await db.JournalEntries.AnyAsync(ct)) return;
        var now = DateTimeOffset.UtcNow;

        var ckpAcc = await db.Accounts.Where(a => a.CompanyId == CkpId).ToDictionaryAsync(a => a.Code, a => a.Id, ct);
        var ckpProj = await db.CompanyProjects.Where(p => p.CompanyId == CkpId).ToDictionaryAsync(p => p.Code, p => p.Id, ct);
        var sbmAcc = await db.Accounts.Where(a => a.CompanyId == SbmId).ToDictionaryAsync(a => a.Code, a => a.Id, ct);

        void AddEntry(
            Guid coId, string jNum, DateOnly date, string refNo, JournalSourceType src, JournalStatus status,
            string desc, Guid userId, string userName, UserOriginType origin,
            params (string Code, string? Proj, string Desc, decimal D, decimal K)[] rawLines)
        {
            var eId = Guid.NewGuid();
            var accMap = coId == CkpId ? ckpAcc : sbmAcc;
            var lines = rawLines.Select((x, idx) => new JournalLine
            {
                Id = Guid.NewGuid(),
                CompanyId = coId,
                JournalEntryId = eId,
                LineNo = idx + 1,
                AccountId = accMap[x.Code],
                ProjectId = x.Proj != null && coId == CkpId && ckpProj.TryGetValue(x.Proj, out var pid) ? pid : null,
                Description = x.Desc,
                Debit = x.D,
                Credit = x.K
            }).ToList();

            db.JournalEntries.Add(new JournalEntry
            {
                Id = eId,
                CompanyId = coId,
                JournalNumber = jNum,
                EntryDate = date,
                Year = date.Year,
                Month = date.Month,
                ReferenceNo = refNo,
                SourceType = src,
                Status = status,
                Description = desc,
                TotalDebit = lines.Sum(l => l.Debit),
                TotalCredit = lines.Sum(l => l.Credit),
                CreatedByUserId = userId,
                CreatedByName = userName,
                CreatedByOrigin = origin,
                ReviewedByUserId = status == JournalStatus.Posted ? userId : null,
                ReviewedByName = status == JournalStatus.Posted ? userName : null,
                ReviewedAt = status == JournalStatus.Posted ? now : null,
                CreatedAt = now,
                UpdatedAt = now,
                Lines = lines
            });
        }

        var jan31 = new DateOnly(2026, 1, 31);
        void CkpJan(int seq, string refNo, string desc, params (string Code, string Desc, decimal D, decimal K)[] lines) =>
            AddEntry(
                CkpId, $"JV-202601-{seq:D4}", jan31, refNo, JournalSourceType.GeneralJournal, JournalStatus.Posted,
                desc, AccntId, "Rina Wijaya, S.Ak", UserOriginType.InternalFirm,
                lines.Select(x => (x.Code, (string?)null, x.Desc, x.D, x.K)).ToArray());

        // 18 exact entries from client's January 2026 CKP Excel (Sum Debit = Sum Credit = 1,698,339,877.14)
        CkpJan(1, "PEMBELIAN", "Rekap Pembelian Bahan Bangunan Jan 2026",
            ("500", "Pembelian Bahan Bangunan", 240_983_830.00m, 0m),
            ("111", "Kas", 0m, 240_983_830.00m));

        CkpJan(2, "BIAYA-KAS", "Rekap Biaya Operasional & Tukang Jan 2026",
            ("512-1", "Biaya Gaji Karyawan", 57_532_000.00m, 0m),
            ("512-2", "Biaya Gaji Tukang", 170_233_000.00m, 0m),
            ("512-3", "Biaya Gaji Komisi", 10_000_000.00m, 0m),
            ("516", "Biaya Lain Lain", 7_191_100.00m, 0m),
            ("513", "Biaya Listrik, Air, Dll", 4_920_515.00m, 0m),
            ("517", "Biaya Operasional", 8_360_000.00m, 0m),
            ("522", "Biaya Perlengkapan Kantor", 349_000.00m, 0m),
            ("523", "Biaya PPh 21 + KMS", 672_500.00m, 0m),
            ("111", "Kas", 0m, 259_258_115.00m));

        CkpJan(3, "BANK MANDIRI", "Tarik Tunai Bank Mandiri 1350033338888",
            ("111", "Kas (tarik tunai)", 640_000_000.00m, 0m),
            ("112-1", "Bank Mandiri 1350033338888", 0m, 640_000_000.00m));

        CkpJan(4, "BANK MANDIRI", "Penerimaan UTJ & NUP Bank Mandiri",
            ("112-1", "Bank Mandiri 1350033338888", 2_000_000.00m, 0m),
            ("411", "NOP dan UTJ (Mandiri)", 0m, 2_000_000.00m));

        CkpJan(5, "BANK MANDIRI", "Pendapatan Custom Bangunan (Kav 22, B30, C42, B21)",
            ("112-1", "Bank Mandiri 1350033338888", 130_869_500.00m, 0m),
            ("415", "Pendapatan Custom Bangunan", 0m, 130_869_500.00m));

        CkpJan(6, "BANK MANDIRI", "Penerimaan Cicilan Penjualan Unit B18",
            ("112-1", "Bank Mandiri 1350033338888", 10_000_000.00m, 0m),
            ("412", "Pendapatan Penjualan", 0m, 10_000_000.00m));

        CkpJan(7, "BANK MANDIRI", "Penerimaan IPL via Rekening Mandiri Utama",
            ("112-1", "Bank Mandiri 1350033338888", 360_000.00m, 0m),
            ("416", "Pendapatan IPL", 0m, 360_000.00m));

        CkpJan(8, "BANK MANDIRI", "Pencairan Deposito ke Rekening Mandiri",
            ("112-1", "Bank Mandiri 1350033338888", 410_000_000.00m, 0m),
            ("120", "Deposito", 0m, 410_000_000.00m));

        CkpJan(9, "BANK MANDIRI", "Pendapatan Bunga Bank Mandiri 1350033338888",
            ("112-1", "Bank Mandiri 1350033338888", 138_981.60m, 0m),
            ("413", "Pendapatan Bunga Mandiri", 0m, 138_981.60m));

        CkpJan(10, "BANK MANDIRI", "Biaya Administrasi Bank Mandiri 1350033338888",
            ("521", "Biaya Adm Bank Mandiri", 25_000.00m, 0m),
            ("112-1", "Bank Mandiri 1350033338888", 0m, 25_000.00m));

        CkpJan(11, "BANK MANDIRI", "Pajak Bunga Bank Mandiri 1350033338888",
            ("515", "Biaya Pajak Bunga Mandiri", 27_796.32m, 0m),
            ("112-1", "Bank Mandiri 1350033338888", 0m, 27_796.32m));

        CkpJan(12, "MANDIRI-IPL", "Penerimaan IPL Cluster Mandiri 1350033318880",
            ("112-1.2", "Bank Mandiri IPL", 4_557_000.00m, 0m),
            ("416", "Pendapatan IPL", 0m, 4_557_000.00m));

        CkpJan(13, "MANDIRI-IPL", "Biaya Administrasi Bank Mandiri IPL",
            ("521", "Biaya Adm Bank Mandiri IPL", 25_000.00m, 0m),
            ("112-1.2", "Bank Mandiri IPL", 0m, 25_000.00m));

        CkpJan(14, "MANDIRI-IPL", "Pendapatan Bunga Bank Mandiri IPL",
            ("112-1.2", "Bank Mandiri IPL", 10_173.52m, 0m),
            ("413", "Pendapatan Bunga Mandiri IPL", 0m, 10_173.52m));

        CkpJan(15, "MANDIRI-IPL", "Pajak Bunga Bank Mandiri IPL",
            ("515", "Biaya Pajak Bunga Mandiri IPL", 2_034.70m, 0m),
            ("112-1.2", "Bank Mandiri IPL", 0m, 2_034.70m));

        CkpJan(16, "BANK OCBC", "Pendapatan Bunga Bank OCBC",
            ("112-3", "Bank OCBC", 10_372.00m, 0m),
            ("413", "Pendapatan Bunga OCBC", 0m, 10_372.00m));

        CkpJan(17, "BANK OCBC", "Pajak Bunga Bank OCBC",
            ("515", "Biaya Pajak Bunga OCBC", 2_074.00m, 0m),
            ("112-3", "Bank OCBC", 0m, 2_074.00m));

        CkpJan(18, "BANK OCBC", "Biaya Administrasi Bank OCBC",
            ("521", "Biaya Adm Bank OCBC", 30_000.00m, 0m),
            ("112-3", "Bank OCBC", 0m, 30_000.00m));

        // Row 70-71: Bank Permata adm 40,000 -> total 19th Jan entry wait: earlier script had 18 or 19? Let's count: Row 8,11,22,25,28,31,34,37,40,43,46,49,52,55,58,61,64,67,70 = 19!
        CkpJan(19, "BANK PERMATA", "Biaya Administrasi Bank Permata",
            ("521", "Biaya Adm Bank Permata", 40_000.00m, 0m),
            ("112-2", "Bank Permata", 0m, 40_000.00m));

        // 1 PendingReview entry in February 2026 from ClientAdmin for maker-checker demo
        AddEntry(
            CkpId, "JV-202602-0001", new DateOnly(2026, 2, 2), "IPL-FEB-01",
            JournalSourceType.GeneralJournal, JournalStatus.PendingReview,
            "Penerimaan IPL Februari 2026 Unit B18 (Input Admin Klien)",
            ClientAdminId, "Sari Dewi (Admin PT CKP)", UserOriginType.ExternalClient,
            ("112-1.2", "B18", "Setoran IPL Feb 2026 B18", 360_000.00m, 0m),
            ("416", "B18", "Pendapatan IPL B18", 0m, 360_000.00m));

        // Balanced Opening Balance on SBM (Manufacturing)
        AddEntry(
            SbmId, "OB-2026-0001", new DateOnly(2026, 1, 1), "SALDO-AWAL-2026",
            JournalSourceType.OpeningBalance, JournalStatus.Posted,
            "Saldo Awal Neraca Tahun Buku 2026 PT. Sinar Baja Manufaktur",
            AccntId, "Rina Wijaya, S.Ak", UserOriginType.InternalFirm,
            ("111", null, "Saldo Awal Kas Besar", 250_000_000.00m, 0m),
            ("112", null, "Saldo Awal Bank Operasional", 1_650_000_000.00m, 0m),
            ("114-1", null, "Persediaan Awal Bahan Baku Baja", 950_000_000.00m, 0m),
            ("121", null, "Mesin & Peralatan Pabrik Awal", 2_000_000_000.00m, 0m),
            ("210", null, "Hutang Usaha Awal", 0m, 850_000_000.00m),
            ("300", null, "Modal Disetor Awal", 0m, 4_000_000_000.00m));

        await db.SaveChangesAsync(ct);
    }
}
