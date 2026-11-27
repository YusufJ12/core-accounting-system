namespace CoreAccounting.Domain.Entities;

public sealed class CompanyProject
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameId { get; set; } = string.Empty;
    public string? NameZh { get; set; }
    public string Category { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }

    public Company? Company { get; set; }
}
