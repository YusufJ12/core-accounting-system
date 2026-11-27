using CoreAccounting.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Configurations;

public static class Phase3EntityConfigurations
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<JournalEntry>(e =>
        {
            e.ToTable("journal_entries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.JournalNumber).HasColumnName("journal_number").HasMaxLength(40).IsRequired();
            e.Property(x => x.EntryDate).HasColumnName("entry_date");
            e.Property(x => x.Year).HasColumnName("year");
            e.Property(x => x.Month).HasColumnName("month");
            e.Property(x => x.ReferenceNo).HasColumnName("reference_no").HasMaxLength(80).IsRequired();
            e.Property(x => x.SourceType).HasColumnName("source_type").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(24).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(500).IsRequired();
            e.Property(x => x.TotalDebit).HasColumnName("total_debit").HasPrecision(19, 4);
            e.Property(x => x.TotalCredit).HasColumnName("total_credit").HasPrecision(19, 4);
            e.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            e.Property(x => x.CreatedByName).HasColumnName("created_by_name").HasMaxLength(200).IsRequired();
            e.Property(x => x.CreatedByOrigin).HasColumnName("created_by_origin").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.ReviewedByUserId).HasColumnName("reviewed_by_user_id");
            e.Property(x => x.ReviewedByName).HasColumnName("reviewed_by_name").HasMaxLength(200);
            e.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            e.Property(x => x.ReviewNote).HasColumnName("review_note").HasMaxLength(400);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.CompanyId, x.JournalNumber }).IsUnique();
            e.HasIndex(x => new { x.CompanyId, x.EntryDate, x.Status });
        });

        modelBuilder.Entity<JournalLine>(e =>
        {
            e.ToTable("journal_lines");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.JournalEntryId).HasColumnName("journal_entry_id");
            e.Property(x => x.LineNo).HasColumnName("line_no");
            e.Property(x => x.AccountId).HasColumnName("account_id");
            e.Property(x => x.ProjectId).HasColumnName("project_id");
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(300).IsRequired();
            e.Property(x => x.Debit).HasColumnName("debit").HasPrecision(19, 4);
            e.Property(x => x.Credit).HasColumnName("credit").HasPrecision(19, 4);
            e.Property(x => x.FiscalOverrideCategory).HasColumnName("fiscal_override_category").HasConversion<string>().HasMaxLength(32);
            e.HasIndex(x => new { x.CompanyId, x.AccountId, x.JournalEntryId });
            e.HasOne(x => x.JournalEntry).WithMany(j => j.Lines).HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<WorksheetTemplate>(e =>
        {
            e.ToTable("worksheet_templates");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(160).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(160).IsRequired();
            e.Property(x => x.PrimaryAccountId).HasColumnName("primary_account_id");
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(300);
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            e.HasOne(x => x.PrimaryAccount).WithMany().HasForeignKey(x => x.PrimaryAccountId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorksheetColumn>(e =>
        {
            e.ToTable("worksheet_columns");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.TemplateId).HasColumnName("template_id");
            e.Property(x => x.ColumnOrder).HasColumnName("column_order");
            e.Property(x => x.HeaderId).HasColumnName("header_id").HasMaxLength(120).IsRequired();
            e.Property(x => x.HeaderZh).HasColumnName("header_zh").HasMaxLength(120).IsRequired();
            e.Property(x => x.ContraAccountId).HasColumnName("contra_account_id");
            e.Property(x => x.Direction).HasColumnName("direction").HasConversion<string>().HasMaxLength(16).IsRequired();
            e.HasOne(x => x.Template).WithMany(t => t.Columns).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ContraAccount).WithMany().HasForeignKey(x => x.ContraAccountId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ImportJob>(e =>
        {
            e.ToTable("import_jobs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.UploadedByUserId).HasColumnName("uploaded_by_user_id");
            e.Property(x => x.UploadedByName).HasColumnName("uploaded_by_name").HasMaxLength(200).IsRequired();
            e.Property(x => x.UploadedByOrigin).HasColumnName("uploaded_by_origin").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(260).IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(24).IsRequired();
            e.Property(x => x.TotalRows).HasColumnName("total_rows");
            e.Property(x => x.ProcessedRows).HasColumnName("processed_rows");
            e.Property(x => x.CreatedJournalsCount).HasColumnName("created_journals_count");
            e.Property(x => x.ErrorJson).HasColumnName("error_json").HasColumnType("jsonb");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.CompletedAt).HasColumnName("completed_at");
            e.HasIndex(x => new { x.CompanyId, x.CreatedAt });
        });
    }
}
