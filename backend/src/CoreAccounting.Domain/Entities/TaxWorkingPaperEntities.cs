namespace CoreAccounting.Domain.Entities;

public sealed class TaxLossCarryforward
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public int LossYear { get; set; }
    public int ExpiresInYear { get; set; }
    public decimal InitialLossAmount { get; set; }
    public decimal UsedAmountPriorYears { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class AnnualTaxWorksheet
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public int TaxYear { get; set; }
    public string ManualAdjustmentsJson { get; set; } = "[]";
    public decimal CreditPph22 { get; set; }
    public decimal CreditPph23 { get; set; }
    public decimal CreditPph24 { get; set; }
    public decimal CreditPph25 { get; set; }
    public string? Notes { get; set; }
    public bool IsLocked { get; set; }
    public string? SnapshotJson { get; set; }
    public string UpdatedByName { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
}
