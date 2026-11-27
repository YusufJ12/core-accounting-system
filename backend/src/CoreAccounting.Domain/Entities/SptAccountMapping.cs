using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class SptAccountMapping
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameId { get; set; } = string.Empty;
    public string NameZh { get; set; } = string.Empty;
    public ReportPosition ReportPosition { get; set; }
    public int SortOrder { get; set; }
}
