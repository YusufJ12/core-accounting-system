using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record JournalLineDto(
    Guid Id,
    int LineNo,
    Guid AccountId,
    string AccountCode,
    string AccountNameId,
    string AccountNameZh,
    Guid? ProjectId,
    string? ProjectCode,
    string Description,
    decimal Debit,
    decimal Credit,
    FiscalCategory? FiscalOverrideCategory);

public sealed record JournalEntryDto(
    Guid Id,
    Guid CompanyId,
    string JournalNumber,
    DateOnly EntryDate,
    int Year,
    int Month,
    string ReferenceNo,
    JournalSourceType SourceType,
    JournalStatus Status,
    string Description,
    decimal TotalDebit,
    decimal TotalCredit,
    Guid CreatedByUserId,
    string CreatedByName,
    UserOriginType CreatedByOrigin,
    Guid? ReviewedByUserId,
    string? ReviewedByName,
    DateTimeOffset? ReviewedAt,
    string? ReviewNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<JournalLineDto> Lines);

public sealed record JournalListSummaryDto(
    IReadOnlyList<JournalEntryDto> Items,
    int TotalCount,
    int PostedCount,
    int PendingReviewCount,
    int DraftCount,
    decimal TotalPostedDebit,
    decimal TotalPostedCredit,
    int FilteredCount = 0,
    int Page = 1,
    int PageSize = 100);

public sealed record SaveJournalLineInput(
    Guid AccountId,
    Guid? ProjectId,
    string Description,
    decimal Debit,
    decimal Credit,
    FiscalCategory? FiscalOverrideCategory);

public sealed record SaveJournalEntryRequest(
    DateOnly EntryDate,
    string ReferenceNo,
    string Description,
    bool SubmitForPosting,
    IReadOnlyList<SaveJournalLineInput> Lines);

public sealed record ReviewJournalRequest(string? ReviewNote);

public sealed record ReverseJournalRequest(DateOnly ReversalDate, string? Description = null);
