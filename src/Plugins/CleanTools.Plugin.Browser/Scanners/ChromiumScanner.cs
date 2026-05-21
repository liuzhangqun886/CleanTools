using CleanTools.Plugins.Browser.Detection;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Scanners;

/// <summary>
/// Chromium 内核浏览器扫描器
/// 支持 Chrome、Edge、360、QQ 等基于 Chromium 的浏览器
/// </summary>
public class ChromiumScanner : IBrowserScanner
{
    private readonly ILogger<ChromiumScanner>? _logger;
    private readonly IEverythingService? _everythingService;
    private readonly string _pluginId;

    public BrowserEngine SupportedEngine => BrowserEngine.Chromium;

    public ChromiumScanner(
        string pluginId,
        IEverythingService? everythingService = null,
        ILogger<ChromiumScanner>? logger = null)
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

        // 扫描所有配置文件目录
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

        foreach (var pathTemplate in subItem.Paths)
        {
            try
            {
                // 替换路径模板中的变量
                var relativePath = pathTemplate
                    .Replace("%LocalAppData%", "")
                    .Replace("%AppData%", "")
                    .TrimStart('\\');

                // 提取相对于 User Data 的路径部分
                var userDataIndex = relativePath.IndexOf("User Data", StringComparison.OrdinalIgnoreCase);
                if (userDataIndex >= 0)
                {
                    var afterUserData = relativePath.Substring(userDataIndex + "User Data".Length).TrimStart('\\');
                    // 跳过 Default 部分，使用实际的 profile 路径
                    if (afterUserData.StartsWith("Default", StringComparison.OrdinalIgnoreCase))
                    {
                        afterUserData = afterUserData.Substring("Default".Length).TrimStart('\\');
                    }
                    relativePath = afterUserData;
                }

                var targetPath = Path.Combine(profilePath, relativePath);

                if (_everythingService != null)
                {
                    // 使用 Everything 搜索
                    var searchItems = await ScanWithEverythingAsync(
                        browser, profileName, targetPath, subItem, cancellationToken);
                    items.AddRange(searchItems);
                }
                else
                {
                    // 回退到文件系统扫描
                    var fsItems = ScanWithFileSystem(browser, profileName, targetPath, subItem);
                    items.AddRange(fsItems);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "扫描路径失败: {Path}", pathTemplate);
            }
        }

        return items;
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
