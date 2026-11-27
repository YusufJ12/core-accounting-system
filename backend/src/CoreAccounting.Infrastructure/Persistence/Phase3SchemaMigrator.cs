using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase3SchemaMigrator
{
    public static async Task EnsureTablesAndRlsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS journal_entries (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                journal_number varchar(40) NOT NULL,
                entry_date date NOT NULL,
                year integer NOT NULL,
                month integer NOT NULL,
                reference_no varchar(80) NOT NULL,
                source_type varchar(32) NOT NULL,
                status varchar(24) NOT NULL,
                description varchar(500) NOT NULL,
                total_debit numeric(19,4) NOT NULL,
                total_credit numeric(19,4) NOT NULL,
                created_by_user_id uuid NOT NULL,
                created_by_name varchar(200) NOT NULL,
                created_by_origin varchar(32) NOT NULL,
                reviewed_by_user_id uuid NULL,
                reviewed_by_name varchar(200) NULL,
                reviewed_at timestamptz NULL,
                review_note varchar(400) NULL,
                created_at timestamptz NOT NULL,
                updated_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_journal_entries_company_number ON journal_entries (company_id, journal_number);
            CREATE INDEX IF NOT EXISTS ix_journal_entries_company_date_status ON journal_entries (company_id, entry_date, status);

            CREATE TABLE IF NOT EXISTS journal_lines (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                journal_entry_id uuid NOT NULL REFERENCES journal_entries(id) ON DELETE CASCADE,
                line_no integer NOT NULL,
                account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE RESTRICT,
                project_id uuid NULL REFERENCES company_projects(id) ON DELETE SET NULL,
                description varchar(300) NOT NULL,
                debit numeric(19,4) NOT NULL,
                credit numeric(19,4) NOT NULL,
                fiscal_override_category varchar(32) NULL
            );
            CREATE INDEX IF NOT EXISTS ix_journal_lines_company_account_entry ON journal_lines (company_id, account_id, journal_entry_id);
            CREATE INDEX IF NOT EXISTS ix_journal_lines_entry ON journal_lines (journal_entry_id);

            CREATE TABLE IF NOT EXISTS worksheet_templates (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                code varchar(32) NOT NULL,
                name_id varchar(160) NOT NULL,
                name_zh varchar(160) NOT NULL,
                primary_account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE RESTRICT,
                description varchar(300) NULL,
                is_active boolean NOT NULL,
                created_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_worksheet_templates_company_code ON worksheet_templates (company_id, code);

            CREATE TABLE IF NOT EXISTS worksheet_columns (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                template_id uuid NOT NULL REFERENCES worksheet_templates(id) ON DELETE CASCADE,
                column_order integer NOT NULL,
                header_id varchar(120) NOT NULL,
                header_zh varchar(120) NOT NULL,
                contra_account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE RESTRICT,
                direction varchar(16) NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_worksheet_columns_template ON worksheet_columns (template_id);

            CREATE TABLE IF NOT EXISTS import_jobs (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                uploaded_by_user_id uuid NOT NULL,
                uploaded_by_name varchar(200) NOT NULL,
                uploaded_by_origin varchar(32) NOT NULL,
                file_name varchar(260) NOT NULL,
                status varchar(24) NOT NULL,
                total_rows integer NOT NULL,
                processed_rows integer NOT NULL,
                created_journals_count integer NOT NULL,
                error_json jsonb NULL,
                created_at timestamptz NOT NULL,
                completed_at timestamptz NULL
            );
            CREATE INDEX IF NOT EXISTS ix_import_jobs_company_created ON import_jobs (company_id, created_at DESC);

            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO coreacc_app;

            ALTER TABLE journal_entries ENABLE ROW LEVEL SECURITY;
            ALTER TABLE journal_entries FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS journal_entries_tenant_isolation ON journal_entries;
            CREATE POLICY journal_entries_tenant_isolation ON journal_entries
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            ALTER TABLE journal_lines ENABLE ROW LEVEL SECURITY;
            ALTER TABLE journal_lines FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS journal_lines_tenant_isolation ON journal_lines;
            CREATE POLICY journal_lines_tenant_isolation ON journal_lines
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            ALTER TABLE worksheet_templates ENABLE ROW LEVEL SECURITY;
            ALTER TABLE worksheet_templates FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS worksheet_templates_tenant_isolation ON worksheet_templates;
            CREATE POLICY worksheet_templates_tenant_isolation ON worksheet_templates
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            ALTER TABLE worksheet_columns ENABLE ROW LEVEL SECURITY;
            ALTER TABLE worksheet_columns FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS worksheet_columns_tenant_isolation ON worksheet_columns;
            CREATE POLICY worksheet_columns_tenant_isolation ON worksheet_columns
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            ALTER TABLE import_jobs ENABLE ROW LEVEL SECURITY;
            ALTER TABLE import_jobs FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS import_jobs_tenant_isolation ON import_jobs;
            CREATE POLICY import_jobs_tenant_isolation ON import_jobs
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
