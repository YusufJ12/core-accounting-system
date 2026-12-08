using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public static class JournalAccountingService
{
    public static Task<bool> HasAllCompaniesAccessAsync(CoreAccountingDbContext db, Guid userId, CancellationToken ct) =>
        db.Users.AsNoTracking().AnyAsync(
            u => u.Id == userId && u.IsActive && u.OriginType == UserOriginType.InternalFirm && u.HasAllCompaniesAccess,
            ct);

    public static async Task<CompanyRole?> GetEffectiveCompanyRoleAsync(
        CoreAccountingDbContext db, Guid userId, bool isInternalSupervisor, Guid companyId, CancellationToken ct)
    {
        if (isInternalSupervisor) return CompanyRole.FirmSupervisor;
        var access = await db.UserCompanyAccesses.AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == userId && a.CompanyId == companyId, ct);
        if (access is not null) return access.CompanyRole;
        return await HasAllCompaniesAccessAsync(db, userId, ct) ? CompanyRole.FirmAccountant : null;
    }

    public static bool CanMutateTransactions(CompanyRole? role) =>
        role is CompanyRole.FirmSupervisor or CompanyRole.FirmAccountant or CompanyRole.ClientInput;

    public static async Task<bool> CanInternalFirmMutateAsync(
        CoreAccountingDbContext db,
        ICurrentUserService currentUser,
        Guid companyId,
        CancellationToken ct)
    {
        if (currentUser.OriginType != UserOriginType.InternalFirm) return false;
        var role = await GetEffectiveCompanyRoleAsync(db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
        return role is CompanyRole.FirmSupervisor or CompanyRole.FirmAccountant;
    }

    public static async Task<string?> ValidateActiveLeafAccountsAndProjectAsync(
        CoreAccountingDbContext db,
        IEnumerable<Guid> accountIds,
        Guid? projectId,
        CancellationToken ct)
    {
        var distinctIds = accountIds.Distinct().ToList();
        var validCount = await db.Accounts
            .AsNoTracking()
            .CountAsync(a => distinctIds.Contains(a.Id) && !a.IsHeader && a.IsActive, ct);
        if (validCount != distinctIds.Count)
            return "Satu atau lebih akun tidak ditemukan, berstatus header, atau nonaktif pada perusahaan ini.";

        if (projectId.HasValue)
        {
            var projValid = await db.CompanyProjects
                .AsNoTracking()
                .AnyAsync(p => p.Id == projectId.Value && p.IsActive, ct);
            if (!projValid)
                return "Kode proyek/unit tidak ditemukan atau nonaktif pada perusahaan ini.";
        }

        return null;
    }

    public static async Task EnsureYearPeriodsExistAsync(
        CoreAccountingDbContext db,
        Guid companyId,
        int year,
        CancellationToken ct)
    {
        var count = await db.FiscalPeriods.AsNoTracking().CountAsync(p => p.Year == year, ct);
        if (count >= 12) return;

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO fiscal_periods (id, company_id, year, month, status)
            SELECT gen_random_uuid(), {companyId}, {year}, m, 'Open'
            FROM generate_series(1, 12) AS m
            ON CONFLICT (company_id, year, month) DO NOTHING;
            """, ct);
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
        CancellationToken ct,
        Guid? companyId = null)
    {
        var basePrefix = prefix == "OB"
            ? $"{prefix}-{year}-"
            : $"{prefix}-{year}{month:D2}-";

        var lockKey = $"jv_{companyId?.ToString("N") ?? "tenant"}_{basePrefix}";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0));",
            ct);

        var existing = await db.JournalEntries
            .AsNoTracking()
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
        CancellationToken ct,
        bool allowFiscalOverride = true,
        IReadOnlyDictionary<Guid, Account>? preloadedAccounts = null,
        IReadOnlySet<Guid>? preloadedActiveProjectIds = null)
    {
        if (inputs.Count == 0)
            return ("Minimal harus terdapat 1 baris akun.", [], 0m, 0m);

        var accounts = preloadedAccounts ?? await db.Accounts
            .AsNoTracking()
            .ToDictionaryAsync(a => a.Id, ct);

        var projectIds = preloadedActiveProjectIds ?? await db.CompanyProjects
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
                FiscalOverrideCategory = allowFiscalOverride ? item.FiscalOverrideCategory : null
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

    public static JournalEntryDto StripLineNotes(JournalEntryDto dto) =>
        dto with
        {
            ReviewNote = null,
            Lines = dto.Lines.Select(l => l with { Description = string.Empty }).ToList()
        };
}
