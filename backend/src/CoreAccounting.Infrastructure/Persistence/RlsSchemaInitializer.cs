using System.Data;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class RlsSchemaInitializer
{
    public static async Task EnsureSchemaAndRlsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        if (await IsSchemaReadyAsync(db, ct))
        {
            return;
        }

        await db.Database.EnsureCreatedAsync(ct);

        const string sql = """
            DO $$
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'coreacc_app') THEN
                    CREATE ROLE coreacc_app NOLOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
                END IF;
            END
            $$;

            GRANT USAGE ON SCHEMA public TO coreacc_app;
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO coreacc_app;
            ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO coreacc_app;

            CREATE OR REPLACE FUNCTION app_can_access_company(target_company_id uuid)
            RETURNS boolean AS $$
            BEGIN
                IF current_setting('app.bypass_rls', true) = 'true' THEN
                    RETURN true;
                END IF;
                IF target_company_id IS NULL THEN
                    RETURN false;
                END IF;
                RETURN target_company_id::text = current_setting('app.current_company_id', true);
            END;
            $$ LANGUAGE plpgsql STABLE;

            ALTER TABLE fiscal_periods ENABLE ROW LEVEL SECURITY;
            ALTER TABLE fiscal_periods FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS fiscal_periods_tenant_isolation ON fiscal_periods;
            CREATE POLICY fiscal_periods_tenant_isolation ON fiscal_periods
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            ALTER TABLE audit_logs ENABLE ROW LEVEL SECURITY;
            ALTER TABLE audit_logs FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS audit_logs_tenant_isolation ON audit_logs;
            CREATE POLICY audit_logs_tenant_isolation ON audit_logs
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
        await Phase2SchemaMigrator.EnsureTablesAndRlsAsync(db, ct);
        await Phase3SchemaMigrator.EnsureTablesAndRlsAsync(db, ct);
        await Phase4SchemaMigrator.EnsureTablesAndRlsAsync(db, ct);
        await Phase5SchemaMigrator.EnsureTablesAndRlsAsync(db, ct);
        await Phase7SchemaMigrator.EnsureTablesAndRlsAsync(db, ct);
        await Phase10SchemaMigrator.EnsureColumnsAsync(db, ct);
        await Phase11SchemaMigrator.EnsureColumnsAsync(db, ct);
        await Phase15SchemaMigrator.EnsureColumnsAsync(db, ct);
        await Phase16SchemaMigrator.EnsureColumnsAsync(db, ct);
        await Phase24TaxAndAssetSchemaMigrator.EnsureSchemaAsync(db, ct);
        await Phase22SecuritySchemaMigrator.EnsureSecuritySchemaAsync(db, ct);
        await Phase30UserAllCompaniesMigrator.EnsureColumnsAsync(db, ct);
    }

    private static async Task<bool> IsSchemaReadyAsync(CoreAccountingDbContext db, CancellationToken ct)
    {
        const string checkSql = """
            SELECT (
                EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'coreacc_app')
                AND EXISTS (
                    SELECT 1 FROM information_schema.columns
                    WHERE table_schema = 'public' AND table_name = 'users' AND column_name = 'token_version'
                )
                AND EXISTS (
                    SELECT 1 FROM information_schema.columns
                    WHERE table_schema = 'public' AND table_name = 'users' AND column_name = 'lockout_until'
                )
                AND EXISTS (
                    SELECT 1 FROM information_schema.columns
                    WHERE table_schema = 'public' AND table_name = 'system_settings' AND column_name = 'favicon_data_url'
                )
                AND EXISTS (
                    SELECT 1 FROM information_schema.columns
                    WHERE table_schema = 'public' AND table_name = 'fixed_assets' AND column_name = 'initial_accumulated_depreciation'
                )
                AND EXISTS (
                    SELECT 1 FROM information_schema.columns
                    WHERE table_schema = 'public' AND table_name = 'tax_loss_carryforwards' AND column_name = 'is_auto_generated'
                )
                AND EXISTS (
                    SELECT 1 FROM information_schema.columns
                    WHERE table_schema = 'public' AND table_name = 'users' AND column_name = 'has_all_companies_access'
                )
                AND (
                    SELECT COUNT(*) FROM pg_class c
                    JOIN pg_namespace n ON n.oid = c.relnamespace
                    WHERE n.nspname = 'public'
                      AND c.relname IN (
                          'fiscal_periods','audit_logs','accounts','company_projects',
                          'journal_entries','journal_lines','worksheet_templates','worksheet_columns',
                          'import_jobs','inventory_closings','fixed_assets','asset_depreciation_entries',
                          'annual_tax_worksheets','tax_loss_carryforwards','tax_loss_utilizations'
                      )
                      AND c.relrowsecurity = true
                      AND c.relforcerowsecurity = true
                ) = 15
                AND NOT has_table_privilege('coreacc_app', 'public.users', 'INSERT')
                AND has_table_privilege('coreacc_app', 'public.users', 'SELECT')
                AND has_table_privilege('coreacc_app', 'public.journal_entries', 'INSERT')
                AND has_table_privilege('coreacc_app', 'public.tax_loss_utilizations', 'INSERT')
            );
            """;

        var conn = db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = checkSql;
            var scalar = await cmd.ExecuteScalarAsync(ct);
            return scalar is bool ready && ready;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }
    }
}
