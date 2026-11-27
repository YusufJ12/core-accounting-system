using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class JournalEntry
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string JournalNumber { get; set; } = string.Empty;
    public DateOnly EntryDate { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public string ReferenceNo { get; set; } = string.Empty;
    public JournalSourceType SourceType { get; set; }
    public JournalStatus Status { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public UserOriginType CreatedByOrigin { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public string? ReviewedByName { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<JournalLine> Lines { get; set; } = new List<JournalLine>();
}
