using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence;

public static class Phase15SchemaMigrator
{
    public static async Task EnsureColumnsAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            ALTER TABLE users
                ADD COLUMN IF NOT EXISTS username varchar(64) NULL;

            WITH candidates AS (
                SELECT id,
                       CASE
                           WHEN length(cleaned) < 3 THEN cleaned || '_usr'
                           ELSE left(cleaned, 56)
                       END AS base_uname,
                       created_at
                FROM (
                    SELECT id,
                           created_at,
                           COALESCE(
                               NULLIF(
                                   trim(both '.-_' FROM regexp_replace(lower(split_part(email, '@', 1)), '[^a-z0-9._-]+', '_', 'g')),
                                   ''
                               ),
                               'user'
                           ) AS cleaned
                    FROM users
                    WHERE username IS NULL OR btrim(username) = ''
                ) raw
            ),
            ranked AS (
                SELECT c.id,
                       CASE
                           WHEN row_number() OVER (PARTITION BY c.base_uname ORDER BY c.created_at, c.id) = 1
                                AND NOT EXISTS (SELECT 1 FROM users u2 WHERE lower(u2.username) = c.base_uname)
                           THEN c.base_uname
                           ELSE c.base_uname || '_' || substr(replace(c.id::text, '-', ''), 1, 4)
                       END AS final_uname
                FROM candidates c
            )
            UPDATE users u
            SET username = r.final_uname
            FROM ranked r
            WHERE u.id = r.id;

            ALTER TABLE users
                ALTER COLUMN username SET NOT NULL;

            CREATE UNIQUE INDEX IF NOT EXISTS ix_users_username_lower ON users (lower(username));
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
