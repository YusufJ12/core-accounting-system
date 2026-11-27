using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class RlsSchemaInitializer
{
    public static async Task EnsureSchemaAndRlsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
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
    }
}
