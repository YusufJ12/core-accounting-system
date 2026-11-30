using CoreAccounting.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Configurations;

public static class Phase5EntityConfigurations
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FixedAsset>(e =>
        {
            e.ToTable("fixed_assets");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.AssetCode).HasColumnName("asset_code").HasMaxLength(32).IsRequired();
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(200).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(200).IsRequired();
            e.Property(x => x.DepreciationGroupId).HasColumnName("depreciation_group_id");
            e.Property(x => x.DepreciationMethod).HasColumnName("depreciation_method").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.Allocation).HasColumnName("allocation").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.AcquisitionDate).HasColumnName("acquisition_date");
            e.Property(x => x.AcquisitionCost).HasColumnName("acquisition_cost").HasPrecision(19, 4);
            e.Property(x => x.SalvageValue).HasColumnName("salvage_value").HasPrecision(19, 4);
            e.Property(x => x.InitialAccumulatedDepreciation).HasColumnName("initial_accumulated_depreciation").HasPrecision(19, 4);
            e.Property(x => x.InitialDepreciatedMonths).HasColumnName("initial_depreciated_months");
            e.Property(x => x.AssetAccountId).HasColumnName("asset_account_id");
            e.Property(x => x.AccumDepAccountId).HasColumnName("accum_dep_account_id");
            e.Property(x => x.DepExpenseAccountId).HasColumnName("dep_expense_account_id");
            e.Property(x => x.ProjectId).HasColumnName("project_id");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(24).IsRequired();
            e.Property(x => x.DisposedDate).HasColumnName("disposed_date");
            e.Property(x => x.DisposalProceeds).HasColumnName("disposal_proceeds").HasPrecision(19, 4);
            e.Property(x => x.DisposalGainLoss).HasColumnName("disposal_gain_loss").HasPrecision(19, 4);
            e.Property(x => x.DisposalJournalEntryId).HasColumnName("disposal_journal_entry_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.CompanyId, x.AssetCode }).IsUnique();
            e.HasOne(x => x.DepreciationGroup).WithMany().HasForeignKey(x => x.DepreciationGroupId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssetAccount).WithMany().HasForeignKey(x => x.AssetAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AccumDepAccount).WithMany().HasForeignKey(x => x.AccumDepAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DepExpenseAccount).WithMany().HasForeignKey(x => x.DepExpenseAccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AssetDepreciationEntry>(e =>
        {
            e.ToTable("asset_depreciation_entries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.FixedAssetId).HasColumnName("fixed_asset_id");
            e.Property(x => x.Year).HasColumnName("year");
            e.Property(x => x.Month).HasColumnName("month");
            e.Property(x => x.PeriodDate).HasColumnName("period_date");
            e.Property(x => x.DepreciationAmount).HasColumnName("depreciation_amount").HasPrecision(19, 4);
            e.Property(x => x.AccumulatedAfter).HasColumnName("accumulated_after").HasPrecision(19, 4);
            e.Property(x => x.BookValueAfter).HasColumnName("book_value_after").HasPrecision(19, 4);
            e.Property(x => x.JournalEntryId).HasColumnName("journal_entry_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.CompanyId, x.FixedAssetId, x.Year, x.Month }).IsUnique();
            e.HasOne(x => x.FixedAsset).WithMany(f => f.DepreciationEntries).HasForeignKey(x => x.FixedAssetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.JournalEntry).WithMany().HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<TaxLossCarryforward>(e =>
        {
            e.ToTable("tax_loss_carryforwards");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.LossYear).HasColumnName("loss_year");
            e.Property(x => x.ExpiresInYear).HasColumnName("expires_in_year");
            e.Property(x => x.InitialLossAmount).HasColumnName("initial_loss_amount").HasPrecision(19, 4);
            e.Property(x => x.UsedAmountPriorYears).HasColumnName("used_amount_prior_years").HasPrecision(19, 4);
            e.Property(x => x.IsAutoGenerated).HasColumnName("is_auto_generated");
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(300);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.CompanyId, x.LossYear }).IsUnique();
        });

        modelBuilder.Entity<TaxLossUtilization>(e =>
        {
            e.ToTable("tax_loss_utilizations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.TaxLossCarryforwardId).HasColumnName("tax_loss_carryforward_id");
            e.Property(x => x.TaxYear).HasColumnName("tax_year");
            e.Property(x => x.UsedAmount).HasColumnName("used_amount").HasPrecision(19, 4);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.CompanyId, x.TaxLossCarryforwardId, x.TaxYear }).IsUnique();
            e.HasIndex(x => new { x.CompanyId, x.TaxYear });
            e.HasOne(x => x.TaxLossCarryforward).WithMany(c => c.Utilizations).HasForeignKey(x => x.TaxLossCarryforwardId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AnnualTaxWorksheet>(e =>
        {
            e.ToTable("annual_tax_worksheets");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.TaxYear).HasColumnName("tax_year");
            e.Property(x => x.ManualAdjustmentsJson).HasColumnName("manual_adjustments_json").HasColumnType("jsonb").IsRequired();
            e.Property(x => x.CreditPph22).HasColumnName("credit_pph22").HasPrecision(19, 4);
            e.Property(x => x.CreditPph23).HasColumnName("credit_pph23").HasPrecision(19, 4);
            e.Property(x => x.CreditPph24).HasColumnName("credit_pph24").HasPrecision(19, 4);
            e.Property(x => x.CreditPph25).HasColumnName("credit_pph25").HasPrecision(19, 4);
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(500);
            e.Property(x => x.IsLocked).HasColumnName("is_locked");
            e.Property(x => x.SnapshotJson).HasColumnName("snapshot_json").HasColumnType("jsonb");
            e.Property(x => x.UpdatedByName).HasColumnName("updated_by_name").HasMaxLength(200).IsRequired();
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.CompanyId, x.TaxYear }).IsUnique();
        });
    }
}
