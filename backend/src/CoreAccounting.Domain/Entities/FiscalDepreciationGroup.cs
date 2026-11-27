using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class FiscalDepreciationGroup
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameId { get; set; } = string.Empty;
    public string NameZh { get; set; } = string.Empty;
    public DepreciationAssetKind AssetKind { get; set; }
    public int UsefulLifeYears { get; set; }
    public decimal StraightLineRatePercent { get; set; }
    public decimal? DecliningBalanceRatePercent { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string RegulationRef { get; set; } = string.Empty;
}
