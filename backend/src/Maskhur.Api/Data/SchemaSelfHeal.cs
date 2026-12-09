using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Data;

/// <summary>
/// Development safety net. When the Migrations folder was generated from an older version of the code, some text columns
/// stay at 256 characters and saves fail with "String or binary data would be truncated". This widens those columns and
/// adds columns that are new, then does nothing on later starts. It only runs when Database:AutoMigrate is on.
/// The proper fix for production is always: delete Migrations, add a new Initial migration, update the database.
/// </summary>
public static class SchemaSelfHeal
{
    // table, column, wanted SQL type, max bytes the column may already have before we leave it alone (-1 = max)
    private static readonly (string Table, string Column, string Type, int WantBytes)[] Widen =
    {
        ("LoyaltyCategories", "CodePrefixes", "NVARCHAR(4000)", 8000),
        ("LoyaltyCategories", "NameKeywords", "NVARCHAR(4000)", 8000),
        ("Offers", "ImageUrl", "NVARCHAR(2000)", 4000),
        ("Banners", "ImageUrl", "NVARCHAR(2000)", 4000),
        ("Banners", "LinkUrl", "NVARCHAR(2000)", 4000),
        ("Businesses", "LogoUrl", "NVARCHAR(2000)", 4000),
        ("AuditLogs", "OldValues", "NVARCHAR(MAX)", -1),
        ("AuditLogs", "NewValues", "NVARCHAR(MAX)", -1),
    };

    public static async Task RunAsync(AppDbContext db, ILogger logger)
    {
        try
        {
            foreach (var (table, column, type, want) in Widen)
            {
                var sql = $@"
DECLARE @len INT, @null BIT;
SELECT @len = c.max_length, @null = c.is_nullable FROM sys.columns c WHERE c.object_id = OBJECT_ID(N'dbo.{table}') AND c.name = N'{column}';
IF @len IS NOT NULL AND @len <> -1 AND ({(want == -1 ? "1 = 1" : $"@len < {want}")})
    BEGIN
        DECLARE @sql NVARCHAR(MAX) = N'ALTER TABLE dbo.{table} ALTER COLUMN {column} {type} ' + CASE WHEN @null = 1 THEN N'NULL' ELSE N'NOT NULL' END;
        EXEC(@sql);
    END";
                await db.Database.ExecuteSqlRawAsync(sql);
            }
            await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'dbo.PosTransactionLines') IS NOT NULL AND COL_LENGTH(N'dbo.PosTransactionLines', N'RefundedAt') IS NULL
    ALTER TABLE dbo.PosTransactionLines ADD RefundedAt DATETIME2 NULL;");
            await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'dbo.LoyaltyProducts') IS NOT NULL AND COL_LENGTH(N'dbo.LoyaltyProducts', N'SalePrice') IS NULL
    ALTER TABLE dbo.LoyaltyProducts ADD SalePrice DECIMAL(18,4) NULL;");
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Schema self-heal skipped. If saves fail with 'truncated', recreate the database (see START-HERE.md).");
        }
    }
}
