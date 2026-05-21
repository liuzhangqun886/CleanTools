using CleanTools.Plugins.Browser.Caching;
using CleanTools.Plugins.Browser.Detection;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Scanners;

/// <summary>
/// 带缓存的浏览器扫描器装饰器
/// </summary>
public class CachedBrowserScanner : IBrowserScanner
{
    private readonly IBrowserScanner _inner;
    private readonly ScanResultCache _cache;
    private readonly ILogger<CachedBrowserScanner>? _logger;

    /// <summary>
    /// 缓存 TTL（默认 5 分钟）
    /// </summary>
    private readonly TimeSpan _cacheTtl;

    public BrowserEngine SupportedEngine => _inner.SupportedEngine;

    public CachedBrowserScanner(
        IBrowserScanner inner,
        ScanResultCache cache,
        TimeSpan? cacheTtl = null,
        ILogger<CachedBrowserScanner>? logger = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _cacheTtl = cacheTtl ?? TimeSpan.FromMinutes(5);
        _logger = logger;
    }

    public async Task<List<CleanItem>> ScanAsync(
        BrowserInfo browser,
        CleanSubItem subItem,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = ScanResultCache.GenerateKey(browser.Id, subItem.Id);

        return await _cache.GetOrSetAsync(
            cacheKey,
            () => ScanWithTimingAsync(browser, subItem, cancellationToken),
            _cacheTtl,
            cancellationToken);
    }

    public async Task<List<CleanItem>> ScanProfileAsync(
        BrowserInfo browser,
        string profilePath,
        CleanSubItem subItem,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{browser.Id}:{profilePath}:{subItem.Id}";

        return await _cache.GetOrSetAsync(
            cacheKey,
            () => _inner.ScanProfileAsync(browser, profilePath, subItem, cancellationToken),
            _cacheTtl,
            cancellationToken);
    }

    /// <summary>
    /// 执行扫描并记录耗时
    /// </summary>
    private async Task<List<CleanItem>> ScanWithTimingAsync(
        BrowserInfo browser,
        CleanSubItem subItem,
        CancellationToken cancellationToken)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        var result = await _inner.ScanAsync(browser, subItem, cancellationToken);

        sw.Stop();
        _logger?.LogDebug(
            "扫描 {Browser}/{Item} 完成，耗时: {Elapsed}ms，结果: {Count} 项",
            browser.Id, subItem.Id, sw.ElapsedMilliseconds, result.Count);

        return result;
    }

    /// <summary>
    /// 使指定浏览器的缓存失效
    /// </summary>
    public void InvalidateBrowser(string browserId)
    {
        var invalidated = _cache.InvalidatePattern(browserId);
        _logger?.LogDebug("使浏览器 {BrowserId} 缓存失效: {Count} 项", browserId, invalidated);
    }

    /// <summary>
    /// 使所有缓存失效
    /// </summary>
    public void InvalidateAll()
    {
        _cache.Clear();
        _logger?.LogDebug("已清空所有扫描缓存");
    }
}
