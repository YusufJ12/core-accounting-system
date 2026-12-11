using System.Text;
using ClosedXML.Excel;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public sealed record CoaExcelImportResultDto(int CreatedCount, int UpdatedCount, IReadOnlyList<string> Errors);

public sealed record OpeningBalanceImportResultDto(string JournalNumber, decimal TotalDebit, decimal TotalCredit);

public static class MasterExcelImportService
{
    private static string L(string id, string zh, string lang) =>
        lang.Equals("zh", StringComparison.OrdinalIgnoreCase) ? zh : id;

    public static async Task<(string debitCode, string creditCode, string projectCode, List<Account> leafAccounts, List<CompanyProject> projects)>
        LoadSampleContextAsync(CoreAccountingDbContext db, CancellationToken ct)
    {
        var leafAccounts = await db.Accounts
            .Include(a => a.AccountType)
            .Where(a => !a.IsHeader && a.IsActive)
            .OrderBy(a => a.Code)
            .AsNoTracking()
            .ToListAsync(ct);

        var projects = await db.CompanyProjects
            .Where(p => p.IsActive)
            .OrderBy(p => p.Code)
            .AsNoTracking()
            .ToListAsync(ct);

        var debitAcc = leafAccounts.FirstOrDefault(a => a.AccountType?.Code is "CASH" or "BANK")
                       ?? leafAccounts.FirstOrDefault(a => a.NormalBalance == NormalBalance.Debit)
                       ?? leafAccounts.FirstOrDefault();
        var creditAcc = leafAccounts.FirstOrDefault(a => a.AccountType?.ReportPosition == ReportPosition.IncomeStatement && a.NormalBalance == NormalBalance.Credit)
                        ?? leafAccounts.FirstOrDefault(a => a.Id != debitAcc?.Id && a.NormalBalance == NormalBalance.Credit)
                        ?? leafAccounts.LastOrDefault(a => a.Id != debitAcc?.Id);

        return (debitAcc?.Code ?? "111", creditAcc?.Code ?? "411", projects.FirstOrDefault()?.Code ?? string.Empty, leafAccounts, projects);
    }

    public static async Task<byte[]> BuildJournalTemplateCsvAsync(CoreAccountingDbContext db, int year, string lang, CancellationToken ct)
    {
        var (dCode, cCode, projCode, _, _) = await LoadSampleContextAsync(db, ct);
        var dateStr = $"{year}-02-05";
        var hdr = lang.Equals("zh", StringComparison.OrdinalIgnoreCase)
            ? "日期,参考号,摘要,科目代码,项目代码(可选),借方,贷方"
            : "Tanggal,NoRef,Keterangan,KodeAkun,KodeProyek (Opsional),Debit,Kredit";
        var descD = L("Penerimaan Kas/Bank", "收款入账", lang);
        var descC = L("Pendapatan Usaha", "营业收入", lang);
        var csv = $"{hdr}\n{dateStr},REF-001,{descD},{dCode},{projCode},1000000,0\n{dateStr},REF-001,{descC},{cCode},,0,1000000\n";
        return Encoding.UTF8.GetBytes(csv);
    }

