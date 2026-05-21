using System.Data.SQLite;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.Config;

/// <summary>
/// SQLite 设置服务实现
/// </summary>
public class SqliteSettingsService : ISettingsService
{
    private readonly string _connectionString;
    private readonly ILogger<SqliteSettingsService> _logger;
    private readonly Dictionary<string, object> _cache = new();
    private bool _initialized;

    /// <summary>
    /// 默认设置值
    /// </summary>
    private static readonly Dictionary<string, (object Value, string Type)> DefaultSettings = new()
    {
        ["theme.dark"] = (true, "bool"),
        ["app.autoStart"] = (false, "bool"),
        ["app.minimizeToTray"] = (true, "bool"),
        ["app.checkUpdatesOnStartup"] = (true, "bool"),
        ["app.language"] = ("zh-CN", "string"),
        ["clean.confirmBeforeClean"] = (true, "bool"),
        ["clean.moveToRecycleBin"] = (true, "bool"),
        ["clean.maxParallelTasks"] = (4, "int"),
        ["notification.enabled"] = (true, "bool"),
    };

    public event EventHandler<SettingChangedEventArgs>? SettingChanged;

    public SqliteSettingsService(string? databasePath = null, ILogger<SqliteSettingsService>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<SqliteSettingsService>.Instance;

        var dbPath = databasePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CleanTools",
            "cleantools.db");

        var directory = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _connectionString = $"Data Source={dbPath};Version=3;";
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Settings (
                    Key TEXT PRIMARY KEY,
                    Value TEXT NOT NULL,
                    Type TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL
                )";
            await command.ExecuteNonQueryAsync();

            // 加载缓存
            await LoadCacheAsync(connection);

            _initialized = true;
            _logger.LogInformation("设置服务初始化完成");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "设置服务初始化失败");
            throw;
        }
    }

    public async Task<T> GetAsync<T>(string key, T defaultValue)
    {
        await EnsureInitializedAsync();

        if (_cache.TryGetValue(key, out var cached))
        {
            return ConvertValue<T>(cached);
        }

        return defaultValue;
    }

    public async Task SetAsync<T>(string key, T value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));
        await EnsureInitializedAsync();

        var oldValue = _cache.TryGetValue(key, out var existing) ? existing : null;

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            var typeString = GetTypeString<T>();
            var valueString = SerializeValue(value);

            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO Settings (Key, Value, Type, UpdatedAt)
                VALUES (@key, @value, @type, @updatedAt)
                ON CONFLICT(Key) DO UPDATE SET
                    Value = @value,
                    Type = @type,
                    UpdatedAt = @updatedAt";

            command.Parameters.AddWithValue("@key", key);
            command.Parameters.AddWithValue("@value", valueString);
            command.Parameters.AddWithValue("@type", typeString);
            command.Parameters.AddWithValue("@updatedAt", DateTime.UtcNow.ToString("O"));

            await command.ExecuteNonQueryAsync();

            // 更新缓存
            _cache[key] = value!;

            // 触发事件
            SettingChanged?.Invoke(this, new SettingChangedEventArgs(key, oldValue, value));

            _logger.LogDebug("设置已保存: {Key} = {Value}", key, value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存设置失败: {Key}", key);
            throw;
        }
    }

    public async Task<Dictionary<string, object>> GetAllAsync()
    {
        await EnsureInitializedAsync();
        return new Dictionary<string, object>(_cache);
    }

    public async Task DeleteAsync(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));
        await EnsureInitializedAsync();

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Settings WHERE Key = @key";
            command.Parameters.AddWithValue("@key", key);
            await command.ExecuteNonQueryAsync();

            _cache.Remove(key);

            _logger.LogDebug("设置已删除: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "删除设置失败: {Key}", key);
            throw;
        }
    }

    public async Task ResetAllAsync()
    {
        await EnsureInitializedAsync();

        try
        {
            using var connection = new SQLiteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Settings";
            await command.ExecuteNonQueryAsync();

            _cache.Clear();

            // 重新填充默认值
            foreach (var (key, (value, _)) in DefaultSettings)
            {
                _cache[key] = value;
            }

            _logger.LogInformation("所有设置已重置");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "重置设置失败");
            throw;
        }
    }

    private async Task EnsureInitializedAsync()
    {
        if (!_initialized)
        {
            await InitializeAsync();
        }
    }

    private async Task LoadCacheAsync(SQLiteConnection connection)
    {
        // 先加载默认值
        foreach (var (key, (value, _)) in DefaultSettings)
        {
            _cache[key] = value;
        }

        // 从数据库覆盖
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Key, Value, Type FROM Settings";

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var key = reader.GetString(0);
            var valueStr = reader.GetString(1);
            var typeStr = reader.GetString(2);

            var value = DeserializeValue(valueStr, typeStr);
            if (value != null)
            {
                _cache[key] = value;
            }
        }
    }

    private static string GetTypeString<T>()
    {
        var type = typeof(T);

        if (type == typeof(bool)) return "bool";
        if (type == typeof(int)) return "int";
        if (type == typeof(long)) return "long";
        if (type == typeof(double)) return "double";
        if (type == typeof(string)) return "string";

        return "json";
    }

    private static string SerializeValue<T>(T value)
    {
        if (value is null) return string.Empty;
        if (value is string s) return s;
        if (value is bool or int or long or double) return value.ToString()!;

        return JsonSerializer.Serialize(value);
    }

    private static object? DeserializeValue(string valueStr, string typeStr)
    {
        return typeStr switch
        {
            "bool" => bool.TryParse(valueStr, out var b) ? b : null,
            "int" => int.TryParse(valueStr, out var i) ? i : null,
            "long" => long.TryParse(valueStr, out var l) ? l : null,
            "double" => double.TryParse(valueStr, out var d) ? d : null,
            "string" => valueStr,
            "json" => JsonSerializer.Deserialize<object>(valueStr),
            _ => valueStr
        };
    }

    private static T ConvertValue<T>(object value)
    {
        if (value is T typed) return typed;

        var targetType = typeof(T);

        // 处理数值类型转换
        if (targetType == typeof(int) && value is long l) return (T)(object)(int)l;
        if (targetType == typeof(long) && value is int i) return (T)(object)(long)i;

        try
        {
            return (T)Convert.ChangeType(value, targetType);
        }
        catch
        {
            return default!;
        }
    }
}
