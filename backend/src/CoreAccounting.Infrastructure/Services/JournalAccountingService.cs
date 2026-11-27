using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public static class JournalAccountingService
{
    public static async Task<CompanyRole?> GetEffectiveCompanyRoleAsync(
        CoreAccountingDbContext db,
        Guid userId,
        bool isInternalSupervisor,
        Guid companyId,
        CancellationToken ct)
    {
        if (isInternalSupervisor) return CompanyRole.FirmSupervisor;
        var access = await db.UserCompanyAccesses
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == userId && a.CompanyId == companyId, ct);
        return access?.CompanyRole;
    }

    public static bool CanMutateTransactions(CompanyRole? role) =>
        role is CompanyRole.FirmSupervisor or CompanyRole.FirmAccountant or CompanyRole.ClientInput;

    public static async Task EnsureYearPeriodsExistAsync(
        CoreAccountingDbContext db,
        Guid companyId,
        int year,
        CancellationToken ct)
    {
        var count = await db.FiscalPeriods.CountAsync(p => p.Year == year, ct);
        if (count >= 12) return;

        var existingMonths = await db.FiscalPeriods
            .Where(p => p.Year == year)
            .Select(p => p.Month)
            .ToListAsync(ct);

        for (var m = 1; m <= 12; m++)
        {
            if (existingMonths.Contains(m)) continue;
            db.FiscalPeriods.Add(new FiscalPeriod
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Year = year,
                Month = m,
                Status = FiscalPeriodStatus.Open
            });
        }
        await db.SaveChangesAsync(ct);
    }

    public static async Task<string?> CheckPeriodOpenAsync(
        CoreAccountingDbContext db,
        Guid companyId,
        DateOnly date,
        CancellationToken ct)
    {
        await EnsureYearPeriodsExistAsync(db, companyId, date.Year, ct);
        var period = await db.FiscalPeriods
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Year == date.Year && p.Month == date.Month, ct);

        if (period is { Status: FiscalPeriodStatus.Locked })
        {
            return $"Periode {date.Month:D2}/{date.Year} sudah dikunci. Jurnal tidak dapat diposting atau diubah.";
        }
        return null;
    }

    public static JournalStatus ResolveSubmittedStatus(UserOriginType origin, bool requireClientReview) =>
        origin == UserOriginType.ExternalClient && requireClientReview
            ? JournalStatus.PendingReview
            : JournalStatus.Posted;

    public static string? CheckManualJournalMutationAllowed(JournalSourceType sourceType) => sourceType switch
    {
        JournalSourceType.DepreciationAuto => "Jurnal penyusutan otomatis hanya dapat dikelola dari modul Aset Tetap.",
        JournalSourceType.InventoryClosing => "Jurnal penyesuaian persediaan hanya dapat dikelola dari modul Persediaan Akhir.",
        JournalSourceType.OpeningBalance => "Jurnal Saldo Awal hanya dapat diubah dari halaman Saldo Awal.",
        JournalSourceType.YearEndRollover => "Jurnal Rollover Akhir Tahun dikelola otomatis oleh sistem dan tidak dapat diubah manual.",
        _ => null
    };

    public static async Task<string> NextJournalNumberAsync(
        CoreAccountingDbContext db,
        string prefix,
        int year,
        int month,
        CancellationToken ct)
    {
        var basePrefix = prefix == "OB"
            ? $"{prefix}-{year}-"
            : $"{prefix}-{year}{month:D2}-";

        var existing = await db.JournalEntries
            .Where(j => j.JournalNumber.StartsWith(basePrefix))
            .Select(j => j.JournalNumber)
            .ToListAsync(ct);

        var maxSeq = 0;
        foreach (var num in existing)
        {
            var tail = num[basePrefix.Length..];
            if (int.TryParse(tail, out var seq) && seq > maxSeq) maxSeq = seq;
        }
        return $"{basePrefix}{(maxSeq + 1):D4}";
    }

    public static async Task<(string? Error, List<JournalLine> Lines, decimal TotalDebit, decimal TotalCredit)> BuildValidatedLinesAsync(
        CoreAccountingDbContext db,
        Guid companyId,
        Guid entryId,
        IReadOnlyList<SaveJournalLineInput> inputs,
        bool requireBalanced,
        CancellationToken ct)
    {
        if (inputs.Count == 0)
            return ("Minimal harus terdapat 1 baris akun.", [], 0m, 0m);

        var accounts = await db.Accounts
            .AsNoTracking()
            .ToDictionaryAsync(a => a.Id, ct);

        var projectIds = await db.CompanyProjects
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Select(p => p.Id)
            .ToHashSetAsync(ct);

        var lines = new List<JournalLine>();
        decimal totalDebit = 0m;
        decimal totalCredit = 0m;
        var lineNo = 1;

        foreach (var item in inputs)
        {
            var debit = Math.Round(item.Debit, 4, MidpointRounding.AwayFromZero);
            var credit = Math.Round(item.Credit, 4, MidpointRounding.AwayFromZero);
            if (debit < 0m || credit < 0m)
                return ($"Baris {lineNo}: Nilai Debit/Kredit tidak boleh negatif.", [], 0m, 0m);

            if (debit > 0m && credit > 0m)
                return ($"Baris {lineNo}: Satu baris tidak boleh mengisi Debit dan Kredit sekaligus.", [], 0m, 0m);

            if (debit == 0m && credit == 0m)
                continue;

            if (!accounts.TryGetValue(item.AccountId, out var acc))
                return ($"Baris {lineNo}: Akun tidak ditemukan pada perusahaan ini.", [], 0m, 0m);

            if (!acc.IsActive)
                return ($"Baris {lineNo}: Akun {acc.Code} ({acc.NameId}) berstatus nonaktif.", [], 0m, 0m);

            if (acc.IsHeader)
                return ($"Baris {lineNo}: Akun {acc.Code} ({acc.NameId}) adalah Akun Header dan tidak dapat dijurnal langsung.", [], 0m, 0m);

            if (item.ProjectId.HasValue && !projectIds.Contains(item.ProjectId.Value))
                return ($"Baris {lineNo}: Kode proyek/unit tidak valid atau nonaktif.", [], 0m, 0m);

            totalDebit += debit;
            totalCredit += credit;
            lines.Add(new JournalLine
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                JournalEntryId = entryId,
                LineNo = lineNo++,
                AccountId = acc.Id,
                ProjectId = item.ProjectId,
                Description = (item.Description ?? string.Empty).Trim(),
                Debit = debit,
                Credit = credit,
                FiscalOverrideCategory = item.FiscalOverrideCategory
            });
        }

        if (lines.Count == 0)
            return ("Minimal harus terdapat satu baris dengan nilai nominal lebih besar dari 0.", [], 0m, 0m);

        if (requireBalanced)
        {
            if (lines.Count < 2)
                return ("Jurnal berimbang membutuhkan minimal 2 baris (Debit dan Kredit).", [], 0m, 0m);

            if (totalDebit <= 0m || totalDebit != totalCredit)
                return ($"Jurnal tidak seimbang: Total Debit ({totalDebit:N2}) != Total Kredit ({totalCredit:N2}).", [], 0m, 0m);
        }

        return (null, lines, totalDebit, totalCredit);
    }

    public static JournalEntryDto ToDto(JournalEntry e) =>
        new(
            e.Id,
            e.CompanyId,
            e.JournalNumber,
            e.EntryDate,
            e.Year,
            e.Month,
            e.ReferenceNo,
            e.SourceType,
            e.Status,
            e.Description,
            e.TotalDebit,
            e.TotalCredit,
            e.CreatedByUserId,
            e.CreatedByName,
            e.CreatedByOrigin,
            e.ReviewedByUserId,
            e.ReviewedByName,
            e.ReviewedAt,
            e.ReviewNote,
            e.CreatedAt,
            e.UpdatedAt,
            e.Lines
                .OrderBy(l => l.LineNo)
                .Select(l => new JournalLineDto(
                    l.Id,
                    l.LineNo,
                    l.AccountId,
                    l.Account?.Code ?? string.Empty,
                    l.Account?.NameId ?? string.Empty,
                    l.Account?.NameZh ?? string.Empty,
                    l.ProjectId,
                    l.Project?.Code,
                    l.Description,
                    l.Debit,
                    l.Credit,
                    l.FiscalOverrideCategory))
                .ToList());
}
