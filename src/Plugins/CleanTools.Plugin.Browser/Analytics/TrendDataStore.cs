using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Analytics;

/// <summary>
/// 趋势数据存储
/// </summary>
public class TrendDataStore
{
    private readonly string _dataPath;
    private readonly ILogger<TrendDataStore>? _logger;
    private Dictionary<string, List<TrendPoint>> _data = new();
    private readonly object _lock = new();

    /// <summary>
    /// 最大保留天数
    /// </summary>
    private const int MaxRetentionDays = 90;

    public TrendDataStore(string? dataPath = null, ILogger<TrendDataStore>? logger = null)
    {
        _dataPath = dataPath ?? GetDefaultDataPath();
        _logger = logger;
        LoadData();
    }

    private static string GetDefaultDataPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "CleanTools", "BrowserPlugin", "trend_data.json");
    }

    /// <summary>
    /// 记录数据点
    /// </summary>
    public void RecordPoint(string browserId, long size, int fileCount)
    {
        lock (_lock)
        {
            if (!_data.ContainsKey(browserId))
                _data[browserId] = new List<TrendPoint>();

            _data[browserId].Add(new TrendPoint
            {
                Timestamp = DateTime.Now,
                Size = size,
                FileCount = fileCount
            });

            // 清理过期数据
            CleanExpiredData(browserId);
            SaveData();
        }

        _logger?.LogDebug("记录趋势数据: {Browser}, Size={Size}, Files={Count}",
            browserId, size, fileCount);
    }

    /// <summary>
    /// 获取趋势数据
    /// </summary>
    public TrendData GetTrend(string browserId, int days = 30)
    {
        lock (_lock)
        {
            var trend = new TrendData { BrowserId = browserId };
            var cutoff = DateTime.Now.AddDays(-days);

            if (_data.TryGetValue(browserId, out var points))
            {
                trend.Points = points
                    .Where(p => p.Timestamp >= cutoff)
                    .OrderBy(p => p.Timestamp)
                    .ToList();
            }

            return trend;
        }
    }

    /// <summary>
    /// 获取所有浏览器的趋势数据
    /// </summary>
    public Dictionary<string, TrendData> GetAllTrends(int days = 30)
    {
        lock (_lock)
        {
            return _data.Keys.ToDictionary(
                browserId => browserId,
                browserId => GetTrend(browserId, days));
        }
    }

    /// <summary>
    /// 清除指定浏览器的趋势数据
    /// </summary>
    public void ClearTrend(string browserId)
    {
        lock (_lock)
        {
            if (_data.Remove(browserId))
            {
                SaveData();
                _logger?.LogInformation("已清除浏览器 {Browser} 的趋势数据", browserId);
            }
        }
    }

    /// <summary>
    /// 清除所有趋势数据
    /// </summary>
    public void ClearAllTrends()
    {
        lock (_lock)
        {
            _data.Clear();
            SaveData();
            _logger?.LogInformation("已清除所有趋势数据");
        }
    }

    private void CleanExpiredData(string browserId)
    {
        if (!_data.TryGetValue(browserId, out var points)) return;

        var cutoff = DateTime.Now.AddDays(-MaxRetentionDays);
        _data[browserId] = points.Where(p => p.Timestamp >= cutoff).ToList();
    }

    private void LoadData()
    {
        try
        {
            if (File.Exists(_dataPath))
            {
                var json = File.ReadAllText(_dataPath);
                _data = JsonSerializer.Deserialize<Dictionary<string, List<TrendPoint>>>(json) ?? new();
                _logger?.LogDebug("已加载趋势数据: {Count} 个浏览器", _data.Count);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "加载趋势数据失败，使用空数据");
            _data = new Dictionary<string, List<TrendPoint>>();
        }
    }

    private void SaveData()
    {
        try
        {
            var dir = Path.GetDirectoryName(_dataPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(_data, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(_dataPath, json);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "保存趋势数据失败");
        }
    }
}
