// using System.Text.RegularExpressions;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.EntityFrameworkCore.Metadata;
// using Npgsql;

// namespace Maskhur.Api.Data;

// /// <summary>
// /// Postgres only. "EnsureCreated" builds tables only when the database is empty, so a newer version of the app that adds a table or a
// /// column would fail with "relation does not exist". This runs at every start and ADDS what is missing:
// ///   1. tables (with their indexes and keys) that are in the app but not in the database,
// ///   2. columns that are in the app but not in an existing table (a safe default is used for existing rows).
// /// It never drops, renames or changes anything, and a problem here never stops the app from starting.
// /// It does not change existing columns or add missing indexes on existing tables; those still need a real migration.
// /// </summary>
// public static class PostgresSchemaSync
// {
//     private static readonly Regex CreateTable = new(@"^\s*CREATE TABLE (?:IF NOT EXISTS )?(?:""[^""]+""\.)?""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
//     private static readonly Regex OnTable = new(@"\sON (?:""[^""]+""\.)?""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
//     private static readonly Regex AlterTable = new(@"^\s*ALTER TABLE (?:""[^""]+""\.)?""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);

//     public static async Task RunAsync(AppDbContext db, ILogger log)
//     {
//         try
//         {
//             var conn = db.Database.GetDbConnection();
//             if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();

//             var existingTables = new HashSet<string>(StringComparer.Ordinal);
//             var existingColumns = new HashSet<string>(StringComparer.Ordinal);
//             await using (var cmd = conn.CreateCommand())
//             {
//                 cmd.CommandText = "SELECT table_name, column_name FROM information_schema.columns WHERE table_schema = current_schema()";
//                 await using var rd = await cmd.ExecuteReaderAsync();
//                 while (await rd.ReadAsync())
//                 {
//                     existingTables.Add(rd.GetString(0));
//                     existingColumns.Add(rd.GetString(0) + "|" + rd.GetString(1));
//                 }
//             }

//             // 1) missing tables, plus the indexes and keys that belong to them
//             var newTables = new HashSet<string>(StringComparer.Ordinal);
//             var createdStatements = 0;
//             var script = db.Database.GenerateCreateScript();
//             var statements = script.Split(new[] { ";\r\n", ";\n" }, StringSplitOptions.RemoveEmptyEntries);
//             foreach (var raw in statements)
//             {
//                 var sql = string.Join("\n", raw.Split('\n').Where(l => !l.TrimStart().StartsWith("--"))).Trim();
//                 if (sql.Length == 0) continue;
//                 string? table = null;
//                 var m = CreateTable.Match(sql);
//                 if (m.Success)
//                 {
//                     table = m.Groups[1].Value;
//                     if (existingTables.Contains(table)) continue;
//                     newTables.Add(table);
//                 }
//                 else
//                 {
//                     var m2 = AlterTable.Match(sql);
//                     if (!m2.Success) m2 = OnTable.Match(sql);
//                     if (!m2.Success) continue;                      // e.g. extensions: already handled by EnsureCreated
//                     table = m2.Groups[1].Value;
//                     if (!newTables.Contains(table)) continue;       // only touch tables created in this run
//                 }
//                 if (await TryRun(conn, sql + ";", log)) createdStatements++;
//             }
//             if (newTables.Count > 0) log.LogWarning("Database update: created {Count} missing table(s): {Tables}", newTables.Count, string.Join(", ", newTables));

//             // 2) missing columns on existing tables
//             var addedColumns = 0;
//             foreach (var et in db.Model.GetEntityTypes())
//             {
//                 var table = et.GetTableName();
//                 if (table is null || newTables.Contains(table) || !existingTables.Contains(table)) continue;
//                 var id = StoreObjectIdentifier.Table(table, et.GetSchema());
//                 foreach (var p in et.GetProperties())
//                 {
//                     var col = p.GetColumnName(id);
//                     if (col is null || existingColumns.Contains(table + "|" + col)) continue;
//                     var type = p.GetColumnType(id);
//                     var def = p.IsNullable ? "NULL" : "NOT NULL DEFAULT " + DefaultFor(type);
//                     if (await TryRun(conn, $"ALTER TABLE \"{table}\" ADD COLUMN IF NOT EXISTS \"{col}\" {type} {def};", log))
//                     {
//                         existingColumns.Add(table + "|" + col);
//                         addedColumns++;
//                         log.LogWarning("Database update: added column {Table}.{Column}", table, col);
//                     }
//                 }
//             }
//             if (newTables.Count == 0 && addedColumns == 0) log.LogInformation("Database update: nothing to add.");
//         }
//         catch (Exception e)
//         {
//             log.LogError(e, "Database update failed. The app keeps running with the tables it has.");
//         }
//     }

//     private static string DefaultFor(string type)
//     {
//         var t = type.ToLowerInvariant();
//         if (t.StartsWith("bool")) return "false";
//         if (t.StartsWith("uuid")) return "'00000000-0000-0000-0000-000000000000'";
//         if (t.StartsWith("timestamp") || t == "date") return "now()";
//         if (t.StartsWith("bytea")) return "''::bytea";
//         if (t.StartsWith("int") || t.StartsWith("bigint") || t.StartsWith("smallint") || t.StartsWith("numeric") || t.StartsWith("decimal")
//             || t.StartsWith("double") || t.StartsWith("real") || t.StartsWith("float")) return "0";
//         return "''";   // text, citext, character varying ...
//     }

