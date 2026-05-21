using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Protection;

/// <summary>
/// Cookie 白名单管理
/// </summary>
public class CookieWhitelist
{
    private readonly string _dataPath;
    private readonly ILogger<CookieWhitelist>? _logger;
    private HashSet<string> _domains = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public CookieWhitelist(string? dataPath = null, ILogger<CookieWhitelist>? logger = null)
    {
        _dataPath = dataPath ?? GetDefaultDataPath();
        _logger = logger;
        LoadWhitelist();
    }

    private static string GetDefaultDataPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "CleanTools", "BrowserPlugin", "cookie_whitelist.json");
    }

    /// <summary>
    /// 添加域名到白名单
    /// </summary>
    public void Add(string domain)
    {
        var normalizedDomain = NormalizeDomain(domain);
        if (string.IsNullOrEmpty(normalizedDomain)) return;

        lock (_lock)
        {
            if (_domains.Add(normalizedDomain))
            {
                SaveWhitelist();
                _logger?.LogInformation("已添加域名到白名单: {Domain}", normalizedDomain);
            }
        }
    }

    /// <summary>
    /// 从白名单移除域名
    /// </summary>
    public void Remove(string domain)
    {
        var normalizedDomain = NormalizeDomain(domain);
        if (string.IsNullOrEmpty(normalizedDomain)) return;

        lock (_lock)
        {
            if (_domains.Remove(normalizedDomain))
            {
                SaveWhitelist();
                _logger?.LogInformation("已从白名单移除域名: {Domain}", normalizedDomain);
            }
        }
    }

    /// <summary>
    /// 检查域名是否在白名单中
    /// </summary>
    public bool IsWhitelisted(string domain)
    {
        if (string.IsNullOrEmpty(domain)) return false;

        var normalizedDomain = NormalizeDomain(domain);
        if (string.IsNullOrEmpty(normalizedDomain)) return false;

        lock (_lock)
        {
            // 精确匹配
            if (_domains.Contains(normalizedDomain))
                return true;

            // 检查父域名（例如 sub.example.com 匹配 example.com）
            var parts = normalizedDomain.Split('.');
            for (int i = 1; i < parts.Length - 1; i++)
            {
                var parentDomain = string.Join('.', parts.Skip(i));
                if (_domains.Contains(parentDomain))
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// 获取所有白名单域名
    /// </summary>
    public IEnumerable<string> GetAll()
    {
        lock (_lock)
        {
            return _domains.ToList();
        }
    }

    /// <summary>
    /// 清空白名单
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _domains.Clear();
            SaveWhitelist();
            _logger?.LogInformation("已清空白名单");
        }
    }

    /// <summary>
    /// 白名单数量
    /// </summary>
    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _domains.Count;
            }
        }
    }

    /// <summary>
    /// 规范化域名
    /// </summary>
    private static string NormalizeDomain(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return string.Empty;

        // 移除协议前缀
        domain = Regex.Replace(domain, @"^https?://", "", RegexOptions.IgnoreCase);
        
        // 移除路径
        var slashIndex = domain.IndexOf('/');
        if (slashIndex > 0)
            domain = domain[..slashIndex];

        // 移除端口
        var colonIndex = domain.IndexOf(':');
        if (colonIndex > 0)
            domain = domain[..colonIndex];

        // 移除前导点
        domain = domain.TrimStart('.');

        return domain.ToLowerInvariant().Trim();
    }

    private void LoadWhitelist()
    {
        try
        {
            if (File.Exists(_dataPath))
            {
                var json = File.ReadAllText(_dataPath);
                var domains = JsonSerializer.Deserialize<List<string>>(json);
                _domains = new HashSet<string>(domains ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
                _logger?.LogDebug("已加载 {Count} 个白名单域名", _domains.Count);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "加载白名单失败，使用空白名单");
            _domains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private void SaveWhitelist()
    {
        try
        {
            var dir = Path.GetDirectoryName(_dataPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(_domains.ToList(), new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(_dataPath, json);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "保存白名单失败");
        }
    }
}
