using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class AccountType
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameId { get; set; } = string.Empty;
    public string NameZh { get; set; } = string.Empty;
    public NormalBalance NormalBalance { get; set; }
    public ReportPosition ReportPosition { get; set; }
    public ReportSection ReportSection { get; set; }
    public FiscalCategory DefaultFiscalCategory { get; set; } = FiscalCategory.DeductibleNormal;
    public int SortOrder { get; set; }
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; } = true;
}
