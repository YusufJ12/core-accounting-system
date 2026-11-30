using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record InventoryAccountBalanceDto(
    Guid AccountId,
    string AccountCode,
    string NameId,
    string NameZh,
    string AccountTypeCode,
    decimal CurrentBookBalance);

public sealed record InventoryClosingDto(
    Guid Id,
    int Year,
    int Month,
    DateOnly ClosingDate,
    Guid InventoryAccountId,
    string InventoryAccountCode,
    string InventoryAccountNameId,
    string InventoryAccountNameZh,
    Guid CogsAccountId,
    string CogsAccountCode,
    string CogsAccountNameId,
    decimal OpeningBookValue,
    decimal EndingStockValue,
    decimal AdjustmentAmount,
    Guid? JournalEntryId,
    string? JournalNumber,
    string? Notes,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    string CogsAccountNameZh = "");

public sealed record InventoryClosingOverviewDto(
    IReadOnlyList<InventoryAccountBalanceDto> InventoryAccounts,
    IReadOnlyList<InventoryClosingDto> History);

public sealed record SaveInventoryClosingRequest(
    int Year,
    int Month,
    Guid InventoryAccountId,
    Guid CogsAccountId,
    decimal EndingStockValue,
    string? Notes);

public sealed record UpdateInventoryClosingRequest(
    decimal EndingStockValue,
    string? Notes);

public sealed record FirmCompanyMonitorRowDto(
    Guid CompanyId,
    string Code,
    string Name,
    string? NameZh,
    IndustryType IndustryType,
    TaxRegime TaxRegime,
    bool IsPkp,
    int AccountsCount,
    int PostedJournalsCount,
    int PendingReviewCount,
    int DraftCount,
    int OpenPeriodsCount,
    int LockedPeriodsCount,
    DateOnly? LastEntryDate,
    decimal YtdRevenue,
    decimal YtdNetProfit,
    string HealthStatus);

public sealed record FirmDashboardDto(
    int Year,
    int TotalCompanies,
    int TotalPendingReviews,
    int CompaniesReadyOrLocked,
    int CompaniesMissingCoa,
    IReadOnlyList<FirmCompanyMonitorRowDto> Companies);
