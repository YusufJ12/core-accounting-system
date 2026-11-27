using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase10SchemaMigrator
{
    public static async Task EnsureColumnsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            ALTER TABLE companies ADD COLUMN IF NOT EXISTS city varchar(100) NOT NULL DEFAULT '';
            ALTER TABLE companies ADD COLUMN IF NOT EXISTS signatory_name varchar(150) NOT NULL DEFAULT '';
            ALTER TABLE companies ADD COLUMN IF NOT EXISTS signatory_title_id varchar(150) NOT NULL DEFAULT 'Direktur Utama';
            ALTER TABLE companies ADD COLUMN IF NOT EXISTS signatory_title_zh varchar(150) NOT NULL DEFAULT '总经理';

            ALTER TABLE system_settings ADD COLUMN IF NOT EXISTS default_export_lang_mode varchar(20) NOT NULL DEFAULT 'auto';
            ALTER TABLE system_settings ADD COLUMN IF NOT EXISTS show_pdf_addresses boolean NOT NULL DEFAULT true;
            ALTER TABLE system_settings ADD COLUMN IF NOT EXISTS show_pdf_signature_block boolean NOT NULL DEFAULT true;
            ALTER TABLE system_settings ADD COLUMN IF NOT EXISTS idle_timeout_minutes int NOT NULL DEFAULT 30;

            UPDATE companies
            SET city = 'Jakarta', signatory_name = 'Hendra Kusuma', signatory_title_id = 'Direktur Utama', signatory_title_zh = '总经理'
            WHERE code = 'CKP' AND signatory_name = '';

            UPDATE companies
            SET city = 'Bekasi', signatory_name = 'Bambang Suryono', signatory_title_id = 'Direktur Utama', signatory_title_zh = '总经理'
            WHERE code = 'SBM' AND signatory_name = '';
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