    public static async Task<byte[]> BuildJournalTemplateXlsxAsync(CoreAccountingDbContext db, int year, string lang, CancellationToken ct)
    {
        var (dCode, cCode, projCode, leafAccounts, projects) = await LoadSampleContextAsync(db, ct);
        var dateStr = $"{year}-02-05";

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("IMPORT_JURNAL");
        string[] headers = lang.Equals("zh", StringComparison.OrdinalIgnoreCase)
            ? ["日期", "参考号", "摘要", "科目代码", "项目代码(可选)", "借方", "贷方"]
            : ["Tanggal", "NoRef", "Keterangan", "KodeAkun", "KodeProyek (Opsional)", "Debit", "Kredit"];

        for (var i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
        }

        ws.Cell(2, 1).Value = dateStr;
        ws.Cell(2, 2).Value = "REF-001";
        ws.Cell(2, 3).Value = L("Penerimaan Kas/Bank", "收款入账", lang);
        ws.Cell(2, 4).Value = dCode;
        ws.Cell(2, 5).Value = projCode;
        ws.Cell(2, 6).Value = 1000000m;
        ws.Cell(2, 7).Value = 0m;

        ws.Cell(3, 1).Value = dateStr;
        ws.Cell(3, 2).Value = "REF-001";
        ws.Cell(3, 3).Value = L("Pendapatan Usaha", "营业收入", lang);
        ws.Cell(3, 4).Value = cCode;
        ws.Cell(3, 5).Value = "";
        ws.Cell(3, 6).Value = 0m;
        ws.Cell(3, 7).Value = 1000000m;

        var refSheet = wb.Worksheets.Add(L("Referensi_Akun", "科目与项目参考", lang));
        refSheet.Cell(1, 1).Value = L("Kode Akun", "科目代码", lang);
        refSheet.Cell(1, 2).Value = L("Nama (ID)", "印尼语名称", lang);
        refSheet.Cell(1, 3).Value = L("Nama (中文)", "中文名称", lang);
        refSheet.Cell(1, 4).Value = L("Saldo Normal", "余额方向", lang);
        refSheet.Cell(1, 6).Value = L("Kode Proyek (Opsional)", "项目代码(可选)", lang);
        refSheet.Cell(1, 7).Value = L("Nama Proyek", "项目名称", lang);
        refSheet.Range(1, 1, 1, 7).Style.Font.Bold = true;

        for (var i = 0; i < leafAccounts.Count; i++)
        {
            var a = leafAccounts[i];
            refSheet.Cell(i + 2, 1).Value = a.Code;
            refSheet.Cell(i + 2, 2).Value = a.NameId;
            refSheet.Cell(i + 2, 3).Value = a.NameZh;
            refSheet.Cell(i + 2, 4).Value = a.NormalBalance.ToString();
        }
        for (var i = 0; i < projects.Count; i++)
        {
            var p = projects[i];
            refSheet.Cell(i + 2, 6).Value = p.Code;
            refSheet.Cell(i + 2, 7).Value = L(p.NameId, p.NameZh ?? p.NameId, lang);
        }

        return ExcelExportService.ToBytes(wb);
    }

