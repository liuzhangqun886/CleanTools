using System.Collections.Concurrent;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Caching;

/// <summary>
/// 扫描结果缓存 - 缓存 Everything 搜索结果
/// </summary>
public class ScanResultCache
{
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();
    private readonly ILogger<ScanResultCache>? _logger;
    private readonly TimeSpan _defaultTtl;
    private readonly int _maxEntries;

    /// <summary>
    /// 缓存统计
    /// </summary>
    public CacheStatistics Statistics { get; } = new();

    public ScanResultCache(
        TimeSpan? defaultTtl = null,
        int maxEntries = 100,
        ILogger<ScanResultCache>? logger = null)
    {
        _defaultTtl = defaultTtl ?? TimeSpan.FromMinutes(5);
        _maxEntries = maxEntries;
        _logger = logger;
    }

    /// <summary>
    /// 尝试获取缓存的扫描结果
    /// </summary>
    public bool TryGet(string key, out List<CleanItem>? items)
    {
        items = null;

        if (_cache.TryGetValue(key, out var entry))
        {
            if (!entry.IsExpired)
            {
                items = entry.Items;
                entry.RecordHit();
                Statistics.RecordHit();
                _logger?.LogDebug("缓存命中: {Key}", key);
                return true;
            }

            // 已过期，移除
            _cache.TryRemove(key, out _);
        }

        Statistics.RecordMiss();
        return false;
    }

    /// <summary>
    /// 设置缓存
    /// </summary>
    public void Set(string key, List<CleanItem> items, TimeSpan? ttl = null)
    {
        // 检查是否需要清理
        if (_cache.Count >= _maxEntries)
        {
            EvictOldest();
        }

        var entry = new CacheEntry(items, ttl ?? _defaultTtl);
        _cache[key] = entry;
        Statistics.RecordSet();

        _logger?.LogDebug("缓存设置: {Key}, 项目数: {Count}, TTL: {Ttl}",
            key, items.Count, entry.ExpiresAt - DateTime.UtcNow);
    }

    /// <summary>
    /// 获取或设置缓存（如果不存在则执行工厂函数）
    /// </summary>
    public async Task<List<CleanItem>> GetOrSetAsync(
        string key,
        Func<Task<List<CleanItem>>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default)
    {
        if (TryGet(key, out var cached) && cached != null)
        {
            return cached;
        }

        var items = await factory();
        Set(key, items, ttl);
        return items;
    }

    /// <summary>
    /// 使指定键的缓存失效
    /// </summary>
    public bool Invalidate(string key)
    {
        var removed = _cache.TryRemove(key, out _);
        if (removed)
        {
            Statistics.RecordInvalidation();
            _logger?.LogDebug("缓存失效: {Key}", key);
        }
        return removed;
    }

    /// <summary>
    /// 使匹配模式的缓存失效
    /// </summary>
    public int InvalidatePattern(string pattern)
    {
        var keysToRemove = _cache.Keys
            .Where(k => k.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var removed = 0;
        foreach (var key in keysToRemove)
        {
            if (_cache.TryRemove(key, out _))
                removed++;
        }

        if (removed > 0)
        {
            Statistics.RecordInvalidation(removed);
            _logger?.LogDebug("缓存模式失效: {Pattern}, 移除: {Count}", pattern, removed);
        }

        return removed;
    }

    /// <summary>
    /// 清空所有缓存
    /// </summary>
    public void Clear()
    {
        var count = _cache.Count;
        _cache.Clear();
        Statistics.Reset();
        _logger?.LogInformation("缓存已清空，移除: {Count} 项", count);
    }

    /// <summary>
    /// 清理过期条目
    /// </summary>
    public int Cleanup()
    {
        var expiredKeys = _cache
            .Where(kvp => kvp.Value.IsExpired)
            .Select(kvp => kvp.Key)
            .ToList();

        var removed = 0;
        foreach (var key in expiredKeys)
        {
            if (_cache.TryRemove(key, out _))
                removed++;
        }

        if (removed > 0)
        {
            _logger?.LogDebug("清理过期缓存: {Count} 项", removed);
        }

        return removed;
    }

    /// <summary>
    /// 生成缓存键
    /// </summary>
    public static string GenerateKey(string browserId, string cleanItemId)
    {
        return $"{browserId}:{cleanItemId}";
    }

    /// <summary>
    /// 生成路径搜索缓存键
    /// </summary>
    public static string GeneratePathKey(string path, string pattern)
    {
        return $"path:{path}:{pattern}";
    }

    /// <summary>
    /// 淘汰最旧的条目
    /// </summary>
    private void EvictOldest()
    {
        // 先清理过期的
        Cleanup();

        // 如果还是太多，淘汰最旧的
        if (_cache.Count >= _maxEntries)
        {
            var oldest = _cache
                .OrderBy(kvp => kvp.Value.LastAccessedAt)
                .Take(_cache.Count / 4) // 淘汰 25%
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in oldest)
            {
                _cache.TryRemove(key, out _);
            }

            _logger?.LogDebug("缓存淘汰: {Count} 项", oldest.Count);
        }
    }

    /// <summary>
    /// 缓存条目
    /// </summary>
    private class CacheEntry
    {
        public List<CleanItem> Items { get; }
        public DateTime CreatedAt { get; }
        public DateTime ExpiresAt { get; }
        public DateTime LastAccessedAt { get; private set; }
        public int HitCount { get; private set; }

        public bool IsExpired => DateTime.UtcNow > ExpiresAt;

        public CacheEntry(List<CleanItem> items, TimeSpan ttl)
        {
            Items = items;
            CreatedAt = DateTime.UtcNow;
            ExpiresAt = CreatedAt + ttl;
            LastAccessedAt = CreatedAt;
            HitCount = 0;
        }

        public void RecordHit()
        {
            LastAccessedAt = DateTime.UtcNow;
            HitCount++;
        }
    }
}

/// <summary>
/// 缓存统计
/// </summary>
public class CacheStatistics
{
    private long _hits;
    private long _misses;
    private long _sets;
    private long _invalidations;

    public long Hits => _hits;
    public long Misses => _misses;
    public long Sets => _sets;
    public long Invalidations => _invalidations;
    public long Total => _hits + _misses;
    public double HitRate => Total > 0 ? (double)_hits / Total : 0;

    public void RecordHit() => Interlocked.Increment(ref _hits);
    public void RecordMiss() => Interlocked.Increment(ref _misses);
    public void RecordSet() => Interlocked.Increment(ref _sets);
    public void RecordInvalidation(int count = 1) => Interlocked.Add(ref _invalidations, count);

    public void Reset()
    {
        _hits = 0;
        _misses = 0;
        _sets = 0;
        _invalidations = 0;
    }

    public override string ToString()
    {
        return $"Hits: {Hits}, Misses: {Misses}, HitRate: {HitRate:P1}, Sets: {Sets}, Invalidations: {Invalidations}";
    }
}
