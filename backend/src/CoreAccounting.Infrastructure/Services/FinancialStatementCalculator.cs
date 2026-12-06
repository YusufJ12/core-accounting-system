using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public static class FinancialStatementCalculator
{
    public static async Task<IncomeStatementReportDto> BuildIncomeStatementAsync(
        CoreAccountingDbContext db,
        int year,
        int fromMonth,
        int toMonth,
        Guid? projectId,
        CancellationToken ct,
        bool excludeOpeningBalance = true)
    {
        var (rollups, _) = await FinancialReportEngine.LoadPeriodRollupsAsync(
            db, year, fromMonth, toMonth, projectId, ct, excludeOpeningBalanceForPl: excludeOpeningBalance);

        var revLines = new List<ReportAccountLineDto>();
        var cogsLines = new List<ReportAccountLineDto>();
        var opExLines = new List<ReportAccountLineDto>();
        var othLines = new List<ReportAccountLineDto>();
        var taxLines = new List<ReportAccountLineDto>();

        decimal rmUsed = 0m, dl = 0m, oh = 0m, directPurchase = 0m, otherNet = 0m;

        foreach (var r in rollups.Where(x => x.Account.AccountType!.ReportPosition == ReportPosition.IncomeStatement))
        {
            // When excludeOpeningBalance is true (partial), strictly reflect mutations within fromMonth..toMonth.
            // When false, include OpeningBalance / prior-month YTD accumulation for P&L accounts.
            var netDebitMinusCredit = excludeOpeningBalance
                ? (r.MutationDebit - r.MutationCredit)
                : (r.OpeningDebit - r.OpeningCredit) + (r.MutationDebit - r.MutationCredit);
            var sec = r.Account.AccountType!.ReportSection;
            var signedAmount = sec is ReportSection.OperatingRevenue or ReportSection.OtherIncome
                ? -netDebitMinusCredit
                : netDebitMinusCredit;

            var dto = new ReportAccountLineDto(
                r.Account.Id, r.Account.Code, r.Account.NameId, r.Account.NameZh,
                sec, r.Account.FiscalCategory, signedAmount);

            switch (sec)
            {
                case ReportSection.OperatingRevenue:
                    revLines.Add(dto);
                    break;
                case ReportSection.CogsRawMaterial:
                    cogsLines.Add(dto);
                    rmUsed += signedAmount;
                    break;
                case ReportSection.CogsDirectLabor:
                    cogsLines.Add(dto);
                    dl += signedAmount;
                    break;
                case ReportSection.CogsOverhead:
                    cogsLines.Add(dto);
                    oh += signedAmount;
                    break;
                case ReportSection.CogsPurchase:
                case ReportSection.CogsDirect:
                    cogsLines.Add(dto);
                    directPurchase += signedAmount;
                    break;
                case ReportSection.SellingExpense:
                case ReportSection.GeneralAdminExpense:
                    opExLines.Add(dto);
                    break;
                case ReportSection.OtherIncome:
                    othLines.Add(dto);
                    otherNet += signedAmount;
                    break;
                case ReportSection.OtherExpense:
                    othLines.Add(dto);
                    otherNet -= signedAmount;
                    break;
                case ReportSection.IncomeTaxExpense:
                    taxLines.Add(dto);
                    break;
            }
        }

        var totalRev = revLines.Sum(x => x.Amount);
        var totalCogs = rmUsed + dl + oh + directPurchase;
        var grossProfit = totalRev - totalCogs;
        var totalOpEx = opExLines.Sum(x => x.Amount);
        var opProfit = grossProfit - totalOpEx;
        var profitBeforeTax = opProfit + otherNet;
        var totalTax = taxLines.Sum(x => x.Amount);
        var netProfit = profitBeforeTax - totalTax;

        return new IncomeStatementReportDto(
            year, fromMonth, toMonth,
            revLines, totalRev,
            cogsLines, new ManufacturingCogsBreakdownDto(rmUsed, dl, oh, directPurchase, totalCogs),
            grossProfit,
            opExLines, totalOpEx,
            opProfit,
            othLines, otherNet,
            profitBeforeTax,
            taxLines, totalTax,
            netProfit);
    }

    public static async Task<IncomeStatement12MonthDto> BuildIncomeStatement12MonthAsync(
        CoreAccountingDbContext db,
        int year,
        CancellationToken ct,
        bool excludeOpeningBalance = true)
    {
        var accounts = await db.Accounts
            .Include(a => a.AccountType)
            .Where(a => !a.IsHeader && a.AccountType!.ReportPosition == ReportPosition.IncomeStatement)
            .OrderBy(a => a.Code)
            .AsNoTracking()
            .ToListAsync(ct);

        var linesQuery = db.JournalLines
            .Where(l => l.JournalEntry!.Status == JournalStatus.Posted && l.JournalEntry.Year == year);
        if (excludeOpeningBalance)
            linesQuery = linesQuery.Where(l => l.JournalEntry!.SourceType != JournalSourceType.OpeningBalance);

        var lines = await linesQuery
            .GroupBy(l => new { l.AccountId, l.JournalEntry!.Month })
            .Select(g => new { g.Key.AccountId, g.Key.Month, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToListAsync(ct);

        var byAccMonth = lines.ToDictionary(x => (x.AccountId, x.Month));
        var rows = new List<MonthlyMatrixRowDto>();
        var mRev = new decimal[12];
        var mCogs = new decimal[12];
        var mExp = new decimal[12];
        var mOther = new decimal[12];
        var mNet = new decimal[12];

        foreach (var acc in accounts)
        {
            var sec = acc.AccountType!.ReportSection;
            var isRevSide = sec is ReportSection.OperatingRevenue or ReportSection.OtherIncome;
            var months = new decimal[12];
            var hasAnyMonth = false;

            for (var m = 1; m <= 12; m++)
            {
                if (!byAccMonth.TryGetValue((acc.Id, m), out var v)) continue;
                var amt = isRevSide ? (v.Credit - v.Debit) : (v.Debit - v.Credit);
                if (amt != 0m) hasAnyMonth = true;
                months[m - 1] = amt;

                if (sec == ReportSection.OperatingRevenue)
                    mRev[m - 1] += amt;
                else if (sec is ReportSection.CogsRawMaterial or ReportSection.CogsDirectLabor or ReportSection.CogsOverhead or ReportSection.CogsPurchase or ReportSection.CogsDirect)
                    mCogs[m - 1] += amt;
                else if (sec is ReportSection.SellingExpense or ReportSection.GeneralAdminExpense)
                    mExp[m - 1] += amt;
                else if (sec == ReportSection.OtherIncome)
                    mOther[m - 1] += amt;
                else if (sec is ReportSection.OtherExpense or ReportSection.IncomeTaxExpense)
                    mOther[m - 1] -= amt;

                mNet[m - 1] += isRevSide ? amt : -amt;
            }

            if (!acc.IsActive && !hasAnyMonth) continue;
            rows.Add(new MonthlyMatrixRowDto(acc.Id, acc.Code, acc.NameId, acc.NameZh, sec, months, months.Sum()));
        }

        return new IncomeStatement12MonthDto(
            year,
            rows,
            mRev,
            mCogs,
            mExp,
            mNet,
            mRev.Sum(),
            mCogs.Sum(),
            mExp.Sum(),
            mNet.Sum(),
            mOther,
            mOther.Sum());
    }

    public static async Task<BalanceSheetReportDto> BuildBalanceSheetAsync(
        CoreAccountingDbContext db,
        int year,
        int asOfMonth,
        CancellationToken ct)
    {
        var asOfDate = new DateOnly(year, asOfMonth, DateTime.DaysInMonth(year, asOfMonth));
        var (rollups, priorYearsNetProfit) = await FinancialReportEngine.LoadPeriodRollupsAsync(db, year, 1, asOfMonth, null, ct);

        var curAssets = new List<ReportAccountLineDto>();
        var fixedAssets = new List<ReportAccountLineDto>();
        var curLiab = new List<ReportAccountLineDto>();
        var ltLiab = new List<ReportAccountLineDto>();
        var equityLines = new List<ReportAccountLineDto>();

        decimal currentNetProfit = 0m;
        foreach (var r in rollups)
        {
            var netDminusK = (r.OpeningDebit - r.OpeningCredit) + (r.MutationDebit - r.MutationCredit);
            var pos = r.Account.AccountType!.ReportPosition;
            var sec = r.Account.AccountType.ReportSection;

            if (pos == ReportPosition.IncomeStatement)
            {
                currentNetProfit += -netDminusK;
                continue;
            }

            if (r.Account.Code == "313" && netDminusK == 0m) continue;

            var signedAssetOrEq = sec is ReportSection.CurrentAsset or ReportSection.FixedAsset or ReportSection.ContraAsset
                ? netDminusK
                : -netDminusK;

            var line = new ReportAccountLineDto(
                r.Account.Id, r.Account.Code, r.Account.NameId, r.Account.NameZh,
                sec, r.Account.FiscalCategory, signedAssetOrEq);

            switch (sec)
            {
                case ReportSection.CurrentAsset:
                    curAssets.Add(line);
                    break;
                case ReportSection.FixedAsset:
                case ReportSection.ContraAsset:
                    fixedAssets.Add(line);
                    break;
                case ReportSection.CurrentLiability:
                    curLiab.Add(line);
                    break;
                case ReportSection.LongTermLiability:
                    ltLiab.Add(line);
                    break;
                case ReportSection.Equity:
                case ReportSection.ContraEquity:
                    equityLines.Add(line);
                    break;
            }
        }

        var totalCa = curAssets.Sum(x => x.Amount);
        var totalFa = fixedAssets.Sum(x => x.Amount);
        var totalAssets = totalCa + totalFa;
        var totalCl = curLiab.Sum(x => x.Amount);
        var totalLtl = ltLiab.Sum(x => x.Amount);
        var totalLiab = totalCl + totalLtl;
        var totalEq = equityLines.Sum(x => x.Amount) + currentNetProfit;
        var totalLAndE = totalLiab + totalEq;
        var diff = Math.Round(totalAssets - totalLAndE, 4, MidpointRounding.AwayFromZero);

        return new BalanceSheetReportDto(
            year, asOfMonth, asOfDate,
            curAssets, totalCa,
            fixedAssets, totalFa, totalAssets,
            curLiab, totalCl,
            ltLiab, totalLtl, totalLiab,
            equityLines, priorYearsNetProfit, currentNetProfit, totalEq,
            totalLAndE, diff, diff == 0m);
    }
}
