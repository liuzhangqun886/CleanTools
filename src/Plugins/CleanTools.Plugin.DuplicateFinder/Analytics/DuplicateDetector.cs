using System.Buffers;
using System.IO.Hashing;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.DuplicateFinder.Analytics;

/// <summary>
/// 重复文件检测器 — 两阶段哈希策略（快速哈希初筛 + 完整哈希确认）
/// </summary>
public class DuplicateDetector
{
    private readonly ILogger<DuplicateDetector>? _logger;

    private const long MinFileSizeThreshold = 1024;         // 1KB
    private const int QuickHashBytes = 4096;
    private const long LargeFileSizeThreshold = 100 * 1024 * 1024; // 100MB

    private static readonly int MaxParallelism = Math.Max(2, Environment.ProcessorCount / 2);

    public DuplicateDetector(ILogger<DuplicateDetector>? logger = null)
    {
        _logger = logger;
    }

    public async Task<IEnumerable<DuplicateGroup>> FindDuplicatesAsync(
        IEnumerable<CleanItem> items,
        CancellationToken cancellationToken = default)
    {
        var duplicateGroups = new List<DuplicateGroup>();

        var sizeGroups = items
            .Where(i => i.Size >= MinFileSizeThreshold && File.Exists(i.Path))
            .GroupBy(i => i.Size)
            .Where(g => g.Count() > 1);

        foreach (var sizeGroup in sizeGroups)
        {
            if (cancellationToken.IsCancellationRequested) break;

            var hashGroups = await GroupByHashAsync(sizeGroup.ToList(), cancellationToken);
            duplicateGroups.AddRange(hashGroups.Where(g => g.HasDuplicates));
        }

        _logger?.LogInformation("发现 {Count} 组重复文件，浪费空间: {Size:N0} 字节",
            duplicateGroups.Count, duplicateGroups.Sum(g => g.WastedSpace));

        return duplicateGroups;
    }

    private async Task<List<DuplicateGroup>> GroupByHashAsync(
        List<CleanItem> items,
        CancellationToken cancellationToken)
    {
        // 阶段1：并行快速哈希（头部+尾部）
        var quickHashResults = new System.Collections.Concurrent.ConcurrentDictionary<string, List<CleanItem>>();

        await Parallel.ForEachAsync(
            items,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelism, CancellationToken = cancellationToken },
            async (item, ct) =>
            {
                var quickHash = await ComputeQuickHashAsync(item.Path, item.Size, ct);
                if (quickHash != null)
                {
                    quickHashResults.AddOrUpdate(
                        quickHash,
                        _ => [item],
                        (_, list) => { lock (list) { list.Add(item); } return list; });
                }
            });

        // 阶段2：对快速哈希相同的文件计算完整哈希
        var possibleDuplicates = quickHashResults
            .Where(g => g.Value.Count > 1)
            .SelectMany(g => g.Value)
            .ToList();

        var hashGroups = new System.Collections.Concurrent.ConcurrentDictionary<string, DuplicateGroup>();

        await Parallel.ForEachAsync(
            possibleDuplicates,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelism, CancellationToken = cancellationToken },
            async (item, ct) =>
            {
                var fullHash = await ComputeFullHashAsync(item.Path, item.Size, ct);
                if (fullHash != null)
                {
                    hashGroups.AddOrUpdate(
                        fullHash,
                        _ => new DuplicateGroup { Hash = fullHash, FileSize = item.Size, Items = [item] },
                        (_, group) => { lock (group.Items) { group.Items.Add(item); } return group; });
                }
            });

        return hashGroups.Values.ToList();
    }

    private async Task<string?> ComputeQuickHashAsync(string path, long fileSize, CancellationToken ct)
    {
        try
        {
            await using var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);

            var buffer = ArrayPool<byte>.Shared.Rent(QuickHashBytes * 2);
            try
            {
                var headBytes = await stream.ReadAsync(buffer.AsMemory(0, QuickHashBytes), ct);
                if (fileSize > QuickHashBytes * 2)
                {
                    stream.Seek(-QuickHashBytes, SeekOrigin.End);
                    await stream.ReadAsync(buffer.AsMemory(QuickHashBytes, QuickHashBytes), ct);
                }
                var hash = XxHash64.HashToUInt64(buffer.AsSpan(0, headBytes));
                return $"{fileSize:X16}{hash:X16}";
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "计算快速哈希失败: {Path}", path);
            return null;
        }
    }

    private async Task<string?> ComputeFullHashAsync(string path, long fileSize, CancellationToken ct)
    {
        try
        {
            if (fileSize > LargeFileSizeThreshold)
                return await ComputeSampledHashAsync(path, fileSize, ct);

            await using var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);

            var xxHash = new XxHash64();
            var buffer = ArrayPool<byte>.Shared.Rent(81920);
            try
            {
                int bytesRead;
                while ((bytesRead = await stream.ReadAsync(buffer, ct)) > 0)
                    xxHash.Append(buffer.AsSpan(0, bytesRead));

                return $"{fileSize:X16}{xxHash.GetCurrentHashAsUInt64():X16}";
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "计算完整哈希失败: {Path}", path);
            return null;
        }
    }

    private async Task<string?> ComputeSampledHashAsync(string path, long fileSize, CancellationToken ct)
    {
        try
        {
            await using var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);

            const int sampleSize = 16384;
            const int sampleCount = 8;
            var xxHash = new XxHash64();
            var buffer = ArrayPool<byte>.Shared.Rent(sampleSize);
            try
            {
                var step = fileSize / sampleCount;
                for (int i = 0; i < sampleCount; i++)
                {
                    stream.Seek(i * step, SeekOrigin.Begin);
                    var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, sampleSize), ct);
                    if (bytesRead > 0) xxHash.Append(buffer.AsSpan(0, bytesRead));
                }
                stream.Seek(-sampleSize, SeekOrigin.End);
                var tailBytes = await stream.ReadAsync(buffer.AsMemory(0, sampleSize), ct);
                if (tailBytes > 0) xxHash.Append(buffer.AsSpan(0, tailBytes));

                return $"S{fileSize:X16}{xxHash.GetCurrentHashAsUInt64():X16}";
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "计算采样哈希失败: {Path}", path);
            return null;
        }
    }
}
