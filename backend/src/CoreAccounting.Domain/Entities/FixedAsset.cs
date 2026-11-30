using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class FixedAsset
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string NameId { get; set; } = string.Empty;
    public string NameZh { get; set; } = string.Empty;
    public Guid DepreciationGroupId { get; set; }
    public DepreciationMethod DepreciationMethod { get; set; }
    public AssetCostAllocation Allocation { get; set; }
    public DateOnly AcquisitionDate { get; set; }
    public decimal AcquisitionCost { get; set; }
    public decimal SalvageValue { get; set; }
    public decimal InitialAccumulatedDepreciation { get; set; }
    public int InitialDepreciatedMonths { get; set; }
    public Guid AssetAccountId { get; set; }
    public Guid AccumDepAccountId { get; set; }
    public Guid DepExpenseAccountId { get; set; }
    public Guid? ProjectId { get; set; }
    public FixedAssetStatus Status { get; set; } = FixedAssetStatus.Active;
    public DateOnly? DisposedDate { get; set; }
    public decimal? DisposalProceeds { get; set; }
    public decimal? DisposalGainLoss { get; set; }
    public Guid? DisposalJournalEntryId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public FiscalDepreciationGroup? DepreciationGroup { get; set; }
    public Account? AssetAccount { get; set; }
    public Account? AccumDepAccount { get; set; }
    public Account? DepExpenseAccount { get; set; }
    public CompanyProject? Project { get; set; }
    public ICollection<AssetDepreciationEntry> DepreciationEntries { get; set; } = new List<AssetDepreciationEntry>();
}

public sealed class AssetDepreciationEntry
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid FixedAssetId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public DateOnly PeriodDate { get; set; }
    public decimal DepreciationAmount { get; set; }
    public decimal AccumulatedAfter { get; set; }
    public decimal BookValueAfter { get; set; }
    public Guid? JournalEntryId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public FixedAsset? FixedAsset { get; set; }
    public JournalEntry? JournalEntry { get; set; }
}
