using System.Text.Json;
using CleanTools.SDK.Abstractions;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost.Services;

/// <summary>
/// 插件配置服务实现
/// </summary>
public class PluginConfiguration : IPluginConfiguration
{
    private readonly string _configFilePath;
    private readonly ILogger _logger;
    private readonly Dictionary<string, object?> _configData = new();
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public PluginConfiguration(string pluginId, string dataDirectory, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(pluginId))
            throw new ArgumentException("插件ID不能为空", nameof(pluginId));

        if (string.IsNullOrWhiteSpace(dataDirectory))
            throw new ArgumentException("数据目录不能为空", nameof(dataDirectory));

        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // 确保数据目录存在
        if (!Directory.Exists(dataDirectory))
        {
            Directory.CreateDirectory(dataDirectory);
        }

        _configFilePath = Path.Combine(dataDirectory, "config.json");
    }

    /// <summary>
    /// 获取配置值
    /// </summary>
    public T Get<T>(string key, T defaultValue = default!)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("配置键不能为空", nameof(key));

        lock (_configData)
        {
            if (_configData.TryGetValue(key, out var value))
            {
                if (value is JsonElement jsonElement)
                {
                    try
                    {
                        return jsonElement.Deserialize<T>() ?? defaultValue;
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogWarning(ex, "配置值反序列化失败: {Key}", key);
                        return defaultValue;
                    }
                }

                if (value is T typedValue)
                {
                    return typedValue;
                }

                try
                {
                    var converted = Convert.ChangeType(value, typeof(T));
                    return converted is T result ? result : defaultValue;
                }
                catch
                {
                    return defaultValue;
                }
            }

            return defaultValue;
        }
    }

    /// <summary>
    /// 设置配置值
    /// </summary>
    public void Set<T>(string key, T value)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("配置键不能为空", nameof(key));

        lock (_configData)
        {
            _configData[key] = value;
        }

        _logger.LogDebug("设置配置: {Key} = {Value}", key, value);
    }

    /// <summary>
    /// 检查配置键是否存在
    /// </summary>
    public bool Contains(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        lock (_configData)
        {
            return _configData.ContainsKey(key);
        }
    }

    /// <summary>
    /// 删除配置键
    /// </summary>
    public void Remove(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return;

        lock (_configData)
        {
            _configData.Remove(key);
        }

        _logger.LogDebug("删除配置: {Key}", key);
    }

    /// <summary>
    /// 保存配置到磁盘
    /// </summary>
    public async Task SaveAsync()
    {
        await _saveLock.WaitAsync();
        try
        {
            Dictionary<string, object?> dataCopy;
            lock (_configData)
            {
                dataCopy = new Dictionary<string, object?>(_configData);
            }

            var json = JsonSerializer.Serialize(dataCopy, new JsonSerializerOptions
            {
                WriteIndented = true,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            });

            await File.WriteAllTextAsync(_configFilePath, json);
            _logger.LogInformation("配置已保存: {Path}", _configFilePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存配置失败: {Path}", _configFilePath);
            throw;
        }
        finally
        {
            _saveLock.Release();
        }
    }

    /// <summary>
    /// 从磁盘加载配置
    /// </summary>
    public async Task LoadAsync()
    {
        try
        {
            if (!File.Exists(_configFilePath))
            {
                _logger.LogDebug("配置文件不存在，使用空配置: {Path}", _configFilePath);
                return;
            }

            var json = await File.ReadAllTextAsync(_configFilePath);
            var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);

            if (data != null)
            {
                lock (_configData)
                {
                    _configData.Clear();
                    foreach (var kvp in data)
                    {
                        _configData[kvp.Key] = kvp.Value;
                    }
                }

                _logger.LogInformation("配置已加载: {Path}，共 {Count} 项", _configFilePath, data.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载配置失败: {Path}", _configFilePath);
            throw;
        }
    }

    /// <summary>
    /// 重置配置为默认值
    /// </summary>
    public async Task ResetAsync()
    {
        lock (_configData)
        {
            _configData.Clear();
        }

        if (File.Exists(_configFilePath))
        {
            File.Delete(_configFilePath);
        }

        _logger.LogInformation("配置已重置: {Path}", _configFilePath);
        await Task.CompletedTask;
    }

    /// <summary>
    /// 获取配置分组
    /// </summary>
    public IPluginConfiguration GetSection(string sectionName)
    {
        if (string.IsNullOrWhiteSpace(sectionName))
            throw new ArgumentException("分组名称不能为空", nameof(sectionName));

        return new ConfigurationSection(this, sectionName);
    }

    /// <summary>
    /// 配置分组实现
    /// </summary>
    private class ConfigurationSection : IPluginConfiguration
    {
        private readonly PluginConfiguration _parent;
        private readonly string _prefix;

        public ConfigurationSection(PluginConfiguration parent, string sectionName)
        {
            _parent = parent;
            _prefix = sectionName + ":";
        }

        public T Get<T>(string key, T defaultValue = default!)
        {
            return _parent.Get(_prefix + key, defaultValue);
        }

        public void Set<T>(string key, T value)
        {
            _parent.Set(_prefix + key, value);
        }

        public bool Contains(string key)
        {
            return _parent.Contains(_prefix + key);
        }

        public void Remove(string key)
        {
            _parent.Remove(_prefix + key);
        }

        public Task SaveAsync()
        {
            return _parent.SaveAsync();
        }

        public Task LoadAsync()
        {
            return _parent.LoadAsync();
        }

        public Task ResetAsync()
        {
            // 分组不支持重置，需要由父配置处理
            throw new NotSupportedException("配置分组不支持重置操作");
        }

        public IPluginConfiguration GetSection(string sectionName)
        {
            return new ConfigurationSection(_parent, _prefix + sectionName);
        }
    }
}