    public static async Task<byte[]> BuildCoaTemplateXlsxAsync(CoreAccountingDbContext db, string lang, CancellationToken ct)
    {
        var types = await db.AccountTypes.OrderBy(t => t.Code).AsNoTracking().ToListAsync(ct);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("IMPORT_COA");
        string[] hdrs = lang.Equals("zh", StringComparison.OrdinalIgnoreCase)
            ? ["科目代码", "上级代码", "印尼语名称", "中文名称(可选)", "类别代码", "余额方向(Debit/Credit)", "标题科目(Y/N)", "税务分类"]
            : ["KodeAkun", "KodeInduk", "NamaId", "NamaZh (Opsional)", "KodeTipeAkun", "SaldoNormal(Debit/Credit)", "Header(Y/N)", "KategoriFiskal"];
        for (var i = 0; i < hdrs.Length; i++)
        {
            ws.Cell(1, i + 1).Value = hdrs[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
        }
        ws.Cell(2, 1).Value = "111-9";
        ws.Cell(2, 2).Value = "";
        ws.Cell(2, 3).Value = "Kas Kecil Operasional";
        ws.Cell(2, 4).Value = "日常备用金";
        ws.Cell(2, 5).Value = types.FirstOrDefault(t => t.Code == "CASH")?.Code ?? types.FirstOrDefault()?.Code ?? "CASH";
        ws.Cell(2, 6).Value = "Debit";
        ws.Cell(2, 7).Value = "N";
        ws.Cell(2, 8).Value = nameof(FiscalCategory.DeductibleNormal);

        ws.Cell(3, 1).Value = "112-9";
        ws.Cell(3, 2).Value = "";
        ws.Cell(3, 3).Value = "Bank Operasional";
        ws.Cell(3, 4).Value = "";
        ws.Cell(3, 5).Value = types.FirstOrDefault(t => t.Code == "BANK")?.Code ?? "BANK";
        ws.Cell(3, 6).Value = "Debit";
        ws.Cell(3, 7).Value = "N";
        ws.Cell(3, 8).Value = nameof(FiscalCategory.DeductibleNormal);

        ws.Cell(4, 1).Value = "621-9";
        ws.Cell(4, 2).Value = "";
        ws.Cell(4, 3).Value = "Beban Operasional Lainnya";
        ws.Cell(4, 4).Value = "";
        ws.Cell(4, 5).Value = types.FirstOrDefault(t => t.Code == "GA_EXP")?.Code ?? "GA_EXP";
        ws.Cell(4, 6).Value = "Debit";
        ws.Cell(4, 7).Value = "N";
        ws.Cell(4, 8).Value = nameof(FiscalCategory.DeductibleNormal);

        var refSheetName = L("Referensi_TipeAkun", "科目类别参考", lang);
        var refWs = wb.Worksheets.Add(refSheetName);
        refWs.Cell(1, 1).Value = "KodeTipeAkun";
        refWs.Cell(1, 2).Value = "Nama ID";
        refWs.Cell(1, 3).Value = "Nama 中文";
        refWs.Cell(1, 4).Value = "SaldoNormal";
        refWs.Cell(1, 6).Value = "KategoriFiskal";
        refWs.Range(1, 1, 1, 6).Style.Font.Bold = true;
        for (var i = 0; i < types.Count; i++)
        {
            refWs.Cell(i + 2, 1).Value = types[i].Code;
            refWs.Cell(i + 2, 2).Value = types[i].NameId;
            refWs.Cell(i + 2, 3).Value = types[i].NameZh;
            refWs.Cell(i + 2, 4).Value = types[i].NormalBalance.ToString();
        }
        var fCats = Enum.GetNames<FiscalCategory>();
        for (var i = 0; i < fCats.Length; i++) refWs.Cell(i + 2, 6).Value = fCats[i];

        var lastTypeRow = Math.Max(2, types.Count + 1);
        var lastFiscRow = Math.Max(2, fCats.Length + 1);
        ws.Range(2, 5, 500, 5).CreateDataValidation().List(refWs.Range(2, 1, lastTypeRow, 1));
        ws.Range(2, 6, 500, 6).CreateDataValidation().List("\"Debit,Credit\"", true);
        ws.Range(2, 7, 500, 7).CreateDataValidation().List("\"N,Y\"", true);
        ws.Range(2, 8, 500, 8).CreateDataValidation().List(refWs.Range(2, 6, lastFiscRow, 6));

        return ExcelExportService.ToBytes(wb);
    }

    public static async Task<byte[]> BuildOpeningBalanceTemplateXlsxAsync(
        CoreAccountingDbContext db, Company company, string lang, CancellationToken ct)
    {
        var bsAccounts = await db.Accounts
            .Include(a => a.AccountType)
            .Where(a => !a.IsHeader && a.IsActive && a.AccountType!.ReportPosition == ReportPosition.BalanceSheet)
            .OrderBy(a => a.Code)
            .ToListAsync(ct);

        var obEntry = await db.JournalEntries
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.SourceType == JournalSourceType.OpeningBalance && j.Status != JournalStatus.Rejected, ct);

        var lineByAcc = obEntry?.Lines
            .GroupBy(l => l.AccountId)
            .ToDictionary(g => g.Key, g => (Debit: g.Sum(x => x.Debit), Credit: g.Sum(x => x.Credit)))
            ?? new Dictionary<Guid, (decimal Debit, decimal Credit)>();

        var rows = bsAccounts.Select(a =>
        {
            lineByAcc.TryGetValue(a.Id, out var l);
            return new OpeningBalanceRowDto(a.Id, a.Code, a.NameId, a.NameZh, a.NormalBalance, l.Debit, l.Credit);
        }).ToList();

        var sheet = new OpeningBalanceSheetDto(
            company.Id, company.OpeningBalanceDate, obEntry?.Id, obEntry?.JournalNumber, obEntry?.Status,
            rows.Sum(r => r.Debit), rows.Sum(r => r.Credit), rows);
        return MasterAndAssetExportService.GenerateOpeningBalanceXlsx(company, sheet, lang);
    }

    public static Task<(string? Error, CoaExcelImportResultDto? Result)> ImportCoaXlsxAsync(
        CoreAccountingDbContext db, Guid companyId, Stream stream, ICurrentUserService currentUser, CancellationToken ct) =>
        MasterExcelImportExecutionService.ImportCoaXlsxAsync(db, companyId, stream, currentUser, ct);

    public static Task<(string? Error, OpeningBalanceImportResultDto? Result)> ImportOpeningBalanceXlsxAsync(
        CoreAccountingDbContext db, Company company, Stream stream, ICurrentUserService currentUser, CancellationToken ct) =>
        MasterExcelImportExecutionService.ImportOpeningBalanceXlsxAsync(db, company, stream, currentUser, ct);
}
