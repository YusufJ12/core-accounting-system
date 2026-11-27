using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase2SchemaMigrator
{
    public static async Task EnsureTablesAndRlsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS account_types (
                id uuid PRIMARY KEY,
                code varchar(32) NOT NULL,
                name_id varchar(120) NOT NULL,
                name_zh varchar(120) NOT NULL,
                normal_balance varchar(16) NOT NULL,
                report_position varchar(24) NOT NULL,
                report_section varchar(32) NOT NULL,
                default_fiscal_category varchar(32) NOT NULL,
                sort_order integer NOT NULL,
                is_system boolean NOT NULL,
                is_active boolean NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_account_types_code ON account_types (code);

            CREATE TABLE IF NOT EXISTS tax_regulations (
                id uuid PRIMARY KEY,
                rule_code varchar(48) NOT NULL,
                name_id varchar(200) NOT NULL,
                name_zh varchar(200) NOT NULL,
                regulation_ref varchar(160) NOT NULL,
                effective_from date NOT NULL,
                effective_to date NULL,
                standard_rate_percent numeric(19,4) NOT NULL,
                small_turnover_limit numeric(19,4) NULL,
                facility_turnover_cap numeric(19,4) NULL,
                facility_discount_percent numeric(19,4) NULL,
                dpp_factor_numerator integer NOT NULL,
                dpp_factor_denominator integer NOT NULL,
                pkp_rounding_unit numeric(19,4) NOT NULL,
                notes varchar(500) NULL,
                created_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_tax_regulations_rule_code_effective_from ON tax_regulations (rule_code, effective_from);

            CREATE TABLE IF NOT EXISTS tax_rate_brackets (
                id uuid PRIMARY KEY,
                tax_regulation_id uuid NOT NULL REFERENCES tax_regulations(id) ON DELETE CASCADE,
                tier_order integer NOT NULL,
                min_amount numeric(19,4) NOT NULL,
                max_amount numeric(19,4) NULL,
                rate_percent numeric(19,4) NOT NULL
            );

            CREATE TABLE IF NOT EXISTS fiscal_depreciation_groups (
                id uuid PRIMARY KEY,
                code varchar(32) NOT NULL,
                name_id varchar(160) NOT NULL,
                name_zh varchar(160) NOT NULL,
                asset_kind varchar(32) NOT NULL,
                useful_life_years integer NOT NULL,
                straight_line_rate_percent numeric(19,4) NOT NULL,
                declining_balance_rate_percent numeric(19,4) NULL,
                effective_from date NOT NULL,
                effective_to date NULL,
                regulation_ref varchar(160) NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_fiscal_depreciation_groups_code ON fiscal_depreciation_groups (code);

            CREATE TABLE IF NOT EXISTS spt_account_mappings (
                id uuid PRIMARY KEY,
                code varchar(32) NOT NULL,
                name_id varchar(160) NOT NULL,
                name_zh varchar(160) NOT NULL,
                report_position varchar(24) NOT NULL,
                sort_order integer NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_spt_account_mappings_code ON spt_account_mappings (code);

            CREATE TABLE IF NOT EXISTS coa_templates (
                id uuid PRIMARY KEY,
                code varchar(32) NOT NULL,
                name_id varchar(160) NOT NULL,
                name_zh varchar(160) NOT NULL,
                industry_type varchar(32) NOT NULL,
                description_id varchar(400) NOT NULL,
                description_zh varchar(400) NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_coa_templates_code ON coa_templates (code);

            CREATE TABLE IF NOT EXISTS coa_template_items (
                id uuid PRIMARY KEY,
                template_id uuid NOT NULL REFERENCES coa_templates(id) ON DELETE CASCADE,
                code varchar(30) NOT NULL,
                parent_code varchar(30) NULL,
                name_id varchar(200) NOT NULL,
                name_zh varchar(200) NOT NULL,
                account_type_code varchar(32) NOT NULL,
                is_header boolean NOT NULL,
                fiscal_category varchar(32) NOT NULL,
                spt_mapping_code varchar(32) NULL,
                sort_order integer NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_coa_template_items_template_id_code ON coa_template_items (template_id, code);

            CREATE TABLE IF NOT EXISTS accounts (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                code varchar(30) NOT NULL,
                parent_id uuid NULL REFERENCES accounts(id) ON DELETE RESTRICT,
                name_id varchar(200) NOT NULL,
                name_zh varchar(200) NOT NULL,
                account_type_id uuid NOT NULL REFERENCES account_types(id) ON DELETE RESTRICT,
                normal_balance varchar(16) NOT NULL,
                is_header boolean NOT NULL,
                fiscal_category varchar(32) NOT NULL,
                spt_mapping_id uuid NULL REFERENCES spt_account_mappings(id) ON DELETE SET NULL,
                is_active boolean NOT NULL,
                created_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_accounts_company_id_code ON accounts (company_id, code);

            CREATE TABLE IF NOT EXISTS company_projects (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                code varchar(32) NOT NULL,
                name_id varchar(160) NOT NULL,
                name_zh varchar(160) NULL,
                category varchar(64) NOT NULL,
                is_active boolean NOT NULL,
                created_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_company_projects_company_id_code ON company_projects (company_id, code);

            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO coreacc_app;

            ALTER TABLE accounts ENABLE ROW LEVEL SECURITY;
            ALTER TABLE accounts FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS accounts_tenant_isolation ON accounts;
            CREATE POLICY accounts_tenant_isolation ON accounts
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            ALTER TABLE company_projects ENABLE ROW LEVEL SECURITY;
            ALTER TABLE company_projects FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS company_projects_tenant_isolation ON company_projects;
            CREATE POLICY company_projects_tenant_isolation ON company_projects
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
