using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record OpeningBalanceRowDto(
    Guid AccountId,
    string AccountCode,
    string NameId,
    string NameZh,
    NormalBalance NormalBalance,
    decimal Debit,
    decimal Credit);

public sealed record OpeningBalanceSheetDto(
    Guid CompanyId,
    DateOnly OpeningBalanceDate,
    Guid? JournalEntryId,
    string? JournalNumber,
    JournalStatus? Status,
    decimal TotalDebit,
    decimal TotalCredit,
    IReadOnlyList<OpeningBalanceRowDto> Rows);

public sealed record SaveOpeningBalanceLineInput(
    Guid AccountId,
    decimal Debit,
    decimal Credit);

public sealed record SaveOpeningBalanceRequest(
    IReadOnlyList<SaveOpeningBalanceLineInput> Lines,
    bool SubmitForPosting = true);

public sealed record RolloverPreviewRowDto(
    Guid AccountId,
    string AccountCode,
    string NameId,
    string NameZh,
    NormalBalance NormalBalance,
    decimal EndingDebit,
    decimal EndingCredit,
    bool IsRetainedEarningsRollover);

public sealed record RolloverPreviewDto(
    Guid CompanyId,
    int TargetYear,
    DateOnly EffectiveDate,
    decimal PriorYearsNetProfit,
    string? RetainedEarningsAccountCode,
    decimal TotalDebit,
    decimal TotalCredit,
    IReadOnlyList<RolloverPreviewRowDto> Rows);
