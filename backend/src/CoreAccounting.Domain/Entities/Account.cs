using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class Account
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public string NameId { get; set; } = string.Empty;
    public string NameZh { get; set; } = string.Empty;
    public Guid AccountTypeId { get; set; }
    public NormalBalance NormalBalance { get; set; }
    public bool IsHeader { get; set; }
    public FiscalCategory FiscalCategory { get; set; } = FiscalCategory.DeductibleNormal;
    public Guid? SptMappingId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }

    public Company? Company { get; set; }
    public Account? Parent { get; set; }
    public AccountType? AccountType { get; set; }
    public SptAccountMapping? SptMapping { get; set; }
}
