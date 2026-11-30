using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase22SecuritySchemaMigrator
{
    public static async Task EnsureSecuritySchemaAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            ALTER TABLE users ADD COLUMN IF NOT EXISTS token_version int NOT NULL DEFAULT 1;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS failed_login_count int NOT NULL DEFAULT 0;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS lockout_until timestamptz NULL;

            ALTER TABLE system_settings ALTER COLUMN show_login_demo_panel SET DEFAULT false;

            -- Enforce least privilege for tenant runtime role coreacc_app:
            -- Read-only on global reference/identity tables; DML only on RLS-protected tenant tables.
            REVOKE INSERT, UPDATE, DELETE ON
                users,
                companies,
                user_company_access,
                system_settings,
                account_types,
                tax_regulations,
                tax_rate_brackets,
                fiscal_depreciation_groups,
                spt_account_mappings,
                coa_templates,
                coa_template_items
            FROM coreacc_app;

            GRANT SELECT ON
                users,
                companies,
                user_company_access,
                system_settings,
                account_types,
                tax_regulations,
                tax_rate_brackets,
                fiscal_depreciation_groups,
                spt_account_mappings,
                coa_templates,
                coa_template_items
            TO coreacc_app;
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
