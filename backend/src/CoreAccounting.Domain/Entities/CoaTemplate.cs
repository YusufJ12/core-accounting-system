using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class CoaTemplate
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameId { get; set; } = string.Empty;
    public string NameZh { get; set; } = string.Empty;
    public IndustryType IndustryType { get; set; }
    public string DescriptionId { get; set; } = string.Empty;
    public string DescriptionZh { get; set; } = string.Empty;

    public ICollection<CoaTemplateItem> Items { get; set; } = new List<CoaTemplateItem>();
}

public sealed class CoaTemplateItem
{
    public Guid Id { get; set; }
    public Guid TemplateId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? ParentCode { get; set; }
    public string NameId { get; set; } = string.Empty;
    public string NameZh { get; set; } = string.Empty;
    public string AccountTypeCode { get; set; } = string.Empty;
    public bool IsHeader { get; set; }
    public FiscalCategory FiscalCategory { get; set; } = FiscalCategory.DeductibleNormal;
    public string? SptMappingCode { get; set; }
    public int SortOrder { get; set; }

    public CoaTemplate? Template { get; set; }
}
