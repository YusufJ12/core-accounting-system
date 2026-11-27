using CoreAccounting.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Configurations;

public static class Phase7EntityConfigurations
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SystemSetting>(entity =>
        {
            entity.ToTable("system_settings");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.AppNameId).HasColumnName("app_name_id").HasMaxLength(120).IsRequired();
            entity.Property(x => x.AppNameZh).HasColumnName("app_name_zh").HasMaxLength(120).IsRequired();
            entity.Property(x => x.AppSubtitleId).HasColumnName("app_subtitle_id").HasMaxLength(250).IsRequired();
            entity.Property(x => x.AppSubtitleZh).HasColumnName("app_subtitle_zh").HasMaxLength(250).IsRequired();
            entity.Property(x => x.BrandShortCode).HasColumnName("brand_short_code").HasMaxLength(8).IsRequired();
            entity.Property(x => x.AppLogoDataUrl).HasColumnName("app_logo_data_url");
            entity.Property(x => x.FaviconDataUrl).HasColumnName("favicon_data_url");

            entity.Property(x => x.FirmNameId).HasColumnName("firm_name_id").HasMaxLength(200).IsRequired();
            entity.Property(x => x.FirmNameZh).HasColumnName("firm_name_zh").HasMaxLength(200).IsRequired();
            entity.Property(x => x.FirmLicenseNo).HasColumnName("firm_license_no").HasMaxLength(100).IsRequired();
            entity.Property(x => x.FirmNpwp).HasColumnName("firm_npwp").HasMaxLength(50).IsRequired();
            entity.Property(x => x.FirmAddress).HasColumnName("firm_address").HasMaxLength(500).IsRequired();
            entity.Property(x => x.FirmEmail).HasColumnName("firm_email").HasMaxLength(150).IsRequired();
            entity.Property(x => x.FirmPhone).HasColumnName("firm_phone").HasMaxLength(60).IsRequired();

            entity.Property(x => x.FooterTextId).HasColumnName("footer_text_id").HasMaxLength(300).IsRequired();
            entity.Property(x => x.FooterTextZh).HasColumnName("footer_text_zh").HasMaxLength(300).IsRequired();
            entity.Property(x => x.SupportContact).HasColumnName("support_contact").HasMaxLength(150).IsRequired();

            entity.Property(x => x.PdfFooterNoteId).HasColumnName("pdf_footer_note_id").HasMaxLength(250).IsRequired();
            entity.Property(x => x.PdfFooterNoteZh).HasColumnName("pdf_footer_note_zh").HasMaxLength(250).IsRequired();
            entity.Property(x => x.DefaultSignatoryName).HasColumnName("default_signatory_name").HasMaxLength(150).IsRequired();
            entity.Property(x => x.DefaultSignatoryTitleId).HasColumnName("default_signatory_title_id").HasMaxLength(150).IsRequired();
            entity.Property(x => x.DefaultSignatoryTitleZh).HasColumnName("default_signatory_title_zh").HasMaxLength(150).IsRequired();

            entity.Property(x => x.DefaultCurrencyCode).HasColumnName("default_currency_code").HasMaxLength(12).IsRequired();
            entity.Property(x => x.DefaultFiscalYear).HasColumnName("default_fiscal_year");
            entity.Property(x => x.FiscalYearMin).HasColumnName("fiscal_year_min");
            entity.Property(x => x.FiscalYearMax).HasColumnName("fiscal_year_max");
            entity.Property(x => x.ShowLoginDemoPanel).HasColumnName("show_login_demo_panel");
            entity.Property(x => x.SystemAnnouncementId).HasColumnName("system_announcement_id").HasMaxLength(500);
            entity.Property(x => x.SystemAnnouncementZh).HasColumnName("system_announcement_zh").HasMaxLength(500);
            entity.Property(x => x.DefaultExportLangMode).HasColumnName("default_export_lang_mode").HasMaxLength(20).IsRequired();
            entity.Property(x => x.ShowPdfAddresses).HasColumnName("show_pdf_addresses");
            entity.Property(x => x.ShowPdfSignatureBlock).HasColumnName("show_pdf_signature_block");
            entity.Property(x => x.IdleTimeoutMinutes).HasColumnName("idle_timeout_minutes");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.Property(x => x.UpdatedByUserId).HasColumnName("updated_by_user_id");
        });
    }
}
