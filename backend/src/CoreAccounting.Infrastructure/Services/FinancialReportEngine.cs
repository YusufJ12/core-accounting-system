using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public static class FinancialReportEngine
{
    internal sealed record AccountRollup(
        Account Account,
        decimal OpeningDebit,
        decimal OpeningCredit,
        decimal MutationDebit,
        decimal MutationCredit);

    internal static async Task<(List<AccountRollup> Rollups, decimal PriorYearsNetProfit)> LoadPeriodRollupsAsync(
        CoreAccountingDbContext db,
        int year,
        int fromMonth,
        int toMonth,
        Guid? projectId,
        CancellationToken ct)
    {
        var yearStart = new DateOnly(year, 1, 1);
        var periodStart = new DateOnly(year, fromMonth, 1);
        var periodEnd = new DateOnly(year, toMonth, DateTime.DaysInMonth(year, toMonth));

        var accounts = await db.Accounts
            .Include(a => a.AccountType)
            .Where(a => !a.IsHeader && a.IsActive)
            .OrderBy(a => a.Code)
            .AsNoTracking()
            .ToListAsync(ct);

        var rawLinesQuery = db.JournalLines
            .Where(l => l.JournalEntry!.Status == JournalStatus.Posted && l.JournalEntry.EntryDate <= periodEnd);

        if (projectId.HasValue)
            rawLinesQuery = rawLinesQuery.Where(l => l.ProjectId == projectId.Value);

        var rawLines = await rawLinesQuery
            .Select(l => new
            {
                l.AccountId,
                l.Debit,
                l.Credit,
                l.JournalEntry!.EntryDate,
                l.JournalEntry.SourceType
            })
            .ToListAsync(ct);

        decimal priorNetProfit = 0m;
        var map = new Dictionary<Guid, (decimal Od, decimal Ok, decimal Md, decimal Mk)>();
        var accById = accounts.ToDictionary(a => a.Id);

        foreach (var l in rawLines)
        {
            if (!accById.TryGetValue(l.AccountId, out var acc)) continue;
            var isBs = acc.AccountType!.ReportPosition == ReportPosition.BalanceSheet;

            if (!isBs && l.EntryDate < yearStart)
            {
                priorNetProfit += (l.Credit - l.Debit);
                continue;
            }

            var isOpeningOnStart = l.EntryDate == periodStart && l.SourceType == JournalSourceType.OpeningBalance;
            var isBeforePeriod = l.EntryDate < periodStart || isOpeningOnStart;

            var cur = map.GetValueOrDefault(l.AccountId);
            if (isBeforePeriod)
            {
                if (isBs || l.EntryDate >= yearStart)
                    map[l.AccountId] = (cur.Od + l.Debit, cur.Ok + l.Credit, cur.Md, cur.Mk);
            }
            else
            {
                map[l.AccountId] = (cur.Od, cur.Ok, cur.Md + l.Debit, cur.Mk + l.Credit);
            }
        }

        // Fold prior-years cumulative Net Profit into Retained Earnings (312 / Laba Ditahan) when not project-filtered
        if (!projectId.HasValue && priorNetProfit != 0m)
        {
            var retained = accounts.FirstOrDefault(a =>
                a.AccountType!.ReportSection == ReportSection.Equity &&
                (a.Code == "312" || a.NameId.Contains("Laba Ditahan", StringComparison.OrdinalIgnoreCase)));
            retained ??= accounts.FirstOrDefault(a => a.AccountType!.ReportSection == ReportSection.Equity);
            if (retained != null)
            {
                var cur = map.GetValueOrDefault(retained.Id);
                if (priorNetProfit > 0m)
                    map[retained.Id] = (cur.Od, cur.Ok + priorNetProfit, cur.Md, cur.Mk);
                else
                    map[retained.Id] = (cur.Od + Math.Abs(priorNetProfit), cur.Ok, cur.Md, cur.Mk);
            }
        }

        var rollups = accounts.Select(a =>
        {
            var cur = map.GetValueOrDefault(a.Id);
            var openNet = cur.Od - cur.Ok;
            return new AccountRollup(
                a,
                openNet > 0m ? openNet : 0m,
                openNet < 0m ? Math.Abs(openNet) : 0m,
                cur.Md,
                cur.Mk);
        }).ToList();

        return (rollups, priorNetProfit);
    }

    public static async Task<GeneralLedgerReportDto> BuildGeneralLedgerAsync(
        CoreAccountingDbContext db,
        int year,
        int fromMonth,
        int toMonth,
        Guid? accountId,
        Guid? projectId,
        CancellationToken ct)
    {
        var periodStart = new DateOnly(year, fromMonth, 1);
        var periodEnd = new DateOnly(year, toMonth, DateTime.DaysInMonth(year, toMonth));
        var (rollups, _) = await LoadPeriodRollupsAsync(db, year, fromMonth, toMonth, projectId, ct);

        var targetRollups = accountId.HasValue
            ? rollups.Where(r => r.Account.Id == accountId.Value).ToList()
            : rollups.Where(r => r.OpeningDebit != 0m || r.OpeningCredit != 0m || r.MutationDebit != 0m || r.MutationCredit != 0m).ToList();

        var targetIds = targetRollups.Select(r => r.Account.Id).ToHashSet();

        var mutQuery = db.JournalLines
            .Include(l => l.JournalEntry)
            .Include(l => l.Project)
            .Where(l =>
                l.JournalEntry!.Status == JournalStatus.Posted &&
                targetIds.Contains(l.AccountId) &&
                l.JournalEntry.EntryDate >= periodStart &&
                l.JournalEntry.EntryDate <= periodEnd &&
                !(l.JournalEntry.EntryDate == periodStart && l.JournalEntry.SourceType == JournalSourceType.OpeningBalance));

        if (projectId.HasValue) mutQuery = mutQuery.Where(l => l.ProjectId == projectId.Value);

        var mutLines = await mutQuery
            .OrderBy(l => l.JournalEntry!.EntryDate)
            .ThenBy(l => l.JournalEntry!.JournalNumber)
            .ThenBy(l => l.LineNo)
            .AsNoTracking()
            .ToListAsync(ct);

        var grouped = mutLines.GroupBy(l => l.AccountId).ToDictionary(g => g.Key, g => g.ToList());
        var accountDtos = new List<GeneralLedgerAccountDto>();

        foreach (var r in targetRollups)
        {
            var isDebitNormal = r.Account.NormalBalance == NormalBalance.Debit;
            decimal running = isDebitNormal
                ? (r.OpeningDebit - r.OpeningCredit)
                : (r.OpeningCredit - r.OpeningDebit);
            decimal opening = running;

            var list = new List<GeneralLedgerMutationDto>();
            foreach (var l in grouped.GetValueOrDefault(r.Account.Id, []))
            {
                running += isDebitNormal ? (l.Debit - l.Credit) : (l.Credit - l.Debit);
                list.Add(new GeneralLedgerMutationDto(
                    l.JournalEntryId,
                    l.JournalEntry!.JournalNumber,
                    l.JournalEntry.EntryDate,
                    l.JournalEntry.ReferenceNo,
                    l.JournalEntry.SourceType,
                    l.Project?.Code,
                    string.IsNullOrWhiteSpace(l.Description) ? l.JournalEntry.Description : l.Description,
                    l.Debit,
                    l.Credit,
                    running));
            }

            accountDtos.Add(new GeneralLedgerAccountDto(
                r.Account.Id,
                r.Account.Code,
                r.Account.NameId,
                r.Account.NameZh,
                r.Account.NormalBalance,
                opening,
                r.MutationDebit,
                r.MutationCredit,
                running,
                list));
        }

        return new GeneralLedgerReportDto(year, fromMonth, toMonth, accountDtos);
    }

    public static async Task<Worksheet10ReportDto> BuildWorksheet10Async(
        CoreAccountingDbContext db,
        int year,
        int fromMonth,
        int toMonth,
        CancellationToken ct)
    {
        var (rollups, _) = await LoadPeriodRollupsAsync(db, year, fromMonth, toMonth, null, ct);
        var rows = new List<Worksheet10RowDto>();

        foreach (var r in rollups)
        {
            var netEnd = (r.OpeningDebit - r.OpeningCredit) + (r.MutationDebit - r.MutationCredit);
            var endD = netEnd > 0m ? netEnd : 0m;
            var endK = netEnd < 0m ? Math.Abs(netEnd) : 0m;
            var isIs = r.Account.AccountType!.ReportPosition == ReportPosition.IncomeStatement;

            rows.Add(new Worksheet10RowDto(
                r.Account.Id,
                r.Account.Code,
                r.Account.NameId,
                r.Account.NameZh,
                r.Account.AccountType.ReportPosition,
                r.Account.NormalBalance,
                r.OpeningDebit,
                r.OpeningCredit,
                r.MutationDebit,
                r.MutationCredit,
                endD,
                endK,
                isIs ? endD : 0m,
                isIs ? endK : 0m,
                !isIs ? endD : 0m,
                !isIs ? endK : 0m));
        }

        var subIsD = rows.Sum(x => x.IncomeDebit);
        var subIsK = rows.Sum(x => x.IncomeCredit);
        var subBsD = rows.Sum(x => x.BalanceDebit);
        var subBsK = rows.Sum(x => x.BalanceCredit);

        var netProfit = subIsK - subIsD;
        var addIsD = netProfit >= 0m ? netProfit : 0m;
        var addIsK = netProfit < 0m ? Math.Abs(netProfit) : 0m;
        var addBsD = netProfit < 0m ? Math.Abs(netProfit) : 0m;
        var addBsK = netProfit >= 0m ? netProfit : 0m;

        return new Worksheet10ReportDto(
            year,
            fromMonth,
            toMonth,
            rows,
            rows.Sum(x => x.OpeningDebit),
            rows.Sum(x => x.OpeningCredit),
            rows.Sum(x => x.MutationDebit),
            rows.Sum(x => x.MutationCredit),
            rows.Sum(x => x.EndingDebit),
            rows.Sum(x => x.EndingCredit),
            subIsD,
            subIsK,
            subBsD,
            subBsK,
            netProfit,
            subIsD + addIsD,
            subIsK + addIsK,
            subBsD + addBsD,
            subBsK + addBsK);
    }
}
