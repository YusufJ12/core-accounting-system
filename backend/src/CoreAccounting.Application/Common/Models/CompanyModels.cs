using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record CompanyDto(
    Guid Id,
    string Code,
    string Name,
    string? NameZh,
    string Npwp,
    IndustryType IndustryType,
    bool IsPkp,
    TaxRegime TaxRegime,
    int? UmkmStartYear,
    bool RequireClientReview,
    int FiscalYearStartMonth,
    DateOnly OpeningBalanceDate,
    string Address,
    bool IsActive,
    CompanyRole EffectiveRole,
    int OpenPeriodsCount,
    int LockedPeriodsCount,
    string City = "",
    string SignatoryName = "",
    string SignatoryTitleId = "Direktur Utama",
    string SignatoryTitleZh = "总经理",
    int AccountsCount = 0,
    bool HasOpeningBalance = false,
    int PostedJournalsCount = 0,
    int PendingReviewCount = 0
);

public sealed record CreateCompanyRequest(
    string Code,
    string Name,
    string? NameZh,
    string Npwp,
    IndustryType IndustryType,
    bool IsPkp,
    TaxRegime TaxRegime,
    int? UmkmStartYear,
    bool RequireClientReview,
    DateOnly OpeningBalanceDate,
    string Address,
    string City = "",
    string SignatoryName = "",
    string SignatoryTitleId = "Direktur Utama",
    string SignatoryTitleZh = "总经理",
    int AccountsCount = 0,
    bool HasOpeningBalance = false,
    int PostedJournalsCount = 0,
    int PendingReviewCount = 0
);

public sealed record UpdateCompanyRequest(
    string Name,
    string? NameZh,
    string Npwp,
    IndustryType IndustryType,
    bool IsPkp,
    TaxRegime TaxRegime,
    int? UmkmStartYear,
    bool RequireClientReview,
    DateOnly OpeningBalanceDate,
    string Address,
    bool IsActive,
    string City = "",
    string SignatoryName = "",
    string SignatoryTitleId = "Direktur Utama",
    string SignatoryTitleZh = "总经理",
    int AccountsCount = 0,
    bool HasOpeningBalance = false,
    int PostedJournalsCount = 0,
    int PendingReviewCount = 0
);
