using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase11SchemaMigrator
{
    public static async Task EnsureColumnsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            ALTER TABLE users
                ADD COLUMN IF NOT EXISTS avatar_data_url text NULL;
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
