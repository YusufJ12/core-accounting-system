using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase24TaxAndAssetSchemaMigrator
{
    public static async Task EnsureSchemaAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            ALTER TABLE fixed_assets
                ADD COLUMN IF NOT EXISTS initial_accumulated_depreciation numeric(19,4) NOT NULL DEFAULT 0;
            ALTER TABLE fixed_assets
                ADD COLUMN IF NOT EXISTS initial_depreciated_months integer NOT NULL DEFAULT 0;

            ALTER TABLE tax_loss_carryforwards
                ADD COLUMN IF NOT EXISTS is_auto_generated boolean NOT NULL DEFAULT false;

            CREATE TABLE IF NOT EXISTS tax_loss_utilizations (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                tax_loss_carryforward_id uuid NOT NULL REFERENCES tax_loss_carryforwards(id) ON DELETE CASCADE,
                tax_year integer NOT NULL,
                used_amount numeric(19,4) NOT NULL,
                created_at timestamptz NOT NULL DEFAULT now()
            );

            CREATE UNIQUE INDEX IF NOT EXISTS ix_tax_loss_utilizations_company_cf_year
                ON tax_loss_utilizations (company_id, tax_loss_carryforward_id, tax_year);
            CREATE INDEX IF NOT EXISTS ix_tax_loss_utilizations_company_year
                ON tax_loss_utilizations (company_id, tax_year);

            ALTER TABLE tax_loss_utilizations ENABLE ROW LEVEL SECURITY;
            ALTER TABLE tax_loss_utilizations FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS tax_loss_utilizations_tenant_isolation ON tax_loss_utilizations;
            CREATE POLICY tax_loss_utilizations_tenant_isolation ON tax_loss_utilizations
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));

            GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE tax_loss_utilizations TO coreacc_app;
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
