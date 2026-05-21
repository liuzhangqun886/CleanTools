using CleanTools.Core.Helpers;
using CleanTools.SDK.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CleanTools.Core.Services.Config;

/// <summary>
/// 插件配置服务实现
/// </summary>
public class PluginConfigService : IPluginConfigService
{
    private readonly string _connectionString;
    private readonly ILogger<PluginConfigService> _logger;

    public PluginConfigService(ILogger<PluginConfigService> logger)
    {
        _logger = logger;
        _connectionString = DatabasePathHelper.GetMicrosoftSqliteConnectionString();
        _logger.LogInformation("插件配置服务初始化，数据库路径: {DbPath}", DatabasePathHelper.GetFileTypesDatabasePath());
    }

    public async Task<T?> GetConfigAsync<T>(string pluginId, string key, T? defaultValue = default)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT ConfigValue, DataType FROM PluginConfigs WHERE PluginId = @PluginId AND ConfigKey = @Key";
            command.Parameters.AddWithValue("@PluginId", pluginId);
            command.Parameters.AddWithValue("@Key", key);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var value = reader.GetString(0);
                var dataType = reader.GetString(1);

                return DeserializeValue<T>(value, dataType);
            }

            return defaultValue;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取插件配置失败: PluginId={PluginId}, Key={Key}", pluginId, key);
            return defaultValue;
        }
    }

    public async Task<Dictionary<string, object>> GetAllConfigsAsync(string pluginId)
    {
        var configs = new Dictionary<string, object>();

        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT ConfigKey, ConfigValue, DataType FROM PluginConfigs WHERE PluginId = @PluginId";
            command.Parameters.AddWithValue("@PluginId", pluginId);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var key = reader.GetString(0);
                var value = reader.GetString(1);
                var dataType = reader.GetString(2);

                var deserializedValue = DeserializeValue<object>(value, dataType);
                if (deserializedValue != null)
                {
                    configs[key] = deserializedValue;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取插件所有配置失败: PluginId={PluginId}", pluginId);
        }

        return configs;
    }

    public async Task SaveConfigAsync<T>(string pluginId, string key, T value, string? description = null)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var (serializedValue, dataType) = SerializeValue(value);

            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO PluginConfigs (PluginId, ConfigKey, ConfigValue, DataType, Description, CreatedAt, UpdatedAt)
                VALUES (@PluginId, @Key, @Value, @DataType, @Description, datetime('now'), datetime('now'))
                ON CONFLICT(PluginId, ConfigKey) 
                DO UPDATE SET ConfigValue = @Value, DataType = @DataType, Description = @Description, UpdatedAt = datetime('now')";

            command.Parameters.AddWithValue("@PluginId", pluginId);
            command.Parameters.AddWithValue("@Key", key);
            command.Parameters.AddWithValue("@Value", serializedValue);
            command.Parameters.AddWithValue("@DataType", dataType);
            command.Parameters.AddWithValue("@Description", description ?? (object)DBNull.Value);

            await command.ExecuteNonQueryAsync();
            _logger.LogInformation("保存插件配置成功: {PluginId}.{Key} = {Value}", pluginId, key, value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存插件配置失败: PluginId={PluginId}, Key={Key}", pluginId, key);
            throw;
        }
    }

    public async Task SaveConfigsAsync(string pluginId, Dictionary<string, object> configs)
    {
        foreach (var config in configs)
        {
            await SaveConfigAsync(pluginId, config.Key, config.Value);
        }
    }

    public async Task DeleteConfigAsync(string pluginId, string key)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM PluginConfigs WHERE PluginId = @PluginId AND ConfigKey = @Key";
            command.Parameters.AddWithValue("@PluginId", pluginId);
            command.Parameters.AddWithValue("@Key", key);

            await command.ExecuteNonQueryAsync();
            _logger.LogInformation("删除插件配置成功: {PluginId}.{Key}", pluginId, key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "删除插件配置失败: PluginId={PluginId}, Key={Key}", pluginId, key);
            throw;
        }
    }

    public async Task ClearConfigsAsync(string pluginId)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM PluginConfigs WHERE PluginId = @PluginId";
            command.Parameters.AddWithValue("@PluginId", pluginId);

            var count = await command.ExecuteNonQueryAsync();
            _logger.LogInformation("清空插件配置成功: {PluginId}, 删除{Count}条", pluginId, count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清空插件配置失败: PluginId={PluginId}", pluginId);
            throw;
        }
    }

    public async Task<bool> GetPluginEnabledAsync(string pluginId)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT IsEnabled FROM PluginStates WHERE PluginId = @PluginId";
            command.Parameters.AddWithValue("@PluginId", pluginId);

            var result = await command.ExecuteScalarAsync();
            
            // 如果数据库中没有记录，返回默认启用状态
            if (result == null || result == DBNull.Value)
            {
                return true; // 默认启用
            }
            
            return Convert.ToInt32(result) == 1;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取插件启用状态失败: PluginId={PluginId}", pluginId);
            return true; // 默认启用
        }
    }

    public async Task SetPluginEnabledAsync(string pluginId, bool enabled)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO PluginStates (PluginId, IsEnabled, CreatedAt, UpdatedAt)
                VALUES (@PluginId, @IsEnabled, datetime('now'), datetime('now'))
                ON CONFLICT(PluginId) 
                DO UPDATE SET IsEnabled = @IsEnabled, UpdatedAt = datetime('now')";

            command.Parameters.AddWithValue("@PluginId", pluginId);
            command.Parameters.AddWithValue("@IsEnabled", enabled ? 1 : 0);

            await command.ExecuteNonQueryAsync();
            _logger.LogInformation("设置插件启用状态成功: {PluginId} = {Enabled}", pluginId, enabled);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "设置插件启用状态失败: PluginId={PluginId}", pluginId);
            throw;
        }
    }

    public async Task<ScanMode?> GetPluginScanModeAsync(string pluginId)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT ScanMode FROM PluginStates WHERE PluginId = @PluginId";
            command.Parameters.AddWithValue("@PluginId", pluginId);

            var result = await command.ExecuteScalarAsync();
            if (result != null && !string.IsNullOrEmpty(result.ToString()))
            {
                return Enum.Parse<ScanMode>(result.ToString()!);
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取插件扫描模式失败: PluginId={PluginId}", pluginId);
            return null;
        }
    }

    public async Task SetPluginScanModeAsync(string pluginId, ScanMode scanMode)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO PluginStates (PluginId, IsEnabled, ScanMode, CreatedAt, UpdatedAt)
                VALUES (@PluginId, 1, @ScanMode, datetime('now'), datetime('now'))
                ON CONFLICT(PluginId) 
                DO UPDATE SET ScanMode = @ScanMode, UpdatedAt = datetime('now')";

            command.Parameters.AddWithValue("@PluginId", pluginId);
            command.Parameters.AddWithValue("@ScanMode", scanMode.ToString());

            await command.ExecuteNonQueryAsync();
            _logger.LogInformation("设置插件扫描模式成功: {PluginId} = {ScanMode}", pluginId, scanMode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "设置插件扫描模式失败: PluginId={PluginId}", pluginId);
            throw;
        }
    }

    public async Task UpdatePluginUsageAsync(string pluginId)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO PluginStates (PluginId, IsEnabled, UsageCount, LastUsedAt, CreatedAt, UpdatedAt)
                VALUES (@PluginId, 1, 1, datetime('now'), datetime('now'), datetime('now'))
                ON CONFLICT(PluginId) 
                DO UPDATE SET UsageCount = UsageCount + 1, LastUsedAt = datetime('now'), UpdatedAt = datetime('now')";

            command.Parameters.AddWithValue("@PluginId", pluginId);

            await command.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "更新插件使用统计失败: PluginId={PluginId}", pluginId);
        }
    }

    public async Task<int> GetPluginUsageCountAsync(string pluginId)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT UsageCount FROM PluginStates WHERE PluginId = @PluginId";
            command.Parameters.AddWithValue("@PluginId", pluginId);

            var result = await command.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取插件使用次数失败: PluginId={PluginId}", pluginId);
            return 0;
        }
    }

    private (string value, string dataType) SerializeValue<T>(T value)
    {
        if (value == null)
            return (string.Empty, "String");

        var type = typeof(T);

        if (type == typeof(string))
            return (value.ToString()!, "String");

        if (type == typeof(int) || type == typeof(long))
            return (value.ToString()!, "Int");

        if (type == typeof(bool))
            return (value.ToString()!, "Bool");

        // 复杂对象序列化为JSON
        return (JsonSerializer.Serialize(value), "Json");
    }

    private T? DeserializeValue<T>(string value, string dataType)
    {
        if (string.IsNullOrEmpty(value))
            return default;

        try
        {
            return dataType switch
            {
                "String" => (T)(object)value,
                "Int" => (T)(object)int.Parse(value),
                "Bool" => (T)(object)bool.Parse(value),
                "Json" => JsonSerializer.Deserialize<T>(value),
                _ => default
            };
        }
        catch
        {
            return default;
        }
    }
    
    public async Task SaveCleanItemsConfigAsync(string pluginId, List<SDK.Models.CleanItemDefinition> items)
    {
        try
        {
            var json = JsonSerializer.Serialize(items);
            await SaveConfigAsync(pluginId, "cleanItems", json, "清理子项配置");
            
            _logger.LogInformation("保存清理子项配置成功: PluginId={PluginId}, Items={Count}", 
                pluginId, items.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存清理子项配置失败: PluginId={PluginId}", pluginId);
            throw;
        }
    }
    
    public async Task<List<SDK.Models.CleanItemDefinition>?> GetCleanItemsConfigAsync(string pluginId)
    {
        try
        {
            var json = await GetConfigAsync<string>(pluginId, "cleanItems");
            
            if (string.IsNullOrEmpty(json))
            {
                _logger.LogDebug("插件没有清理子项配置: PluginId={PluginId}", pluginId);
                return null;
            }
            
            var items = JsonSerializer.Deserialize<List<SDK.Models.CleanItemDefinition>>(json);
            _logger.LogInformation("获取清理子项配置成功: PluginId={PluginId}, Items={Count}", 
                pluginId, items?.Count ?? 0);
            
            return items;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取清理子项配置失败: PluginId={PluginId}", pluginId);
            return null;
        }
    }
}
