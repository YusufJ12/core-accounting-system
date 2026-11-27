namespace CoreAccounting.Domain.Entities;

public sealed class TaxRegulation
{
    public Guid Id { get; set; }
    public string RuleCode { get; set; } = string.Empty;
    public string NameId { get; set; } = string.Empty;
    public string NameZh { get; set; } = string.Empty;
    public string RegulationRef { get; set; } = string.Empty;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public decimal StandardRatePercent { get; set; }
    public decimal? SmallTurnoverLimit { get; set; }
    public decimal? FacilityTurnoverCap { get; set; }
    public decimal? FacilityDiscountPercent { get; set; }
    public int DppFactorNumerator { get; set; } = 1;
    public int DppFactorDenominator { get; set; } = 1;
    public decimal PkpRoundingUnit { get; set; } = 1000m;
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<TaxRateBracket> Brackets { get; set; } = new List<TaxRateBracket>();
}

public sealed class TaxRateBracket
{
    public Guid Id { get; set; }
    public Guid TaxRegulationId { get; set; }
    public int TierOrder { get; set; }
    public decimal MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public decimal RatePercent { get; set; }

    public TaxRegulation? TaxRegulation { get; set; }
}
