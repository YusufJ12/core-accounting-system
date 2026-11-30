using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record GeneralLedgerMutationDto(
    Guid JournalEntryId,
    string JournalNumber,
    DateOnly EntryDate,
    string ReferenceNo,
    JournalSourceType SourceType,
    string? ProjectCode,
    string Description,
    decimal Debit,
    decimal Credit,
    decimal RunningBalance);

public sealed record GeneralLedgerAccountDto(
    Guid AccountId,
    string AccountCode,
    string NameId,
    string NameZh,
    NormalBalance NormalBalance,
    decimal OpeningBalance,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal EndingBalance,
    IReadOnlyList<GeneralLedgerMutationDto> Mutations);

public sealed record GeneralLedgerReportDto(
    int Year,
    int FromMonth,
    int ToMonth,
    IReadOnlyList<GeneralLedgerAccountDto> Accounts);

public sealed record Worksheet10RowDto(
    Guid AccountId,
    string AccountCode,
    string NameId,
    string NameZh,
    ReportPosition ReportPosition,
    NormalBalance NormalBalance,
    decimal OpeningDebit,
    decimal OpeningCredit,
    decimal MutationDebit,
    decimal MutationCredit,
    decimal EndingDebit,
    decimal EndingCredit,
    decimal IncomeDebit,
    decimal IncomeCredit,
    decimal BalanceDebit,
    decimal BalanceCredit);

public sealed record Worksheet10ReportDto(
    int Year,
    int FromMonth,
    int ToMonth,
    IReadOnlyList<Worksheet10RowDto> Rows,
    decimal TotalOpeningDebit,
    decimal TotalOpeningCredit,
    decimal TotalMutationDebit,
    decimal TotalMutationCredit,
    decimal TotalEndingDebit,
    decimal TotalEndingCredit,
    decimal SubtotalIncomeDebit,
    decimal SubtotalIncomeCredit,
    decimal SubtotalBalanceDebit,
    decimal SubtotalBalanceCredit,
    decimal NetProfitOrLoss,
    decimal FinalIncomeDebit,
    decimal FinalIncomeCredit,
    decimal FinalBalanceDebit,
    decimal FinalBalanceCredit,
    bool IsFrozenSnapshot = false);

public sealed record ReportAccountLineDto(
    Guid AccountId,
    string AccountCode,
    string NameId,
    string NameZh,
    ReportSection Section,
    FiscalCategory FiscalCategory,
    decimal Amount);

public sealed record ManufacturingCogsBreakdownDto(
    decimal RawMaterialUsed,
    decimal DirectLabor,
    decimal FactoryOverhead,
    decimal DirectAndPurchaseCogs,
    decimal TotalCogs);

public sealed record IncomeStatementReportDto(
    int Year,
    int FromMonth,
    int ToMonth,
    IReadOnlyList<ReportAccountLineDto> RevenueLines,
    decimal TotalOperatingRevenue,
    IReadOnlyList<ReportAccountLineDto> CogsLines,
    ManufacturingCogsBreakdownDto CogsBreakdown,
    decimal GrossProfit,
    IReadOnlyList<ReportAccountLineDto> OperatingExpenseLines,
    decimal TotalOperatingExpense,
    decimal OperatingProfit,
    IReadOnlyList<ReportAccountLineDto> OtherIncomeExpenseLines,
    decimal NetOtherIncomeExpense,
    decimal ProfitBeforeTax,
    IReadOnlyList<ReportAccountLineDto> TaxExpenseLines,
    decimal TotalTaxExpense,
    decimal NetProfit,
    bool IsFrozenSnapshot = false);

public sealed record MonthlyMatrixRowDto(
    Guid AccountId,
    string AccountCode,
    string NameId,
    string NameZh,
    ReportSection Section,
    IReadOnlyList<decimal> Months,
    decimal AnnualTotal);

public sealed record IncomeStatement12MonthDto(
    int Year,
    IReadOnlyList<MonthlyMatrixRowDto> Rows,
    IReadOnlyList<decimal> MonthlyRevenueTotals,
    IReadOnlyList<decimal> MonthlyCogsTotals,
    IReadOnlyList<decimal> MonthlyExpenseTotals,
    IReadOnlyList<decimal> MonthlyNetProfitTotals,
    decimal AnnualRevenue,
    decimal AnnualCogs,
    decimal AnnualExpense,
    decimal AnnualNetProfit,
    IReadOnlyList<decimal>? MonthlyOtherNetTotals = null,
    decimal AnnualOtherNet = 0m);

public sealed record BalanceSheetReportDto(
    int Year,
    int AsOfMonth,
    DateOnly AsOfDate,
    IReadOnlyList<ReportAccountLineDto> CurrentAssets,
    decimal TotalCurrentAssets,
    IReadOnlyList<ReportAccountLineDto> FixedAndContraAssets,
    decimal TotalNetFixedAssets,
    decimal TotalAssets,
    IReadOnlyList<ReportAccountLineDto> CurrentLiabilities,
    decimal TotalCurrentLiabilities,
    IReadOnlyList<ReportAccountLineDto> LongTermLiabilities,
    decimal TotalLongTermLiabilities,
    decimal TotalLiabilities,
    IReadOnlyList<ReportAccountLineDto> EquityLines,
    decimal PriorYearsRetainedProfit,
    decimal CurrentPeriodNetProfit,
    decimal TotalEquity,
    decimal TotalLiabilitiesAndEquity,
    decimal Difference,
    bool IsBalanced,
    bool IsFrozenSnapshot = false);
