using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase30UserAllCompaniesMigrator
{
    public static async Task EnsureColumnsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            ALTER TABLE users
                ADD COLUMN IF NOT EXISTS has_all_companies_access BOOLEAN NOT NULL DEFAULT FALSE;
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
