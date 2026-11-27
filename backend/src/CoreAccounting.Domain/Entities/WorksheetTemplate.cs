using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class WorksheetTemplate
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameId { get; set; } = string.Empty;
    public string NameZh { get; set; } = string.Empty;
    public Guid PrimaryAccountId { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }

    public Account? PrimaryAccount { get; set; }
    public ICollection<WorksheetColumn> Columns { get; set; } = new List<WorksheetColumn>();
}

public sealed class WorksheetColumn
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid TemplateId { get; set; }
    public int ColumnOrder { get; set; }
    public string HeaderId { get; set; } = string.Empty;
    public string HeaderZh { get; set; } = string.Empty;
    public Guid ContraAccountId { get; set; }
    public WorksheetDirection Direction { get; set; }

    public WorksheetTemplate? Template { get; set; }
    public Account? ContraAccount { get; set; }
}
