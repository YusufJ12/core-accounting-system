using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class Company
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameZh { get; set; }
    public string Npwp { get; set; } = string.Empty;
    public IndustryType IndustryType { get; set; }
    public bool IsPkp { get; set; }
    public TaxRegime TaxRegime { get; set; }
    public int? UmkmStartYear { get; set; }
    public bool RequireClientReview { get; set; } = true;
    public int FiscalYearStartMonth { get; set; } = 1;
    public DateOnly OpeningBalanceDate { get; set; }
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string SignatoryName { get; set; } = string.Empty;
    public string SignatoryTitleId { get; set; } = "Direktur Utama";
    public string SignatoryTitleZh { get; set; } = "总经理";
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<UserCompanyAccess> UserAccesses { get; set; } = new List<UserCompanyAccess>();
    public ICollection<FiscalPeriod> FiscalPeriods { get; set; } = new List<FiscalPeriod>();
}
