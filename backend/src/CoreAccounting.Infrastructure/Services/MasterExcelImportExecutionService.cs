using ClosedXML.Excel;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public static class MasterExcelImportExecutionService
{
    public static async Task<(string? Error, CoaExcelImportResultDto? Result)> ImportCoaXlsxAsync(
        CoreAccountingDbContext db, Guid companyId, Stream stream, ICurrentUserService currentUser, CancellationToken ct)
    {
        XLWorkbook wb;
        try
        {
            wb = new XLWorkbook(stream);
        }
        catch (Exception)
        {
            return ("Berkas Excel CoA rusak atau tidak dapat dibaca (.xlsx).", null);
        }

        using (wb)
        {
            var ws = wb.Worksheets.First();
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            if (lastRow < 2) return ("Berkas Excel tidak memiliki baris akun.", null);
            if (lastRow - 1 > JournalImportFileParser.MaxImportRows)
                return ($"Jumlah baris melebihi batas maksimum {JournalImportFileParser.MaxImportRows:N0} baris.", null);

            var allTypes = await db.AccountTypes.ToListAsync(ct);
            var types = allTypes.ToDictionary(t => t.Code.ToUpperInvariant(), t => t);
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
                var typeInput = ws.Cell(r, 5).GetValue<string>().Trim();
                var normStr = ws.Cell(r, 6).GetValue<string>().Trim();
                var hdrStr = ws.Cell(r, 7).GetValue<string>().Trim();
                var fiscStr = ws.Cell(r, 8).GetValue<string>().Trim();

                if (string.IsNullOrWhiteSpace(code) && string.IsNullOrWhiteSpace(nameId)) continue;
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(nameId))
                {
                    errors.Add($"Baris {r}: KodeAkun dan NamaId wajib diisi.");
                    continue;
                }
                var accType = CoaImportHelper.ResolveAccountType(typeInput, types, allTypes);
                if (accType is null)
                {
                    errors.Add($"Baris {r}: KodeTipeAkun '{typeInput}' tidak dikenali (gunakan kode seperti CASH, BANK, AR, INV, FA, AP, EQUITY, REV, COGS, GA_EXP).");
                    continue;
                }

                var norm = CoaImportHelper.ParseNormalBalance(normStr, accType.NormalBalance);
                var isHeader = hdrStr.Equals("Y", StringComparison.OrdinalIgnoreCase) || hdrStr.Equals("TRUE", StringComparison.OrdinalIgnoreCase);
                var fisc = Enum.TryParse<FiscalCategory>(fiscStr, true, out var fc) ? fc : accType.DefaultFiscalCategory;
                var resolvedNameZh = string.IsNullOrWhiteSpace(nameZh) ? CoaImportHelper.SuggestNameZh(nameId, accType) : nameZh;

                if (existing.TryGetValue(code.ToUpperInvariant(), out var acc))
                {
                    acc.NameId = nameId;
                    acc.NameZh = resolvedNameZh;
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
                        NameZh = resolvedNameZh,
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
    }

    public static async Task<(string? Error, OpeningBalanceImportResultDto? Result)> ImportOpeningBalanceXlsxAsync(
        CoreAccountingDbContext db, Company company, Stream stream, ICurrentUserService currentUser, CancellationToken ct)
    {
        var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, company.Id, company.OpeningBalanceDate, ct);
        if (periodErr != null) return (periodErr, null);

        XLWorkbook wb;
        try
        {
            wb = new XLWorkbook(stream);
        }
        catch (Exception)
        {
            return ("Berkas Excel Saldo Awal rusak atau tidak dapat dibaca (.xlsx).", null);
        }

        using (wb)
        {
            var ws = wb.Worksheets.First();
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;

            var bsAccounts = await db.Accounts
                .Include(a => a.AccountType)
                .Where(a => !a.IsHeader && a.IsActive && a.AccountType!.ReportPosition == ReportPosition.BalanceSheet)
                .ToDictionaryAsync(a => a.Code.ToUpperInvariant(), a => a, ct);

            var rawInputs = new List<(Guid AccountId, decimal Debit, decimal Credit)>();
            for (var r = 5; r <= lastRow; r++)
            {
                var code = ws.Cell(r, 1).GetValue<string>().Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(code)) continue;

                if (!JournalImportFileParser.TryReadExcelCellDecimal(ws.Cell(r, 4), out var debit)
                    || !JournalImportFileParser.TryReadExcelCellDecimal(ws.Cell(r, 5), out var credit))
                {
                    return ($"Baris {r}: Format angka Debit/Kredit pada kode akun '{code}' tidak valid.", null);
                }

                if (debit <= 0m && credit <= 0m) continue;

                if (!bsAccounts.TryGetValue(code, out var acc))
                    return ($"Baris {r}: Kode akun Neraca '{code}' tidak valid atau bukan akun detail.", null);

                rawInputs.Add((acc.Id, debit, credit));
            }

            // Deduplicate & aggregate duplicate account codes so OpeningBalance lines stay clean.
            var lineInputs = rawInputs
                .GroupBy(x => x.AccountId)
                .Select(g => new SaveJournalLineInput(
                    g.Key, null, "Saldo Awal / 期初余额",
                    g.Sum(x => x.Debit), g.Sum(x => x.Credit), null))
                .ToList();

            var entry = await db.JournalEntries
                .Include(j => j.Lines)
                .FirstOrDefaultAsync(j => j.SourceType == JournalSourceType.OpeningBalance && j.Status != JournalStatus.Rejected, ct);

            if (entry is { Status: JournalStatus.Posted } && currentUser.OriginType == UserOriginType.ExternalClient)
                return ("Saldo awal yang sudah diposting hanya dapat diubah oleh konsultan internal KKP.", null);

            var isNew = entry is null;
            var entryId = entry?.Id ?? Guid.NewGuid();
            var (err, lines, totalDebit, totalCredit) = await JournalAccountingService.BuildValidatedLinesAsync(
                db, company.Id, entryId, lineInputs, requireBalanced: true, ct, allowFiscalOverride: false);
            if (err != null) return (err, null);

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var now = DateTimeOffset.UtcNow;
            var targetStatus = JournalAccountingService.ResolveSubmittedStatus(currentUser.OriginType, company.RequireClientReview);

            if (isNew)
            {
                var num = await JournalAccountingService.NextJournalNumberAsync(
                    db, "OB", company.OpeningBalanceDate.Year, company.OpeningBalanceDate.Month, ct, company.Id);
                entry = new JournalEntry
                {
                    Id = entryId, CompanyId = company.Id, JournalNumber = num,
                    EntryDate = company.OpeningBalanceDate, Year = company.OpeningBalanceDate.Year, Month = company.OpeningBalanceDate.Month,
                    ReferenceNo = "SALDO-AWAL", SourceType = JournalSourceType.OpeningBalance, Status = targetStatus,
                    Description = $"Saldo Awal per {company.OpeningBalanceDate:yyyy-MM-dd}",
                    TotalDebit = totalDebit, TotalCredit = totalCredit,
                    CreatedByUserId = currentUser.UserId, CreatedByName = currentUser.FullName, CreatedByOrigin = currentUser.OriginType,
                    ReviewedByUserId = targetStatus == JournalStatus.Posted ? currentUser.UserId : null,
                    ReviewedByName = targetStatus == JournalStatus.Posted ? currentUser.FullName : null,
                    ReviewedAt = targetStatus == JournalStatus.Posted ? now : null,
                    CreatedAt = now, UpdatedAt = now, Lines = lines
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
                entry.ReviewedByUserId = targetStatus == JournalStatus.Posted ? currentUser.UserId : null;
                entry.ReviewedByName = targetStatus == JournalStatus.Posted ? currentUser.FullName : null;
                entry.ReviewedAt = targetStatus == JournalStatus.Posted ? now : null;
                foreach (var l in lines) db.JournalLines.Add(l);
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(), CompanyId = company.Id, UserId = currentUser.UserId,
                ActorName = currentUser.FullName, ActorOrigin = currentUser.OriginType,
                Action = "OPENING_BALANCE_IMPORTED", EntityName = "JournalEntry", EntityId = entryId.ToString(),
                Summary = $"Import Excel Saldo Awal ({entry.JournalNumber}): Rp {totalDebit:N2}", CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return (null, new OpeningBalanceImportResultDto(entry.JournalNumber, totalDebit, totalCredit));
        }
    }
}
