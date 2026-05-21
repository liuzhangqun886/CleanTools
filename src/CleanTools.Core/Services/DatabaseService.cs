using System.Data.SQLite;
using CleanTools.SDK.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CleanTools.Core.Services;

/// <summary>
/// SQLite 数据库服务实现
/// </summary>
public class DatabaseService : IDatabaseService
{
    private readonly string _connectionString;
    private readonly ILogger<DatabaseService> _logger;
    private bool _initialized = false;

    public DatabaseService(string? databasePath = null, ILogger<DatabaseService>? logger = null)
    {
        _logger = logger ?? NullLogger<DatabaseService>.Instance;

        // 默认数据库路径：AppData/CleanTools/cleantools.db
        var dbPath = databasePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CleanTools",
            "cleantools.db");

        // 确保目录存在
        var directory = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _connectionString = $"Data Source={dbPath};Version=3;";
    }

    public async Task<bool> InitializeAsync()
    {
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            // 创建文件类型表
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS FileTypes (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        Extension TEXT NOT NULL,
                        Category TEXT NOT NULL,
                        RiskLevel INTEGER NOT NULL,
                        CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                    )";
                await command.ExecuteNonQueryAsync();
            }

            // 创建扫描历史表
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS ScanHistory (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ScanDate DATETIME NOT NULL,
                        ItemsFound INTEGER NOT NULL,
                        TotalSize INTEGER NOT NULL,
                        Duration INTEGER NOT NULL,
                        CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                    )";
                await command.ExecuteNonQueryAsync();
            }

            // 创建清理历史表
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS CleanHistory (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        CleanDate DATETIME NOT NULL,
                        ItemsCleaned INTEGER NOT NULL,
                        SizeFreed INTEGER NOT NULL,
                        Duration INTEGER NOT NULL,
                        CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                    )";
                await command.ExecuteNonQueryAsync();
            }

            // 初始化默认文件类型
            await InitializeDefaultFileTypesAsync(connection);

            _initialized = true;
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "数据库初始化失败");
            return false;
        }
    }

    public async Task<bool> IsReadyAsync()
    {
        if (!_initialized)
        {
            return await InitializeAsync();
        }

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<List<DatabaseFileTypeInfo>> GetFileTypesAsync()
    {
        var fileTypes = new List<DatabaseFileTypeInfo>();

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Name, Extension, Category, RiskLevel FROM FileTypes";

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                fileTypes.Add(new DatabaseFileTypeInfo
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Extension = reader.GetString(2),
                    Category = reader.GetString(3),
                    RiskLevel = reader.GetInt32(4)
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取文件类型失败");
        }

        return fileTypes;
    }

    public async Task<ScanHistoryInfo?> GetLatestScanAsync()
    {
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT Id, ScanDate, ItemsFound, TotalSize, Duration 
                FROM ScanHistory 
                ORDER BY ScanDate DESC 
                LIMIT 1";

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new ScanHistoryInfo
                {
                    Id = reader.GetInt32(0),
                    ScanDate = reader.GetDateTime(1),
                    ItemsFound = reader.GetInt32(2),
                    TotalSize = reader.GetInt64(3),
                    Duration = reader.GetInt32(4)
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取最新扫描历史失败");
        }

        return null;
    }

    public async Task SaveScanHistoryAsync(ScanHistoryInfo history)
    {
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO ScanHistory (ScanDate, ItemsFound, TotalSize, Duration)
                VALUES (@scanDate, @itemsFound, @totalSize, @duration)";

            command.Parameters.AddWithValue("@scanDate", history.ScanDate);
            command.Parameters.AddWithValue("@itemsFound", history.ItemsFound);
            command.Parameters.AddWithValue("@totalSize", history.TotalSize);
            command.Parameters.AddWithValue("@duration", history.Duration);

            await command.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存扫描历史失败");
        }
    }

    public async Task SaveCleanHistoryAsync(CleanHistoryInfo history)
    {
        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO CleanHistory (CleanDate, ItemsCleaned, SizeFreed, Duration)
                VALUES (@cleanDate, @itemsCleaned, @sizeFreed, @duration)";

            command.Parameters.AddWithValue("@cleanDate", history.CleanDate);
            command.Parameters.AddWithValue("@itemsCleaned", history.ItemsCleaned);
            command.Parameters.AddWithValue("@sizeFreed", history.SizeFreed);
            command.Parameters.AddWithValue("@duration", history.Duration);

            await command.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存清理历史失败");
        }
    }

    private async Task InitializeDefaultFileTypesAsync(SQLiteConnection connection)
    {
        try
        {
            // 检查是否已有数据
            using var checkCommand = connection.CreateCommand();
            checkCommand.CommandText = "SELECT COUNT(*) FROM FileTypes";
            var count = (long?)await checkCommand.ExecuteScalarAsync() ?? 0;

            if (count > 0)
                return;

            // 插入默认文件类型
            var defaultTypes = new[]
            {
                ("临时文件", "*.tmp", "系统", 1),
                ("日志文件", "*.log", "系统", 1),
                ("缓存文件", "*.cache", "系统", 1),
                ("回收站", "*.bin", "系统", 2),
                ("浏览器缓存", "*.cache", "浏览器", 1),
                ("浏览器历史", "*.history", "浏览器", 2),
                ("应用缓存", "*.tmp", "应用", 1),
            };

            foreach (var (name, ext, category, riskLevel) in defaultTypes)
            {
                using var insertCommand = connection.CreateCommand();
                insertCommand.CommandText = @"
                    INSERT INTO FileTypes (Name, Extension, Category, RiskLevel)
                    VALUES (@name, @ext, @category, @riskLevel)";

                insertCommand.Parameters.AddWithValue("@name", name);
                insertCommand.Parameters.AddWithValue("@ext", ext);
                insertCommand.Parameters.AddWithValue("@category", category);
                insertCommand.Parameters.AddWithValue("@riskLevel", riskLevel);

                await insertCommand.ExecuteNonQueryAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "初始化默认文件类型失败");
        }
    }
}
