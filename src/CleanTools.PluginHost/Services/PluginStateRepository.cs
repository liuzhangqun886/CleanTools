using System.Data.SQLite;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost.Services;

/// <summary>
/// 插件状态仓储实现
/// </summary>
public class PluginStateRepository : IPluginStateRepository
{
    private readonly ILogger<PluginStateRepository> _logger;
    private readonly string _connectionString;
    private bool _initialized;

    public PluginStateRepository(ILogger<PluginStateRepository> logger, string? databasePath = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // 默认数据库路径
        var dbPath = databasePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CleanTools",
            "cleantools.db");

        _connectionString = $"Data Source={dbPath};Version=3;";
    }

    /// <summary>
    /// 初始化数据库表
    /// </summary>
    public async Task InitializeAsync()
    {
        if (_initialized) return;

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS PluginStates (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    PluginId TEXT NOT NULL UNIQUE,
                    Enabled INTEGER NOT NULL DEFAULT 1,
                    LastStateChange TEXT,
                    CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    UpdatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                );
                CREATE INDEX IF NOT EXISTS idx_plugin_states_plugin_id ON PluginStates(PluginId);
            ";
            await command.ExecuteNonQueryAsync();

            _initialized = true;
            _logger.LogInformation("PluginStates 表初始化完成");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "初始化 PluginStates 表失败");
            throw;
        }
    }

    /// <summary>
    /// 获取插件启用状态
    /// </summary>
    public async Task<bool?> GetPluginEnabledAsync(string pluginId)
    {
        await EnsureInitializedAsync();

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Enabled FROM PluginStates WHERE PluginId = @PluginId";
            command.Parameters.AddWithValue("@PluginId", pluginId);

            var result = await command.ExecuteScalarAsync();
            if (result == null || result == DBNull.Value)
            {
                return null; // 没有记录
            }

            return Convert.ToInt32(result) == 1;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取插件状态失败: {PluginId}", pluginId);
            return null;
        }
    }

    /// <summary>
    /// 保存插件启用状态
    /// </summary>
    public async Task SavePluginEnabledAsync(string pluginId, bool enabled)
    {
        await EnsureInitializedAsync();

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO PluginStates (PluginId, Enabled, LastStateChange, UpdatedAt)
                VALUES (@PluginId, @Enabled, @LastStateChange, @UpdatedAt)
                ON CONFLICT(PluginId) DO UPDATE SET
                    Enabled = @Enabled,
                    LastStateChange = @LastStateChange,
                    UpdatedAt = @UpdatedAt
            ";
            command.Parameters.AddWithValue("@PluginId", pluginId);
            command.Parameters.AddWithValue("@Enabled", enabled ? 1 : 0);
            command.Parameters.AddWithValue("@LastStateChange", DateTime.Now.ToString("o"));
            command.Parameters.AddWithValue("@UpdatedAt", DateTime.Now.ToString("o"));

            await command.ExecuteNonQueryAsync();
            _logger.LogDebug("保存插件状态: {PluginId} = {Enabled}", pluginId, enabled);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存插件状态失败: {PluginId}", pluginId);
            throw;
        }
    }

    /// <summary>
    /// 获取所有插件状态
    /// </summary>
    public async Task<Dictionary<string, bool>> GetAllPluginStatesAsync()
    {
        await EnsureInitializedAsync();

        var states = new Dictionary<string, bool>();

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = "SELECT PluginId, Enabled FROM PluginStates";

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var pluginId = reader.GetString(0);
                var enabled = reader.GetInt32(1) == 1;
                states[pluginId] = enabled;
            }

            _logger.LogDebug("加载 {Count} 个插件状态", states.Count);
            return states;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取所有插件状态失败");
            return states;
        }
    }

    /// <summary>
    /// 删除插件状态
    /// </summary>
    public async Task DeletePluginStateAsync(string pluginId)
    {
        await EnsureInitializedAsync();

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM PluginStates WHERE PluginId = @PluginId";
            command.Parameters.AddWithValue("@PluginId", pluginId);

            await command.ExecuteNonQueryAsync();
            _logger.LogDebug("删除插件状态: {PluginId}", pluginId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "删除插件状态失败: {PluginId}", pluginId);
            throw;
        }
    }

    /// <summary>
    /// 确保已初始化
    /// </summary>
    private async Task EnsureInitializedAsync()
    {
        if (!_initialized)
        {
            await InitializeAsync();
        }
    }
}
