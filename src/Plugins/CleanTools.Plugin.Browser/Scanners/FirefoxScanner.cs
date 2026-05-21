using CleanTools.Plugins.Browser.Detection;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Scanners;

/// <summary>
/// Firefox 浏览器扫描器
/// </summary>
public class FirefoxScanner : IBrowserScanner
{
    private readonly ILogger<FirefoxScanner>? _logger;
    private readonly IEverythingService? _everythingService;
    private readonly string _pluginId;

    /// <summary>
    /// Firefox 清理项路径映射
    /// </summary>
    private static readonly Dictionary<string, string[]> CleanItemPaths = new()
    {
        ["cache"] = new[] { "cache2", "cache2\\entries" },
        ["cookies"] = new[] { "cookies.sqlite", "cookies.sqlite-wal", "cookies.sqlite-shm" },
        ["history"] = new[] { "places.sqlite", "places.sqlite-wal", "places.sqlite-shm" },
        ["session"] = new[] { "sessionstore.jsonlz4", "sessionstore-backups" },
        ["form_data"] = new[] { "formhistory.sqlite" },
        ["download_history"] = new[] { "places.sqlite" }, // 下载记录在 places.sqlite 中
        ["extension_cache"] = new[] { "extensions" }
    };

    public BrowserEngine SupportedEngine => BrowserEngine.Firefox;

    public FirefoxScanner(
        string pluginId,
        IEverythingService? everythingService = null,
        ILogger<FirefoxScanner>? logger = null)
    {
        _pluginId = pluginId;
        _everythingService = everythingService;
        _logger = logger;
    }

    public async Task<List<CleanItem>> ScanAsync(
        BrowserInfo browser,
        CleanSubItem subItem,
        CancellationToken cancellationToken = default)
    {
        var allItems = new List<CleanItem>();

        // Firefox 的 Profiles 目录直接包含配置文件夹
        foreach (var profile in browser.Profiles)
        {
            var profilePath = Path.Combine(browser.DataPath, profile);
            if (Directory.Exists(profilePath))
            {
                var items = await ScanProfileAsync(browser, profilePath, subItem, cancellationToken);
                allItems.AddRange(items);
            }
        }

        return allItems;
    }

    public async Task<List<CleanItem>> ScanProfileAsync(
        BrowserInfo browser,
        string profilePath,
        CleanSubItem subItem,
        CancellationToken cancellationToken = default)
    {
        var items = new List<CleanItem>();
        var profileName = Path.GetFileName(profilePath);

        // 获取清理项对应的 Firefox 路径
        var cleanItemId = subItem.Id.Replace("firefox_", "").Replace("_", "");
        var paths = GetFirefoxPaths(cleanItemId, subItem);

        foreach (var relativePath in paths)
        {
            var targetPath = Path.Combine(profilePath, relativePath);

            try
            {
                if (_everythingService != null && Directory.Exists(targetPath))
                {
                    var searchItems = await ScanWithEverythingAsync(
                        browser, profileName, targetPath, subItem, cancellationToken);
                    items.AddRange(searchItems);
                }
                else
                {
                    var fsItems = ScanWithFileSystem(browser, profileName, targetPath, subItem);
                    items.AddRange(fsItems);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "扫描 Firefox 路径失败: {Path}", targetPath);
            }
        }

        return items;
    }

    private string[] GetFirefoxPaths(string cleanItemId, CleanSubItem subItem)
    {
        // 首先尝试从配置的路径中提取
        if (subItem.Paths.Any())
        {
            return subItem.Paths
                .Select(p => ExtractFirefoxRelativePath(p))
                .Where(p => !string.IsNullOrEmpty(p))
                .ToArray();
        }

        // 回退到预定义路径
        if (CleanItemPaths.TryGetValue(cleanItemId, out var paths))
        {
            return paths;
        }

        return Array.Empty<string>();
    }

    private string ExtractFirefoxRelativePath(string pathTemplate)
    {
        // 从路径模板中提取相对于 Profile 的路径
        var expanded = Environment.ExpandEnvironmentVariables(pathTemplate);
        var profilesIndex = expanded.IndexOf("Profiles", StringComparison.OrdinalIgnoreCase);
        
        if (profilesIndex >= 0)
        {
            var afterProfiles = expanded.Substring(profilesIndex + "Profiles".Length).TrimStart('\\', '/');
            // 跳过 profile 目录名（如 xxxxxxxx.default）
            var parts = afterProfiles.Split(new[] { '\\', '/' }, 2);
            if (parts.Length > 1)
            {
                return parts[1];
            }
        }

        return pathTemplate;
    }

    private async Task<List<CleanItem>> ScanWithEverythingAsync(
        BrowserInfo browser,
        string profileName,
        string targetPath,
        CleanSubItem subItem,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();

        try
        {
            var query = $"path:\"{targetPath}\"";
            var results = await _everythingService!.SearchAsync(query, cancellationToken);

            foreach (var result in results.Where(r => !r.IsFolder && r.Size > 0))
            {
                items.Add(CreateCleanItem(browser, profileName, result.FullPath, result.Size, subItem));
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Everything 搜索失败，回退到文件系统扫描");
            items.AddRange(ScanWithFileSystem(browser, profileName, targetPath, subItem));
        }

        return items;
    }

    private List<CleanItem> ScanWithFileSystem(
        BrowserInfo browser,
        string profileName,
        string targetPath,
        CleanSubItem subItem)
    {
        var items = new List<CleanItem>();

        try
        {
            if (File.Exists(targetPath))
            {
                var fileInfo = new FileInfo(targetPath);
                items.Add(CreateCleanItem(browser, profileName, targetPath, fileInfo.Length, subItem));
            }
            else if (Directory.Exists(targetPath))
            {
                var files = Directory.EnumerateFiles(targetPath, "*", SearchOption.AllDirectories);
                foreach (var file in files)
                {
                    try
                    {
                        var fileInfo = new FileInfo(file);
                        items.Add(CreateCleanItem(browser, profileName, file, fileInfo.Length, subItem));
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogDebug(ex, "无法获取文件信息: {File}", file);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "文件系统扫描失败: {Path}", targetPath);
        }

        return items;
    }

    private CleanItem CreateCleanItem(
        BrowserInfo browser,
        string profileName,
        string filePath,
        long size,
        CleanSubItem subItem)
    {
        var riskLevel = subItem.Id.Contains("history") || subItem.Id.Contains("password")
            ? RiskLevel.Medium
            : RiskLevel.Low;

        return new CleanItem
        {
            PluginId = _pluginId,
            Name = Path.GetFileName(filePath),
            Path = filePath,
            Size = size,
            Type = CleanItemType.File,
            Category = $"{browser.Name} - {subItem.Name} ({profileName})",
            Risk = riskLevel
        };
    }
}
