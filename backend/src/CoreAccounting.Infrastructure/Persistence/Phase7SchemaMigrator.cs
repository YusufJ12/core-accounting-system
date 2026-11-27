using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase7SchemaMigrator
{
    public static async Task EnsureTablesAndRlsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS system_settings (
                id uuid PRIMARY KEY,
                app_name_id varchar(120) NOT NULL,
                app_name_zh varchar(120) NOT NULL,
                app_subtitle_id varchar(250) NOT NULL,
                app_subtitle_zh varchar(250) NOT NULL,
                brand_short_code varchar(8) NOT NULL,
                firm_name_id varchar(200) NOT NULL,
                firm_name_zh varchar(200) NOT NULL,
                firm_license_no varchar(100) NOT NULL,
                firm_npwp varchar(50) NOT NULL,
                firm_address varchar(500) NOT NULL,
                firm_email varchar(150) NOT NULL,
                firm_phone varchar(60) NOT NULL,
                footer_text_id varchar(300) NOT NULL,
                footer_text_zh varchar(300) NOT NULL,
                support_contact varchar(150) NOT NULL,
                pdf_footer_note_id varchar(250) NOT NULL,
                pdf_footer_note_zh varchar(250) NOT NULL,
                default_signatory_name varchar(150) NOT NULL DEFAULT '',
                default_signatory_title_id varchar(150) NOT NULL DEFAULT '',
                default_signatory_title_zh varchar(150) NOT NULL DEFAULT '',
                default_currency_code varchar(12) NOT NULL DEFAULT 'IDR',
                default_fiscal_year int NOT NULL DEFAULT 2026,
                fiscal_year_min int NOT NULL DEFAULT 2024,
                fiscal_year_max int NOT NULL DEFAULT 2028,
                show_login_demo_panel boolean NOT NULL DEFAULT true,
                system_announcement_id varchar(500) NULL,
                system_announcement_zh varchar(500) NULL,
                updated_at timestamptz NOT NULL DEFAULT now(),
                updated_by_user_id uuid NULL
            );

            GRANT SELECT, INSERT, UPDATE, DELETE ON system_settings TO coreacc_app;
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
