using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase4SchemaMigrator
{
    public static async Task EnsureTablesAndRlsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS inventory_closings (
                id uuid PRIMARY KEY,
                company_id uuid NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                year integer NOT NULL,
                month integer NOT NULL,
                closing_date date NOT NULL,
                inventory_account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE RESTRICT,
                cogs_account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE RESTRICT,
                opening_book_value numeric(19,4) NOT NULL,
                ending_stock_value numeric(19,4) NOT NULL,
                adjustment_amount numeric(19,4) NOT NULL,
                notes varchar(400) NULL,
                journal_entry_id uuid NULL REFERENCES journal_entries(id) ON DELETE SET NULL,
                created_by_user_id uuid NOT NULL,
                created_by_name varchar(200) NOT NULL,
                created_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_inventory_closings_company_period_acc
                ON inventory_closings (company_id, year, month, inventory_account_id);

            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO coreacc_app;

            ALTER TABLE inventory_closings ENABLE ROW LEVEL SECURITY;
            ALTER TABLE inventory_closings FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS inventory_closings_tenant_isolation ON inventory_closings;
            CREATE POLICY inventory_closings_tenant_isolation ON inventory_closings
                USING (app_can_access_company(company_id))
                WITH CHECK (app_can_access_company(company_id));
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
