using CoreAccounting.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Configurations;

public static class Phase2EntityConfigurations
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AccountType>(e =>
        {
            e.ToTable("account_types");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(120).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(120).IsRequired();
            e.Property(x => x.NormalBalance).HasColumnName("normal_balance").HasConversion<string>().HasMaxLength(16).IsRequired();
            e.Property(x => x.ReportPosition).HasColumnName("report_position").HasConversion<string>().HasMaxLength(24).IsRequired();
            e.Property(x => x.ReportSection).HasColumnName("report_section").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.DefaultFiscalCategory).HasColumnName("default_fiscal_category").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
            e.Property(x => x.IsSystem).HasColumnName("is_system");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<TaxRegulation>(e =>
        {
            e.ToTable("tax_regulations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RuleCode).HasColumnName("rule_code").HasMaxLength(48).IsRequired();
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(200).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(200).IsRequired();
            e.Property(x => x.RegulationRef).HasColumnName("regulation_ref").HasMaxLength(160).IsRequired();
            e.Property(x => x.EffectiveFrom).HasColumnName("effective_from");
            e.Property(x => x.EffectiveTo).HasColumnName("effective_to");
            e.Property(x => x.StandardRatePercent).HasColumnName("standard_rate_percent").HasPrecision(19, 4);
            e.Property(x => x.SmallTurnoverLimit).HasColumnName("small_turnover_limit").HasPrecision(19, 4);
            e.Property(x => x.FacilityTurnoverCap).HasColumnName("facility_turnover_cap").HasPrecision(19, 4);
            e.Property(x => x.FacilityDiscountPercent).HasColumnName("facility_discount_percent").HasPrecision(19, 4);
            e.Property(x => x.DppFactorNumerator).HasColumnName("dpp_factor_numerator");
            e.Property(x => x.DppFactorDenominator).HasColumnName("dpp_factor_denominator");
            e.Property(x => x.PkpRoundingUnit).HasColumnName("pkp_rounding_unit").HasPrecision(19, 4);
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.RuleCode, x.EffectiveFrom }).IsUnique();
        });

        modelBuilder.Entity<TaxRateBracket>(e =>
        {
            e.ToTable("tax_rate_brackets");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TaxRegulationId).HasColumnName("tax_regulation_id");
            e.Property(x => x.TierOrder).HasColumnName("tier_order");
            e.Property(x => x.MinAmount).HasColumnName("min_amount").HasPrecision(19, 4);
            e.Property(x => x.MaxAmount).HasColumnName("max_amount").HasPrecision(19, 4);
            e.Property(x => x.RatePercent).HasColumnName("rate_percent").HasPrecision(19, 4);
            e.HasOne(x => x.TaxRegulation).WithMany(r => r.Brackets).HasForeignKey(x => x.TaxRegulationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FiscalDepreciationGroup>(e =>
        {
            e.ToTable("fiscal_depreciation_groups");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(160).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(160).IsRequired();
            e.Property(x => x.AssetKind).HasColumnName("asset_kind").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.UsefulLifeYears).HasColumnName("useful_life_years");
            e.Property(x => x.StraightLineRatePercent).HasColumnName("straight_line_rate_percent").HasPrecision(19, 4);
            e.Property(x => x.DecliningBalanceRatePercent).HasColumnName("declining_balance_rate_percent").HasPrecision(19, 4);
            e.Property(x => x.EffectiveFrom).HasColumnName("effective_from");
            e.Property(x => x.EffectiveTo).HasColumnName("effective_to");
            e.Property(x => x.RegulationRef).HasColumnName("regulation_ref").HasMaxLength(160).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<SptAccountMapping>(e =>
        {
            e.ToTable("spt_account_mappings");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(160).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(160).IsRequired();
            e.Property(x => x.ReportPosition).HasColumnName("report_position").HasConversion<string>().HasMaxLength(24).IsRequired();
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<CoaTemplate>(e =>
        {
            e.ToTable("coa_templates");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(160).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(160).IsRequired();
            e.Property(x => x.IndustryType).HasColumnName("industry_type").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.DescriptionId).HasColumnName("description_id").HasMaxLength(400);
            e.Property(x => x.DescriptionZh).HasColumnName("description_zh").HasMaxLength(400);
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<CoaTemplateItem>(e =>
        {
            e.ToTable("coa_template_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TemplateId).HasColumnName("template_id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(30).IsRequired();
            e.Property(x => x.ParentCode).HasColumnName("parent_code").HasMaxLength(30);
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(200).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(200).IsRequired();
            e.Property(x => x.AccountTypeCode).HasColumnName("account_type_code").HasMaxLength(32).IsRequired();
            e.Property(x => x.IsHeader).HasColumnName("is_header");
            e.Property(x => x.FiscalCategory).HasColumnName("fiscal_category").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.SptMappingCode).HasColumnName("spt_mapping_code").HasMaxLength(32);
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
            e.HasIndex(x => new { x.TemplateId, x.Code }).IsUnique();
            e.HasOne(x => x.Template).WithMany(t => t.Items).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Account>(e =>
        {
            e.ToTable("accounts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(30).IsRequired();
            e.Property(x => x.ParentId).HasColumnName("parent_id");
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(200).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(200).IsRequired();
            e.Property(x => x.AccountTypeId).HasColumnName("account_type_id");
            e.Property(x => x.NormalBalance).HasColumnName("normal_balance").HasConversion<string>().HasMaxLength(16).IsRequired();
            e.Property(x => x.IsHeader).HasColumnName("is_header");
            e.Property(x => x.FiscalCategory).HasColumnName("fiscal_category").HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.SptMappingId).HasColumnName("spt_mapping_id");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            e.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AccountType).WithMany().HasForeignKey(x => x.AccountTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SptMapping).WithMany().HasForeignKey(x => x.SptMappingId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CompanyProject>(e =>
        {
            e.ToTable("company_projects");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CompanyId).HasColumnName("company_id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
            e.Property(x => x.NameId).HasColumnName("name_id").HasMaxLength(160).IsRequired();
            e.Property(x => x.NameZh).HasColumnName("name_zh").HasMaxLength(160);
            e.Property(x => x.Category).HasColumnName("category").HasMaxLength(64).IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            e.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
