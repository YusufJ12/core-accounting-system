namespace CoreAccounting.Domain.Entities;

public sealed class InventoryClosing
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public DateOnly ClosingDate { get; set; }
    public Guid InventoryAccountId { get; set; }
    public Guid CogsAccountId { get; set; }
    public decimal OpeningBookValue { get; set; }
    public decimal EndingStockValue { get; set; }
    public decimal AdjustmentAmount { get; set; }
    public string? Notes { get; set; }
    public Guid? JournalEntryId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public Account? InventoryAccount { get; set; }
    public Account? CogsAccount { get; set; }
    public JournalEntry? JournalEntry { get; set; }
}
