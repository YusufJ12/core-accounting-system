using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase16SchemaMigrator
{
    public static async Task EnsureColumnsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            ALTER TABLE system_settings
                ADD COLUMN IF NOT EXISTS app_logo_data_url text NULL,
                ADD COLUMN IF NOT EXISTS favicon_data_url text NULL;
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
