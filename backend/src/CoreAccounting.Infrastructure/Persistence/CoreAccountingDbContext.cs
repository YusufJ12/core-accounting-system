using CoreAccounting.Domain.Entities;
using CoreAccounting.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public sealed class CoreAccountingDbContext(DbContextOptions<CoreAccountingDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<UserCompanyAccess> UserCompanyAccesses => Set<UserCompanyAccess>();
    public DbSet<FiscalPeriod> FiscalPeriods => Set<FiscalPeriod>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<AccountType> AccountTypes => Set<AccountType>();
    public DbSet<TaxRegulation> TaxRegulations => Set<TaxRegulation>();
    public DbSet<TaxRateBracket> TaxRateBrackets => Set<TaxRateBracket>();
    public DbSet<FiscalDepreciationGroup> FiscalDepreciationGroups => Set<FiscalDepreciationGroup>();
    public DbSet<SptAccountMapping> SptAccountMappings => Set<SptAccountMapping>();
    public DbSet<CoaTemplate> CoaTemplates => Set<CoaTemplate>();
    public DbSet<CoaTemplateItem> CoaTemplateItems => Set<CoaTemplateItem>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<CompanyProject> CompanyProjects => Set<CompanyProject>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<WorksheetTemplate> WorksheetTemplates => Set<WorksheetTemplate>();
    public DbSet<WorksheetColumn> WorksheetColumns => Set<WorksheetColumn>();
    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();
    public DbSet<InventoryClosing> InventoryClosings => Set<InventoryClosing>();
    public DbSet<FixedAsset> FixedAssets => Set<FixedAsset>();
    public DbSet<AssetDepreciationEntry> AssetDepreciationEntries => Set<AssetDepreciationEntry>();
    public DbSet<TaxLossCarryforward> TaxLossCarryforwards => Set<TaxLossCarryforward>();
    public DbSet<TaxLossUtilization> TaxLossUtilizations => Set<TaxLossUtilization>();
    public DbSet<AnnualTaxWorksheet> AnnualTaxWorksheets => Set<AnnualTaxWorksheet>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Username).HasColumnName("username").HasMaxLength(64).IsRequired();
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(200).IsRequired();
            entity.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(200).IsRequired();
            entity.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            entity.Property(x => x.OriginType).HasColumnName("origin_type").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.SystemRole).HasColumnName("system_role").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.PreferredLanguage).HasColumnName("preferred_language").HasMaxLength(8).IsRequired();
            entity.Property(x => x.AvatarDataUrl).HasColumnName("avatar_data_url");
            entity.Property(x => x.IsActive).HasColumnName("is_active");
            entity.Property(x => x.HasAllCompaniesAccess).HasColumnName("has_all_companies_access").HasDefaultValue(false);
            entity.Property(x => x.TokenVersion).HasColumnName("token_version");
            entity.Property(x => x.FailedLoginCount).HasColumnName("failed_login_count");
            entity.Property(x => x.LockoutUntil).HasColumnName("lockout_until");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.LastLoginAt).HasColumnName("last_login_at");
            entity.HasIndex(x => x.Username).IsUnique();
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.ToTable("companies");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(24).IsRequired();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(200);
            entity.Property(x => x.Npwp).HasColumnName("npwp").HasMaxLength(40).IsRequired();
            entity.Property(x => x.IndustryType).HasColumnName("industry_type").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.IsPkp).HasColumnName("is_pkp");
            entity.Property(x => x.TaxRegime).HasColumnName("tax_regime").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.UmkmStartYear).HasColumnName("umkm_start_year");
            entity.Property(x => x.RequireClientReview).HasColumnName("require_client_review");
            entity.Property(x => x.FiscalYearStartMonth).HasColumnName("fiscal_year_start_month");
            entity.Property(x => x.OpeningBalanceDate).HasColumnName("opening_balance_date");
            entity.Property(x => x.Address).HasColumnName("address").HasMaxLength(500);
            entity.Property(x => x.City).HasColumnName("city").HasMaxLength(100);
            entity.Property(x => x.SignatoryName).HasColumnName("signatory_name").HasMaxLength(150);
            entity.Property(x => x.SignatoryTitleId).HasColumnName("signatory_title_id").HasMaxLength(150);
            entity.Property(x => x.SignatoryTitleZh).HasColumnName("signatory_title_zh").HasMaxLength(150);
            entity.Property(x => x.IsActive).HasColumnName("is_active");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<UserCompanyAccess>(entity =>
        {
            entity.ToTable("user_company_access");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.CompanyId).HasColumnName("company_id");
            entity.Property(x => x.CompanyRole).HasColumnName("company_role").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.UserId, x.CompanyId }).IsUnique();
            entity.HasOne(x => x.User).WithMany(u => u.CompanyAccesses).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Company).WithMany(c => c.UserAccesses).HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FiscalPeriod>(entity =>
        {
            entity.ToTable("fiscal_periods");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.CompanyId).HasColumnName("company_id");
            entity.Property(x => x.Year).HasColumnName("year");
            entity.Property(x => x.Month).HasColumnName("month");
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(x => x.LockedAt).HasColumnName("locked_at");
            entity.Property(x => x.LockedByUserId).HasColumnName("locked_by_user_id");
            entity.HasIndex(x => new { x.CompanyId, x.Year, x.Month }).IsUnique();
            entity.HasOne(x => x.Company).WithMany(c => c.FiscalPeriods).HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.CompanyId).HasColumnName("company_id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.ActorName).HasColumnName("actor_name").HasMaxLength(200).IsRequired();
            entity.Property(x => x.ActorOrigin).HasColumnName("actor_origin").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.Action).HasColumnName("action").HasMaxLength(64).IsRequired();
            entity.Property(x => x.EntityName).HasColumnName("entity_name").HasMaxLength(64).IsRequired();
            entity.Property(x => x.EntityId).HasColumnName("entity_id").HasMaxLength(64);
            entity.Property(x => x.Summary).HasColumnName("summary").HasMaxLength(500).IsRequired();
            entity.Property(x => x.DetailJson).HasColumnName("detail_json").HasColumnType("jsonb");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.CompanyId, x.CreatedAt });
        });

        Phase2EntityConfigurations.Configure(modelBuilder);
        Phase3EntityConfigurations.Configure(modelBuilder);
        Phase4EntityConfigurations.Configure(modelBuilder);
        Phase5EntityConfigurations.Configure(modelBuilder);
        Phase7EntityConfigurations.Configure(modelBuilder);
    }
}
