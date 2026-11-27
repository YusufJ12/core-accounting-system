using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class JournalLine
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid JournalEntryId { get; set; }
    public int LineNo { get; set; }
    public Guid AccountId { get; set; }
    public Guid? ProjectId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public FiscalCategory? FiscalOverrideCategory { get; set; }

    public JournalEntry? JournalEntry { get; set; }
    public Account? Account { get; set; }
    public CompanyProject? Project { get; set; }
}
