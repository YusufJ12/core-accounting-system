using CoreAccounting.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Configurations;

public static class Phase4EntityConfigurations
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryClosing>(e =>
        {
            e.ToTable("inventory_closings");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.Year).HasColumnName("year");
            e.Property(x => x.Month).HasColumnName("month");
            e.Property(x => x.ClosingDate).HasColumnName("closing_date");
            e.Property(x => x.InventoryAccountId).HasColumnName("inventory_account_id");
            e.Property(x => x.CogsAccountId).HasColumnName("cogs_account_id");
            e.Property(x => x.OpeningBookValue).HasColumnName("opening_book_value").HasPrecision(19, 4);
            e.Property(x => x.EndingStockValue).HasColumnName("ending_stock_value").HasPrecision(19, 4);
            e.Property(x => x.AdjustmentAmount).HasColumnName("adjustment_amount").HasPrecision(19, 4);
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(400);
            e.Property(x => x.JournalEntryId).HasColumnName("journal_entry_id");
            e.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            e.Property(x => x.CreatedByName).HasColumnName("created_by_name").HasMaxLength(200).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.CompanyId, x.Year, x.Month, x.InventoryAccountId }).IsUnique();
            e.HasOne(x => x.InventoryAccount).WithMany().HasForeignKey(x => x.InventoryAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CogsAccount).WithMany().HasForeignKey(x => x.CogsAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.JournalEntry).WithMany().HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
