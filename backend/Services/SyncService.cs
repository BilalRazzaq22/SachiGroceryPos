using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Models;

namespace POSModern.Api.Services;

public record SyncStatusDto(bool ServerConfigured, bool Online, SyncLog? LastSync);
public record SyncResultDto(bool Success, int RecordsPushed, string Message, Dictionary<string, int> Tables);

/// <summary>
/// The app always runs against the local database (LocalDB) so it works offline.
/// Sync pushes a full snapshot of the local data up to the central server database
/// on demand. Tables are cleared and re-inserted (identity preserved) so the server
/// mirrors local — a straightforward "dump to server".
/// </summary>
public class SyncService
{
    private readonly PosDbContext _local;
    private readonly IConfiguration _config;
    private readonly ILogger<SyncService> _logger;

    // Parents first so foreign keys are satisfied as rows are upserted.
    private static readonly string[] SyncOrder =
    {
        "Users", "Customers", "Suppliers", "StockItems",
        "Orders", "OrderItems", "PurchaseOrders", "PurchaseOrderItems",
        "CashBookEntries", "CashBook2Entries", "Notifications",
    };

    public SyncService(PosDbContext local, IConfiguration config, ILogger<SyncService> logger)
    {
        _local = local;
        _config = config;
        _logger = logger;
    }

    private string? ServerCs => _config.GetConnectionString("ServerDb");
    private string LocalCs => _config.GetConnectionString("LocalDb")!;

    public bool ServerConfigured => !string.IsNullOrWhiteSpace(ServerCs);

    public async Task<SyncStatusDto> GetStatusAsync()
    {
        var last = await _local.SyncLogs.OrderByDescending(s => s.Id).FirstOrDefaultAsync();
        return new SyncStatusDto(ServerConfigured, await IsOnlineAsync(), last);
    }

    /// <summary>Quick reachability probe of the server DB (short timeout).</summary>
    public async Task<bool> IsOnlineAsync()
    {
        if (!ServerConfigured) return false;
        try
        {
            // Probe the server itself (master), not the target DB — it may not exist until the first sync.
            var builder = new SqlConnectionStringBuilder(ServerCs) { ConnectTimeout = 3, InitialCatalog = "master" };
            await using var conn = new SqlConnection(builder.ConnectionString);
            await conn.OpenAsync();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Server DB not reachable.");
            return false;
        }
    }

    public async Task<SyncResultDto> PushAsync()
    {
        if (!ServerConfigured)
            return new SyncResultDto(false, 0, "No server database configured (set ConnectionStrings:ServerDb).", new());

        var tables = new Dictionary<string, int>();
        try
        {
            // 1. Ensure the server schema exists (create DB + tables if missing).
            var opts = new DbContextOptionsBuilder<PosDbContext>().UseSqlServer(ServerCs).Options;
            await using (var serverCtx = new PosDbContext(opts))
                await serverCtx.Database.MigrateAsync();

            // 2. Upsert data inside a single server transaction: for every table,
            //    bulk-load local rows into a temp table, then MERGE into the target —
            //    inserting rows the server doesn't have and updating ones it does.
            //    Nothing is deleted, so server-only data is preserved.
            await using var server = new SqlConnection(ServerCs);
            await server.OpenAsync();
            await using var local = new SqlConnection(LocalCs);
            await local.OpenAsync();
            await using var tx = (SqlTransaction)await server.BeginTransactionAsync();
            try
            {
                var total = 0;
                foreach (var table in SyncOrder)
                {
                    var dt = new DataTable();
                    await using (var sel = new SqlCommand($"SELECT * FROM [{table}]", local))
                    await using (var reader = await sel.ExecuteReaderAsync())
                        dt.Load(reader);

                    tables[table] = dt.Rows.Count;
                    if (dt.Rows.Count == 0) continue;

                    // Staging temp table (same schema, lives on this connection).
                    await ExecAsync(server, tx, $"SELECT TOP 0 * INTO #sync_tmp FROM [{table}]");

                    using (var bulk = new SqlBulkCopy(server,
                        SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.KeepNulls, tx)
                    { DestinationTableName = "#sync_tmp", BulkCopyTimeout = 120 })
                    {
                        foreach (DataColumn col in dt.Columns)
                            bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);
                        await bulk.WriteToServerAsync(dt);
                    }

                    await ExecAsync(server, tx, BuildMergeSql(table, dt));
                    total += dt.Rows.Count;
                }

                await tx.CommitAsync();
                await LogAsync(true, total, "Sync completed successfully.");
                return new SyncResultDto(true, total, $"Synced {total} records to the server (new inserted, existing updated).", tables);
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Sync failed.");
            await LogAsync(false, 0, ex.Message);
            return new SyncResultDto(false, 0, $"Sync failed: {ex.Message}", tables);
        }
    }

    private static async Task ExecAsync(SqlConnection conn, SqlTransaction tx, string sql)
    {
        await using var cmd = new SqlCommand(sql, conn, tx) { CommandTimeout = 120 };
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// MERGE that upserts every staged row into the target by primary key Id:
    /// update when the server already has it, insert when it doesn't. Identity is
    /// preserved so foreign keys stay valid across databases.
    /// </summary>
    private static string BuildMergeSql(string table, DataTable dt)
    {
        var cols = dt.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList();
        var nonKey = cols.Where(c => !c.Equals("Id", StringComparison.OrdinalIgnoreCase)).ToList();
        var setClause = string.Join(", ", nonKey.Select(c => $"tgt.[{c}] = src.[{c}]"));
        var insertCols = string.Join(", ", cols.Select(c => $"[{c}]"));
        var insertVals = string.Join(", ", cols.Select(c => $"src.[{c}]"));

        var update = nonKey.Count > 0 ? $"WHEN MATCHED THEN UPDATE SET {setClause}\n" : "";
        return $@"
SET IDENTITY_INSERT [{table}] ON;
MERGE [{table}] AS tgt
USING #sync_tmp AS src ON tgt.[Id] = src.[Id]
{update}WHEN NOT MATCHED BY TARGET THEN INSERT ({insertCols}) VALUES ({insertVals});
SET IDENTITY_INSERT [{table}] OFF;
DROP TABLE #sync_tmp;";
    }

    private async Task LogAsync(bool success, int records, string message)
    {
        _local.SyncLogs.Add(new SyncLog
        {
            SyncedAt = DateTime.UtcNow,
            Success = success,
            RecordsPushed = records,
            Message = message.Length > 1000 ? message[..1000] : message,
        });
        await _local.SaveChangesAsync();
    }
}
