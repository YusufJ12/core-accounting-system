using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class FiscalPeriod
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public FiscalPeriodStatus Status { get; set; } = FiscalPeriodStatus.Open;
    public DateTimeOffset? LockedAt { get; set; }
    public Guid? LockedByUserId { get; set; }

    public Company? Company { get; set; }
}
