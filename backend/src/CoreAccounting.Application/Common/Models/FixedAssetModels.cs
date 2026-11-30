using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record AssetDepreciationEntryDto(
    Guid Id,
    int Year,
    int Month,
    DateOnly PeriodDate,
    decimal DepreciationAmount,
    decimal AccumulatedAfter,
    decimal BookValueAfter,
    Guid? JournalEntryId,
    string? JournalNumber);

public sealed record FixedAssetDto(
    Guid Id,
    string AssetCode,
    string NameId,
    string NameZh,
    Guid DepreciationGroupId,
    string DepreciationGroupCode,
    string DepreciationGroupNameId,
    int UsefulLifeYears,
    DepreciationAssetKind AssetKind,
    DepreciationMethod DepreciationMethod,
    AssetCostAllocation Allocation,
    DateOnly AcquisitionDate,
    decimal AcquisitionCost,
    decimal SalvageValue,
    Guid AssetAccountId,
    string AssetAccountCode,
    Guid AccumDepAccountId,
    string AccumDepAccountCode,
    Guid DepExpenseAccountId,
    string DepExpenseAccountCode,
    Guid? ProjectId,
    string? ProjectCode,
    FixedAssetStatus Status,
    decimal AccumulatedDepreciation,
    decimal CurrentBookValue,
    DateOnly? DisposedDate,
    decimal? DisposalProceeds,
    decimal? DisposalGainLoss,
    IReadOnlyList<AssetDepreciationEntryDto> Entries,
    decimal InitialAccumulatedDepreciation = 0m,
    int InitialDepreciatedMonths = 0);

public sealed record CreateFixedAssetRequest(
    string AssetCode,
    string NameId,
    string NameZh,
    Guid DepreciationGroupId,
    DepreciationMethod DepreciationMethod,
    AssetCostAllocation Allocation,
    DateOnly AcquisitionDate,
    decimal AcquisitionCost,
    decimal SalvageValue,
    Guid AssetAccountId,
    Guid AccumDepAccountId,
    Guid DepExpenseAccountId,
    Guid? ProjectId,
    decimal InitialAccumulatedDepreciation = 0m,
    int InitialDepreciatedMonths = 0);

public sealed record UpdateFixedAssetRequest(
    string NameId,
    string NameZh,
    Guid DepreciationGroupId,
    DepreciationMethod DepreciationMethod,
    AssetCostAllocation Allocation,
    DateOnly AcquisitionDate,
    decimal AcquisitionCost,
    decimal SalvageValue,
    Guid AssetAccountId,
    Guid AccumDepAccountId,
    Guid DepExpenseAccountId,
    Guid? ProjectId,
    decimal InitialAccumulatedDepreciation = 0m,
    int InitialDepreciatedMonths = 0);

public sealed record RunMonthlyDepreciationRequest(int Year, int Month);

public sealed record RunDepreciationResultDto(
    int ProcessedAssetsCount,
    decimal TotalDepreciationAmount,
    Guid? JournalEntryId,
    string? JournalNumber);

public sealed record DisposeFixedAssetRequest(
    DateOnly DisposalDate,
    Guid ProceedsAccountId,
    decimal DisposalProceeds,
    Guid GainLossAccountId,
    string? Notes);
