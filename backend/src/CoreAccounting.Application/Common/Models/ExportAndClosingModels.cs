namespace CoreAccounting.Application.Common.Models;

public sealed record AnnualClosingSnapshotDto(
    int TaxYear,
    DateTimeOffset ClosedAt,
    string ClosedByName,
    Worksheet10ReportDto Worksheet10,
    IncomeStatementReportDto IncomeStatement,
    BalanceSheetReportDto BalanceSheet,
    CorporateTaxComputationDto TaxComputation);

public sealed record AnnualClosingStatusDto(
    int TaxYear,
    bool IsLocked,
    DateTimeOffset? LockedAt,
    string? LockedByName,
    decimal? FrozenNetProfit,
    decimal? FrozenCorporateTaxPayable,
    int OpenPeriodsCount,
    int LockedPeriodsCount,
    int PendingReviewJournalsCount);
