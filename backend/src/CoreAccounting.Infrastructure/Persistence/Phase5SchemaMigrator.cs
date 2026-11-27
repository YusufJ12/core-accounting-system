using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase5SchemaMigrator
{
    public static async Task EnsureTablesAndRlsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS fixed_assets (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                asset_code varchar(32) NOT NULL,
                name_id varchar(200) NOT NULL,
                name_zh varchar(200) NOT NULL,
                depreciation_group_id uuid NOT NULL REFERENCES fiscal_depreciation_groups(id) ON DELETE RESTRICT,
                depreciation_method varchar(32) NOT NULL,
                allocation varchar(32) NOT NULL,
                acquisition_date date NOT NULL,
                acquisition_cost numeric(19,4) NOT NULL,
                salvage_value numeric(19,4) NOT NULL,
                asset_account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE RESTRICT,
                accum_dep_account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE RESTRICT,
                dep_expense_account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE RESTRICT,
                project_id uuid NULL REFERENCES company_projects(id) ON DELETE SET NULL,
                status varchar(24) NOT NULL,
                disposed_date date NULL,
                disposal_proceeds numeric(19,4) NULL,
                disposal_gain_loss numeric(19,4) NULL,
                disposal_journal_entry_id uuid NULL,
                created_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_fixed_assets_company_code ON fixed_assets (company_id, asset_code);

            CREATE TABLE IF NOT EXISTS asset_depreciation_entries (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                fixed_asset_id uuid NOT NULL REFERENCES fixed_assets(id) ON DELETE CASCADE,
                year integer NOT NULL,
                month integer NOT NULL,
                period_date date NOT NULL,
                depreciation_amount numeric(19,4) NOT NULL,
                accumulated_after numeric(19,4) NOT NULL,
                book_value_after numeric(19,4) NOT NULL,
                journal_entry_id uuid NULL REFERENCES journal_entries(id) ON DELETE SET NULL,
                created_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_asset_dep_entries_asset_period
                ON asset_depreciation_entries (company_id, fixed_asset_id, year, month);

            CREATE TABLE IF NOT EXISTS tax_loss_carryforwards (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                loss_year integer NOT NULL,
                expires_in_year integer NOT NULL,
                initial_loss_amount numeric(19,4) NOT NULL,
                used_amount_prior_years numeric(19,4) NOT NULL,
                notes varchar(300) NULL,
                created_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_tax_loss_carryforwards_company_year
                ON tax_loss_carryforwards (company_id, loss_year);

            CREATE TABLE IF NOT EXISTS annual_tax_worksheets (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                tax_year integer NOT NULL,
                manual_adjustments_json jsonb NOT NULL,
                credit_pph22 numeric(19,4) NOT NULL,
                credit_pph23 numeric(19,4) NOT NULL,
                credit_pph24 numeric(19,4) NOT NULL,
                credit_pph25 numeric(19,4) NOT NULL,
                notes varchar(500) NULL,
                is_locked boolean NOT NULL,
                snapshot_json jsonb NULL,
                updated_by_name varchar(200) NOT NULL,
                updated_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_annual_tax_worksheets_company_year
                ON annual_tax_worksheets (company_id, tax_year);

            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO coreacc_app;

            ALTER TABLE fixed_assets ENABLE ROW LEVEL SECURITY;
            ALTER TABLE fixed_assets FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS fixed_assets_tenant_isolation ON fixed_assets;
            CREATE POLICY fixed_assets_tenant_isolation ON fixed_assets
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            ALTER TABLE asset_depreciation_entries ENABLE ROW LEVEL SECURITY;
            ALTER TABLE asset_depreciation_entries FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS asset_depreciation_entries_tenant_isolation ON asset_depreciation_entries;
            CREATE POLICY asset_depreciation_entries_tenant_isolation ON asset_depreciation_entries
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            ALTER TABLE tax_loss_carryforwards ENABLE ROW LEVEL SECURITY;
            ALTER TABLE tax_loss_carryforwards FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS tax_loss_carryforwards_tenant_isolation ON tax_loss_carryforwards;
            CREATE POLICY tax_loss_carryforwards_tenant_isolation ON tax_loss_carryforwards
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            ALTER TABLE annual_tax_worksheets ENABLE ROW LEVEL SECURITY;
            ALTER TABLE annual_tax_worksheets FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS annual_tax_worksheets_tenant_isolation ON annual_tax_worksheets;
            CREATE POLICY annual_tax_worksheets_tenant_isolation ON annual_tax_worksheets
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
