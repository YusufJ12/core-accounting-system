using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public static class FinancialReportEngine
{
    internal sealed record AccountRollup(Account Account, decimal OpeningDebit, decimal OpeningCredit, decimal MutationDebit, decimal MutationCredit);

    public static Account? FindRetainedEarningsAccount(IEnumerable<Account> accounts) =>
        accounts.FirstOrDefault(a =>
            a.AccountType!.ReportSection == ReportSection.Equity &&
            (a.Code == "312"
             || a.NameId.Contains("Laba Ditahan", StringComparison.OrdinalIgnoreCase)
             || a.NameId.Contains("Saldo Laba", StringComparison.OrdinalIgnoreCase)
             || a.NameId.Contains("Retained", StringComparison.OrdinalIgnoreCase)
             || a.NameZh.Contains("留存收益", StringComparison.OrdinalIgnoreCase)
             || a.NameZh.Contains("未分配利润", StringComparison.OrdinalIgnoreCase)));

    internal static async Task<(List<AccountRollup> Rollups, decimal PriorYearsNetProfit)> LoadPeriodRollupsAsync(
        CoreAccountingDbContext db, int year, int fromMonth, int toMonth, Guid? projectId, CancellationToken ct,
        bool excludeOpeningBalanceForPl = false)
    {
        var yearStart = new DateOnly(year, 1, 1);
        var periodStart = new DateOnly(year, fromMonth, 1);
        var periodEnd = new DateOnly(year, toMonth, DateTime.DaysInMonth(year, toMonth));

        // Include inactive accounts too so historical balances never unbalance Balance Sheet / Worksheet 10.
        var accounts = await db.Accounts
            .Include(a => a.AccountType)
            .Where(a => !a.IsHeader)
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

            if (excludeOpeningBalanceForPl && !isBs && l.SourceType == JournalSourceType.OpeningBalance)
                continue;

            if (!isBs && l.EntryDate < yearStart)
            {
                priorNetProfit += (l.Credit - l.Debit);
                continue;
            }

            // Treat OpeningBalance posted anywhere in fromMonth as Opening Balance (supports mid-month cutoff).
            var isOpeningInStartMonth = isBs
                && l.SourceType == JournalSourceType.OpeningBalance
                && l.EntryDate.Year == year
                && l.EntryDate.Month == fromMonth;
            var isBeforePeriod = l.EntryDate < periodStart || isOpeningInStartMonth;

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

        // Fold prior-years cumulative Net Profit into Retained Earnings (312 / Laba Ditahan) without corrupting paid-in capital.
        AccountRollup? syntheticRetainedRollup = null;
        if (!projectId.HasValue && priorNetProfit != 0m)
        {
            var retained = FindRetainedEarningsAccount(accounts);
            if (retained != null)
            {
                var cur = map.GetValueOrDefault(retained.Id);
                if (priorNetProfit > 0m)
                    map[retained.Id] = (cur.Od, cur.Ok + priorNetProfit, cur.Md, cur.Mk);
                else
                    map[retained.Id] = (cur.Od + Math.Abs(priorNetProfit), cur.Ok, cur.Md, cur.Mk);
            }
            else
            {
                var eqType = accounts.FirstOrDefault(a => a.AccountType!.ReportSection == ReportSection.Equity)?.AccountType
                    ?? new AccountType { Code = "EQUITY", NameId = "Modal & Laba Ditahan", NameZh = "实收资本与留存收益", NormalBalance = NormalBalance.Credit, ReportPosition = ReportPosition.BalanceSheet, ReportSection = ReportSection.Equity };

                var synthAcc = new Account
                {
                    Id = Guid.Empty,
                    Code = "312*",
                    NameId = "Laba Ditahan Akumulasi (Otomatis)",
                    NameZh = "累计留存收益（自动结转）",
                    AccountType = eqType,
                    NormalBalance = NormalBalance.Credit,
                    FiscalCategory = FiscalCategory.DeductibleNormal,
                    IsActive = true
                };
                syntheticRetainedRollup = new AccountRollup(
                    synthAcc,
                    priorNetProfit < 0m ? Math.Abs(priorNetProfit) : 0m,
                    priorNetProfit > 0m ? priorNetProfit : 0m,
                    0m,
                    0m);
            }
        }

        var rollups = new List<AccountRollup>(accounts.Count + 1);
        foreach (var a in accounts)
        {
            var cur = map.GetValueOrDefault(a.Id);
            var hasActivity = cur.Od != 0m || cur.Ok != 0m || cur.Md != 0m || cur.Mk != 0m;
            if (!a.IsActive && !hasActivity) continue;

            var openNet = cur.Od - cur.Ok;
            rollups.Add(new AccountRollup(
                a,
                openNet > 0m ? openNet : 0m,
                openNet < 0m ? Math.Abs(openNet) : 0m,
                cur.Md,
                cur.Mk));
        }

        if (syntheticRetainedRollup is not null)
        {
            rollups.Add(syntheticRetainedRollup);
        }

        return (rollups, priorNetProfit);
    }

    public static async Task<GeneralLedgerReportDto> BuildGeneralLedgerAsync(
        CoreAccountingDbContext db,
        int year,
        int fromMonth,
        int toMonth,
        Guid? accountId,
        Guid? projectId,
        CancellationToken ct,
        bool includeLineNotes = true)
    {
        var periodStart = new DateOnly(year, fromMonth, 1);
        var periodEnd = new DateOnly(year, toMonth, DateTime.DaysInMonth(year, toMonth));
        var (rollups, _) = await LoadPeriodRollupsAsync(db, year, fromMonth, toMonth, projectId, ct);

        var targetRollups = accountId.HasValue
            ? rollups.Where(r => r.Account.Id == accountId.Value).ToList()
            : rollups.Where(r => r.Account.Id != Guid.Empty && (r.OpeningDebit != 0m || r.OpeningCredit != 0m || r.MutationDebit != 0m || r.MutationCredit != 0m)).ToList();

        var targetIds = targetRollups.Select(r => r.Account.Id).ToHashSet();

        var mutQuery = db.JournalLines
            .Include(l => l.JournalEntry)
            .Include(l => l.Project)
            .Where(l =>
                l.JournalEntry!.Status == JournalStatus.Posted &&
                targetIds.Contains(l.AccountId) &&
                l.JournalEntry.EntryDate >= periodStart &&
                l.JournalEntry.EntryDate <= periodEnd &&
                !(l.JournalEntry.SourceType == JournalSourceType.OpeningBalance
                  && l.JournalEntry.Year == year
                  && l.JournalEntry.Month == fromMonth));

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
                    !includeLineNotes || string.IsNullOrWhiteSpace(l.Description) ? l.JournalEntry.Description : l.Description,
                    l.Debit,
                    l.Credit,
                    running));
            }

            accountDtos.Add(new GeneralLedgerAccountDto(
                r.Account.Id, r.Account.Code, r.Account.NameId, r.Account.NameZh,
                r.Account.NormalBalance, opening, r.MutationDebit, r.MutationCredit, running, list));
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
        var rows = new List<Worksheet10RowDto>(rollups.Count);

        foreach (var r in rollups)
        {
            var netEnd = (r.OpeningDebit - r.OpeningCredit) + (r.MutationDebit - r.MutationCredit);
            var endD = netEnd > 0m ? netEnd : 0m;
            var endK = netEnd < 0m ? Math.Abs(netEnd) : 0m;
            var isIs = r.Account.AccountType!.ReportPosition == ReportPosition.IncomeStatement;

            rows.Add(new Worksheet10RowDto(
                r.Account.Id, r.Account.Code, r.Account.NameId, r.Account.NameZh,
                r.Account.AccountType.ReportPosition, r.Account.NormalBalance,
                r.OpeningDebit, r.OpeningCredit, r.MutationDebit, r.MutationCredit,
                endD, endK, isIs ? endD : 0m, isIs ? endK : 0m, !isIs ? endD : 0m, !isIs ? endK : 0m));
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
            year, fromMonth, toMonth, rows,
            rows.Sum(x => x.OpeningDebit), rows.Sum(x => x.OpeningCredit),
            rows.Sum(x => x.MutationDebit), rows.Sum(x => x.MutationCredit),
            rows.Sum(x => x.EndingDebit), rows.Sum(x => x.EndingCredit),
            subIsD, subIsK, subBsD, subBsK, netProfit,
            subIsD + addIsD, subIsK + addIsK, subBsD + addBsD, subBsK + addBsK);
    }
}
