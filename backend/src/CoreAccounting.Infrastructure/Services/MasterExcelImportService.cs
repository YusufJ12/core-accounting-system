using System.Globalization;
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
            ? "日期,参考号,摘要,科目代码,项目代码,借方,贷方"
            : "Tanggal,NoRef,Keterangan,KodeAkun,KodeProyek,Debit,Kredit";
        var descD = L("Penerimaan Kas/Bank", "收款入账", lang);
        var descC = L("Pendapatan Usaha", "营业收入", lang);
        var csv = $"{hdr}\n{dateStr},REF-001,{descD},{dCode},{projCode},1000000,0\n{dateStr},REF-001,{descC},{cCode},{projCode},0,1000000\n";
        return Encoding.UTF8.GetBytes(csv);
    }

    public static async Task<byte[]> BuildJournalTemplateXlsxAsync(CoreAccountingDbContext db, int year, string lang, CancellationToken ct)
    {
        var (dCode, cCode, projCode, leafAccounts, projects) = await LoadSampleContextAsync(db, ct);
        var dateStr = $"{year}-02-05";

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("IMPORT_JURNAL");
        string[] headers = lang.Equals("zh", StringComparison.OrdinalIgnoreCase)
            ? ["日期", "参考号", "摘要", "科目代码", "项目代码", "借方", "贷方"]
            : ["Tanggal", "NoRef", "Keterangan", "KodeAkun", "KodeProyek", "Debit", "Kredit"];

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
        ws.Cell(3, 5).Value = projCode;
        ws.Cell(3, 6).Value = 0m;
        ws.Cell(3, 7).Value = 1000000m;

        var refSheet = wb.Worksheets.Add(L("Referensi_Akun", "科目与项目参考", lang));
        refSheet.Cell(1, 1).Value = L("Kode Akun", "科目代码", lang);
        refSheet.Cell(1, 2).Value = L("Nama (ID)", "印尼语名称", lang);
        refSheet.Cell(1, 3).Value = L("Nama (中文)", "中文名称", lang);
        refSheet.Cell(1, 4).Value = L("Saldo Normal", "余额方向", lang);
        refSheet.Cell(1, 6).Value = L("Kode Proyek", "项目代码", lang);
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
            ? ["科目代码", "上级代码", "印尼语名称", "中文名称", "类别代码", "余额方向(Debit/Credit)", "标题科目(Y/N)", "税务分类"]
            : ["KodeAkun", "KodeInduk", "NamaId", "NamaZh", "KodeTipeAkun", "SaldoNormal(Debit/Credit)", "Header(Y/N)", "KategoriFiskal"];
        for (var i = 0; i < hdrs.Length; i++)
        {
            ws.Cell(1, i + 1).Value = hdrs[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
        }
        ws.Cell(2, 1).Value = "111-9";
        ws.Cell(2, 2).Value = "";
        ws.Cell(2, 3).Value = "Kas Kecil Operasional";
        ws.Cell(2, 4).Value = "备用金";
        ws.Cell(2, 5).Value = types.FirstOrDefault(t => t.Code == "CASH")?.Code ?? types.FirstOrDefault()?.Code ?? "CASH";
        ws.Cell(2, 6).Value = "Debit";
        ws.Cell(2, 7).Value = "N";
        ws.Cell(2, 8).Value = nameof(FiscalCategory.DeductibleNormal);

        var refWs = wb.Worksheets.Add(L("Referensi_TipeAkun", "科目类别参考", lang));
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

        return ExcelExportService.ToBytes(wb);
    }

    public static async Task<(string? Error, CoaExcelImportResultDto? Result)> ImportCoaXlsxAsync(
        CoreAccountingDbContext db, Guid companyId, Stream stream, ICurrentUserService currentUser, CancellationToken ct)
    {
        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheets.First();
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
        if (lastRow < 2) return ("Berkas Excel tidak memiliki baris akun.", null);

        var types = await db.AccountTypes.ToDictionaryAsync(t => t.Code.ToUpperInvariant(), t => t, ct);
        var existing = await db.Accounts.ToDictionaryAsync(a => a.Code.ToUpperInvariant(), a => a, ct);

        var errors = new List<string>();
        var parentLinks = new List<(Account Acc, string ParentCode)>();
        int created = 0, updated = 0;
        var now = DateTimeOffset.UtcNow;

        for (var r = 2; r <= lastRow; r++)
        {
            var code = ws.Cell(r, 1).GetValue<string>().Trim();
            var parentCode = ws.Cell(r, 2).GetValue<string>().Trim();
            var nameId = ws.Cell(r, 3).GetValue<string>().Trim();
            var nameZh = ws.Cell(r, 4).GetValue<string>().Trim();
            var typeCode = ws.Cell(r, 5).GetValue<string>().Trim().ToUpperInvariant();
            var normStr = ws.Cell(r, 6).GetValue<string>().Trim();
            var hdrStr = ws.Cell(r, 7).GetValue<string>().Trim();
            var fiscStr = ws.Cell(r, 8).GetValue<string>().Trim();

            if (string.IsNullOrWhiteSpace(code) && string.IsNullOrWhiteSpace(nameId)) continue;
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(nameId))
            {
                errors.Add($"Baris {r}: KodeAkun dan NamaId wajib diisi.");
                continue;
            }
            if (!types.TryGetValue(typeCode, out var accType))
            {
                errors.Add($"Baris {r}: KodeTipeAkun '{typeCode}' tidak ditemukan.");
                continue;
            }

            var norm = Enum.TryParse<NormalBalance>(normStr, true, out var nb) ? nb : accType.NormalBalance;
            var isHeader = hdrStr.Equals("Y", StringComparison.OrdinalIgnoreCase) || hdrStr.Equals("TRUE", StringComparison.OrdinalIgnoreCase);
            var fisc = Enum.TryParse<FiscalCategory>(fiscStr, true, out var fc) ? fc : accType.DefaultFiscalCategory;

            if (existing.TryGetValue(code.ToUpperInvariant(), out var acc))
            {
                acc.NameId = nameId;
                acc.NameZh = string.IsNullOrWhiteSpace(nameZh) ? nameId : nameZh;
                acc.AccountTypeId = accType.Id;
                acc.NormalBalance = norm;
                acc.IsHeader = isHeader;
                acc.FiscalCategory = fisc;
                updated++;
            }
            else
            {
                acc = new Account
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    Code = code,
                    NameId = nameId,
                    NameZh = string.IsNullOrWhiteSpace(nameZh) ? nameId : nameZh,
                    AccountTypeId = accType.Id,
                    NormalBalance = norm,
                    IsHeader = isHeader,
                    FiscalCategory = fisc,
                    IsActive = true,
                    CreatedAt = now
                };
                db.Accounts.Add(acc);
                existing[code.ToUpperInvariant()] = acc;
                created++;
            }

            if (!string.IsNullOrWhiteSpace(parentCode))
                parentLinks.Add((acc, parentCode.ToUpperInvariant()));
        }

        if (errors.Count > 0 && created == 0 && updated == 0)
            return (string.Join("; ", errors.Take(5)), null);

        foreach (var (acc, pCode) in parentLinks)
        {
            if (existing.TryGetValue(pCode, out var parent) && parent.Id != acc.Id)
                acc.ParentId = parent.Id;
        }

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            UserId = currentUser.UserId,
            ActorName = currentUser.FullName,
            ActorOrigin = currentUser.OriginType,
            Action = "COA_EXCEL_IMPORTED",
            EntityName = "Account",
            Summary = $"Import Excel CoA: {created} akun baru, {updated} diperbarui",
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        return (null, new CoaExcelImportResultDto(created, updated, errors));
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

        var lineByAcc = obEntry?.Lines.ToDictionary(l => l.AccountId) ?? new Dictionary<Guid, JournalLine>();
        var rows = bsAccounts.Select(a =>
        {
            lineByAcc.TryGetValue(a.Id, out var l);
            return new OpeningBalanceRowDto(a.Id, a.Code, a.NameId, a.NameZh, a.NormalBalance, l?.Debit ?? 0m, l?.Credit ?? 0m);
        }).ToList();

        var sheet = new OpeningBalanceSheetDto(
            company.Id, company.OpeningBalanceDate, obEntry?.Id, obEntry?.JournalNumber, obEntry?.Status,
            rows.Sum(r => r.Debit), rows.Sum(r => r.Credit), rows);
        return MasterAndAssetExportService.GenerateOpeningBalanceXlsx(company, sheet, lang);
    }

    public static async Task<(string? Error, OpeningBalanceImportResultDto? Result)> ImportOpeningBalanceXlsxAsync(
        CoreAccountingDbContext db, Company company, Stream stream, ICurrentUserService currentUser, CancellationToken ct)
    {
        var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, company.Id, company.OpeningBalanceDate, ct);
        if (periodErr != null) return (periodErr, null);

        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheets.First();
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;

        var bsAccounts = await db.Accounts
            .Include(a => a.AccountType)
            .Where(a => !a.IsHeader && a.IsActive && a.AccountType!.ReportPosition == ReportPosition.BalanceSheet)
            .ToDictionaryAsync(a => a.Code.ToUpperInvariant(), a => a, ct);

        var lineInputs = new List<SaveJournalLineInput>();
        for (var r = 5; r <= lastRow; r++)
        {
            var code = ws.Cell(r, 1).GetValue<string>().Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code)) continue;
            var debit = ReadDecimalCell(ws.Cell(r, 4));
            var credit = ReadDecimalCell(ws.Cell(r, 5));
            if (debit <= 0m && credit <= 0m) continue;

            if (!bsAccounts.TryGetValue(code, out var acc))
                return ($"Baris {r}: Kode akun Neraca '{code}' tidak valid atau bukan akun detail.", null);

            lineInputs.Add(new SaveJournalLineInput(acc.Id, null, "Saldo Awal / 期初余额", debit, credit, null));
        }

        var entry = await db.JournalEntries
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.SourceType == JournalSourceType.OpeningBalance && j.Status != JournalStatus.Rejected, ct);

        var isNew = entry is null;
        var entryId = entry?.Id ?? Guid.NewGuid();
        var (err, lines, totalDebit, totalCredit) = await JournalAccountingService.BuildValidatedLinesAsync(
            db, company.Id, entryId, lineInputs, requireBalanced: true, ct);
        if (err != null) return (err, null);

        var now = DateTimeOffset.UtcNow;
        var targetStatus = JournalAccountingService.ResolveSubmittedStatus(currentUser.OriginType, company.RequireClientReview);

        if (isNew)
        {
            var num = await JournalAccountingService.NextJournalNumberAsync(
                db, "OB", company.OpeningBalanceDate.Year, company.OpeningBalanceDate.Month, ct);
            entry = new JournalEntry
            {
                Id = entryId,
                CompanyId = company.Id,
                JournalNumber = num,
                EntryDate = company.OpeningBalanceDate,
                Year = company.OpeningBalanceDate.Year,
                Month = company.OpeningBalanceDate.Month,
                ReferenceNo = "SALDO-AWAL",
                SourceType = JournalSourceType.OpeningBalance,
                Status = targetStatus,
                Description = $"Saldo Awal per {company.OpeningBalanceDate:yyyy-MM-dd}",
                TotalDebit = totalDebit,
                TotalCredit = totalCredit,
                CreatedByUserId = currentUser.UserId,
                CreatedByName = currentUser.FullName,
                CreatedByOrigin = currentUser.OriginType,
                ReviewedByUserId = targetStatus == JournalStatus.Posted ? currentUser.UserId : null,
                ReviewedByName = targetStatus == JournalStatus.Posted ? currentUser.FullName : null,
                ReviewedAt = targetStatus == JournalStatus.Posted ? now : null,
                CreatedAt = now,
                UpdatedAt = now,
                Lines = lines
            };
            db.JournalEntries.Add(entry);
        }
        else
        {
            db.JournalLines.RemoveRange(entry!.Lines);
            entry.Status = targetStatus;
            entry.TotalDebit = totalDebit;
            entry.TotalCredit = totalCredit;
            entry.UpdatedAt = now;
            foreach (var l in lines) db.JournalLines.Add(l);
        }

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CompanyId = company.Id,
            UserId = currentUser.UserId,
            ActorName = currentUser.FullName,
            ActorOrigin = currentUser.OriginType,
            Action = "OPENING_BALANCE_IMPORTED",
            EntityName = "JournalEntry",
            EntityId = entryId.ToString(),
            Summary = $"Import Excel Saldo Awal ({entry.JournalNumber}): Rp {totalDebit:N2}",
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        return (null, new OpeningBalanceImportResultDto(entry.JournalNumber, totalDebit, totalCredit));
    }

    private static decimal ReadDecimalCell(IXLCell cell)
    {
        if (cell.Value.IsNumber) return Convert.ToDecimal(cell.Value.GetNumber());
        var raw = cell.GetValue<string>().Trim();
        if (string.IsNullOrWhiteSpace(raw)) return 0m;
        return decimal.TryParse(raw.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0m;
    }
}