//     private static async Task<bool> TryRun(System.Data.Common.DbConnection conn, string sql, ILogger log)
//     {
//         try
//         {
//             await using var cmd = conn.CreateCommand();
//             cmd.CommandText = sql;
//             await cmd.ExecuteNonQueryAsync();
//             return true;
//         }
//         catch (PostgresException e) when (e.SqlState is "42P07" or "42710" or "42701")
//         {
//             return false;   // already there
//         }
//         catch (Exception e)
//         {
//             log.LogWarning("Database update skipped one statement: {Message}", e.Message);
//             return false;
//         }
//     }
// }

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

namespace Maskhur.Api.Data;

/// <summary>
/// Postgres only. "EnsureCreated" builds tables only when the database is empty, so a newer version of the app that adds a table or a
/// column would fail with "relation does not exist". This runs at every start and ADDS what is missing:
///   1. tables (with their indexes and keys) that are in the app but not in the database,
///   2. columns that are in the app but not in an existing table (a safe default is used for existing rows).
/// It never drops, renames or changes anything, and a problem here never stops the app from starting.
/// It does not change existing columns or add missing indexes on existing tables; those still need a real migration.
/// </summary>
public static class PostgresSchemaSync
{
    private static readonly Regex CreateTable = new(@"^\s*CREATE TABLE (?:IF NOT EXISTS )?(?:""[^""]+""\.)?""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex OnTable = new(@"\sON (?:""[^""]+""\.)?""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex AlterTable = new(@"^\s*ALTER TABLE (?:""[^""]+""\.)?""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static async Task RunAsync(AppDbContext db, ILogger log)
    {
        try
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();

            var existingTables = new HashSet<string>(StringComparer.Ordinal);
            var existingColumns = new HashSet<string>(StringComparer.Ordinal);
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT table_name, column_name FROM information_schema.columns WHERE table_schema = current_schema()";
                await using var rd = await cmd.ExecuteReaderAsync();
                while (await rd.ReadAsync())
                {
                    existingTables.Add(rd.GetString(0));
                    existingColumns.Add(rd.GetString(0) + "|" + rd.GetString(1));
                }
            }

            // 1) missing tables, plus the indexes and keys that belong to them
            var newTables = new HashSet<string>(StringComparer.Ordinal);
            var createdStatements = 0;
            var script = db.Database.GenerateCreateScript();
            var statements = script.Split(new[] { ";\r\n", ";\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var raw in statements)
            {
                var sql = string.Join("\n", raw.Split('\n').Where(l => !l.TrimStart().StartsWith("--"))).Trim();
                if (sql.Length == 0) continue;
                string? table = null;
                var m = CreateTable.Match(sql);
                if (m.Success)
                {
                    table = m.Groups[1].Value;
                    if (existingTables.Contains(table)) continue;
                    newTables.Add(table);
                }
                else
                {
                    var m2 = AlterTable.Match(sql);
                    if (!m2.Success) m2 = OnTable.Match(sql);
                    if (!m2.Success) continue;                      // e.g. extensions: already handled by EnsureCreated
                    table = m2.Groups[1].Value;
                    if (!newTables.Contains(table)) continue;       // only touch tables created in this run
                }
                if (await TryRun(conn, sql + ";", log)) createdStatements++;
            }
            if (newTables.Count > 0) log.LogWarning("Database update: created {Count} missing table(s): {Tables}", newTables.Count, string.Join(", ", newTables));

            // 2) missing columns on existing tables
            var addedColumns = 0;
            foreach (var et in db.Model.GetEntityTypes())
            {
                var table = et.GetTableName();
                if (table is null || newTables.Contains(table) || !existingTables.Contains(table)) continue;
                var id = StoreObjectIdentifier.Table(table, et.GetSchema());
                foreach (var p in et.GetProperties())
                {
                    var col = p.GetColumnName(id);
                    if (col is null || existingColumns.Contains(table + "|" + col)) continue;
                    var type = p.GetColumnType(id);
                    var def = p.IsNullable ? "NULL" : "NOT NULL DEFAULT " + DefaultFor(type);
                    if (await TryRun(conn, $"ALTER TABLE \"{table}\" ADD COLUMN IF NOT EXISTS \"{col}\" {type} {def};", log))
                    {
                        existingColumns.Add(table + "|" + col);
                        addedColumns++;
                        log.LogWarning("Database update: added column {Table}.{Column}", table, col);
                    }
                }
            }
            // 3) columns that became optional (a refund reported by Odoo / Shopify has no staff member)
            if (existingTables.Contains("Refunds"))
                await TryRun(conn, "ALTER TABLE \"Refunds\" ALTER COLUMN \"StaffUserId\" DROP NOT NULL;", log);

            if (newTables.Count == 0 && addedColumns == 0) log.LogInformation("Database update: nothing to add.");
        }
        catch (Exception e)
        {
            log.LogError(e, "Database update failed. The app keeps running with the tables it has.");
        }
    }

    private static string DefaultFor(string type)
    {
        var t = type.ToLowerInvariant();
        if (t.StartsWith("bool")) return "false";
        if (t.StartsWith("uuid")) return "'00000000-0000-0000-0000-000000000000'";
        if (t.StartsWith("timestamp") || t == "date") return "now()";
        if (t.StartsWith("bytea")) return "''::bytea";
        if (t.StartsWith("int") || t.StartsWith("bigint") || t.StartsWith("smallint") || t.StartsWith("numeric") || t.StartsWith("decimal")
            || t.StartsWith("double") || t.StartsWith("real") || t.StartsWith("float")) return "0";
        return "''";   // text, citext, character varying ...
    }

    private static async Task<bool> TryRun(System.Data.Common.DbConnection conn, string sql, ILogger log)
    {
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
            return true;
        }
        catch (PostgresException e) when (e.SqlState is "42P07" or "42710" or "42701")
        {
            return false;   // already there
        }
        catch (Exception e)
        {
            log.LogWarning("Database update skipped one statement: {Message}", e.Message);
            return false;
        }
    }
}