using System.Data.SQLite;
using CleanTools.SDK.Abstractions;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.History;

/// <summary>
/// 历史记录服务 - 管理扫描和清理历史
/// </summary>
public class HistoryService : IHistoryService
{
    private readonly string _connectionString;
    private readonly ILogger<HistoryService>? _logger;
    
    // 历史记录限制配置
    private const int MaxHistoryDays = 3;           // 最大保留天数
    private const int MaxScanRecords = 500;         // 最大扫描记录数
    private const int MaxCleanRecords = 500;        // 最大清理记录数
    private const int CleanupBatchSize = 100;       // 每次清理的批量大小

    public HistoryService(string databasePath, ILogger<HistoryService>? logger = null)
    {
        _connectionString = $"Data Source={databasePath};Version=3;";
        _logger = logger;
    }

    /// <summary>
    /// 保存扫描历史
    /// </summary>
    public async Task SaveScanHistoryAsync(ScanHistoryRecord record)
    {
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO ScanHistory (
                    ScanId, ScanDate, ScanDuration, TotalItemsFound, TotalSizeFound,
                    PluginCount, ScanType, ScanStatus, ErrorMessage, ResultJson, CreatedAt
                ) VALUES (
                    @scanId, @scanDate, @duration, @itemsFound, @sizeFound,
                    @pluginCount, @scanType, @status, @errorMessage, @resultJson, @createdAt
                )";

            command.Parameters.AddWithValue("@scanId", record.ScanId);
            command.Parameters.AddWithValue("@scanDate", record.ScanDate);
            command.Parameters.AddWithValue("@duration", record.DurationMs);
            command.Parameters.AddWithValue("@itemsFound", record.TotalItemsFound);
            command.Parameters.AddWithValue("@sizeFound", record.TotalSizeFound);
            command.Parameters.AddWithValue("@pluginCount", record.PluginCount);
            command.Parameters.AddWithValue("@scanType", record.ScanType ?? "Normal");
            command.Parameters.AddWithValue("@status", record.Status);
            command.Parameters.AddWithValue("@errorMessage", record.ErrorMessage ?? (object)DBNull.Value);
            // 使用 ResultJson 存储插件摘要
            command.Parameters.AddWithValue("@resultJson", record.PluginSummary ?? record.ResultJson ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@createdAt", DateTime.Now);

            await command.ExecuteNonQueryAsync();
            _logger?.LogInformation("扫描历史已保存: {ScanId}", record.ScanId);

            // 保存后执行清理
            await CleanupOldRecordsAsync();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "保存扫描历史失败");
        }
    }

    /// <summary>
    /// 保存清理历史
    /// </summary>
    public async Task SaveCleanHistoryAsync(CleanHistoryRecord record)
    {
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO CleanHistory (
                    CleanId, ScanId, CleanDate, CleanDuration, TotalItemsCleaned,
                    TotalSpaceFreed, TotalItemsFailed, PluginCount, CleanOptions,
                    CleanStatus, ErrorMessage, ResultJson, CreatedAt
                ) VALUES (
                    @cleanId, @scanId, @cleanDate, @duration, @itemsCleaned,
                    @spaceFreed, @itemsFailed, @pluginCount, @cleanOptions,
                    @status, @errorMessage, @resultJson, @createdAt
                )";

            command.Parameters.AddWithValue("@cleanId", record.CleanId);
            command.Parameters.AddWithValue("@scanId", record.ScanId ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@cleanDate", record.CleanDate);
            command.Parameters.AddWithValue("@duration", record.DurationMs);
            command.Parameters.AddWithValue("@itemsCleaned", record.TotalItemsCleaned);
            command.Parameters.AddWithValue("@spaceFreed", record.TotalSpaceFreed);
            command.Parameters.AddWithValue("@itemsFailed", record.TotalItemsFailed);
            command.Parameters.AddWithValue("@pluginCount", record.PluginCount);
            command.Parameters.AddWithValue("@cleanOptions", record.CleanOptions ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@status", record.Status);
            command.Parameters.AddWithValue("@errorMessage", record.ErrorMessage ?? (object)DBNull.Value);
            // 使用 ResultJson 存储插件摘要
            command.Parameters.AddWithValue("@resultJson", record.PluginSummary ?? record.ResultJson ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@createdAt", DateTime.Now);

            await command.ExecuteNonQueryAsync();
            _logger?.LogInformation("清理历史已保存: {CleanId}", record.CleanId);

            // 保存后执行清理
            await CleanupOldRecordsAsync();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "保存清理历史失败");
        }
    }


    /// <summary>
    /// 获取扫描历史列表
    /// </summary>
    public async Task<List<ScanHistoryRecord>> GetScanHistoryAsync(int limit = 50)
    {
        var records = new List<ScanHistoryRecord>();
        
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT Id, ScanId, ScanDate, ScanDuration, TotalItemsFound, TotalSizeFound,
                       PluginCount, ScanType, ScanStatus, ErrorMessage, ResultJson
                FROM ScanHistory 
                ORDER BY ScanDate DESC 
                LIMIT @limit";
            command.Parameters.AddWithValue("@limit", limit);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                records.Add(new ScanHistoryRecord
                {
                    Id = reader.GetInt32(0),
                    ScanId = reader.GetString(1),
                    ScanDate = reader.GetDateTime(2),
                    DurationMs = reader.GetInt32(3),
                    TotalItemsFound = reader.GetInt32(4),
                    TotalSizeFound = reader.GetInt64(5),
                    PluginCount = reader.GetInt32(6),
                    ScanType = reader.IsDBNull(7) ? null : reader.GetString(7),
                    Status = reader.GetString(8),
                    ErrorMessage = reader.IsDBNull(9) ? null : reader.GetString(9),
                    PluginSummary = reader.IsDBNull(10) ? null : reader.GetString(10)
                });
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "获取扫描历史失败");
        }

        return records;
    }

    /// <summary>
    /// 获取清理历史列表
    /// </summary>
    public async Task<List<CleanHistoryRecord>> GetCleanHistoryAsync(int limit = 50)
    {
        var records = new List<CleanHistoryRecord>();
        
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT Id, CleanId, ScanId, CleanDate, CleanDuration, TotalItemsCleaned,
                       TotalSpaceFreed, TotalItemsFailed, PluginCount, CleanStatus, ErrorMessage, ResultJson
                FROM CleanHistory 
                ORDER BY CleanDate DESC 
                LIMIT @limit";
            command.Parameters.AddWithValue("@limit", limit);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                records.Add(new CleanHistoryRecord
                {
                    Id = reader.GetInt32(0),
                    CleanId = reader.GetString(1),
                    ScanId = reader.IsDBNull(2) ? null : reader.GetString(2),
                    CleanDate = reader.GetDateTime(3),
                    DurationMs = reader.GetInt32(4),
                    TotalItemsCleaned = reader.GetInt32(5),
                    TotalSpaceFreed = reader.GetInt64(6),
                    TotalItemsFailed = reader.GetInt32(7),
                    PluginCount = reader.GetInt32(8),
                    Status = reader.GetString(9),
                    ErrorMessage = reader.IsDBNull(10) ? null : reader.GetString(10),
                    PluginSummary = reader.IsDBNull(11) ? null : reader.GetString(11)
                });
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "获取清理历史失败");
        }

        return records;
    }

    /// <summary>
    /// 获取历史统计信息
    /// </summary>
    public async Task<HistoryStatistics> GetStatisticsAsync()
    {
        var stats = new HistoryStatistics();
        
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            // 扫描统计
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    SELECT COUNT(*), COALESCE(SUM(TotalItemsFound), 0), COALESCE(SUM(TotalSizeFound), 0)
                    FROM ScanHistory";
                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    stats.TotalScans = reader.GetInt32(0);
                    stats.TotalItemsScanned = reader.GetInt64(1);
                    stats.TotalSizeScanned = reader.GetInt64(2);
                }
            }

            // 清理统计
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    SELECT COUNT(*), COALESCE(SUM(TotalItemsCleaned), 0), COALESCE(SUM(TotalSpaceFreed), 0)
                    FROM CleanHistory";
                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    stats.TotalCleans = reader.GetInt32(0);
                    stats.TotalItemsCleaned = reader.GetInt64(1);
                    stats.TotalSpaceFreed = reader.GetInt64(2);
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "获取历史统计失败");
        }

        return stats;
    }

    /// <summary>
    /// 清理过期和超量的历史记录
    /// </summary>
    public async Task CleanupOldRecordsAsync()
    {
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            var cutoffDate = DateTime.Now.AddDays(-MaxHistoryDays);
            var deletedCount = 0;

            // 1. 删除超过3天的扫描记录
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM ScanHistory WHERE ScanDate < @cutoffDate";
                command.Parameters.AddWithValue("@cutoffDate", cutoffDate);
                deletedCount += await command.ExecuteNonQueryAsync();
            }

            // 2. 删除超过3天的清理记录
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM CleanHistory WHERE CleanDate < @cutoffDate";
                command.Parameters.AddWithValue("@cutoffDate", cutoffDate);
                deletedCount += await command.ExecuteNonQueryAsync();
            }

            // 3. 如果扫描记录超过500条，删除最旧的
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    DELETE FROM ScanHistory WHERE Id IN (
                        SELECT Id FROM ScanHistory 
                        ORDER BY ScanDate DESC 
                        LIMIT -1 OFFSET @maxRecords
                    )";
                command.Parameters.AddWithValue("@maxRecords", MaxScanRecords);
                deletedCount += await command.ExecuteNonQueryAsync();
            }

            // 4. 如果清理记录超过500条，删除最旧的
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    DELETE FROM CleanHistory WHERE Id IN (
                        SELECT Id FROM CleanHistory 
                        ORDER BY CleanDate DESC 
                        LIMIT -1 OFFSET @maxRecords
                    )";
                command.Parameters.AddWithValue("@maxRecords", MaxCleanRecords);
                deletedCount += await command.ExecuteNonQueryAsync();
            }

            if (deletedCount > 0)
            {
                _logger?.LogInformation("历史记录清理完成，删除了 {Count} 条记录", deletedCount);
                
                // 执行 VACUUM 压缩数据库（仅当删除较多记录时）
                if (deletedCount > CleanupBatchSize)
                {
                    using var vacuumCommand = connection.CreateCommand();
                    vacuumCommand.CommandText = "VACUUM";
                    await vacuumCommand.ExecuteNonQueryAsync();
                    _logger?.LogInformation("数据库已压缩");
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "清理历史记录失败");
        }
    }

    /// <summary>
    /// 手动清空所有历史记录
    /// </summary>
    public async Task ClearAllHistoryAsync()
    {
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM ScanHistory";
                await command.ExecuteNonQueryAsync();
            }

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM CleanHistory";
                await command.ExecuteNonQueryAsync();
            }

            // 压缩数据库
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "VACUUM";
                await command.ExecuteNonQueryAsync();
            }

            _logger?.LogInformation("所有历史记录已清空");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "清空历史记录失败");
        }
    }
}
