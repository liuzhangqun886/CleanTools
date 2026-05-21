using System.Buffers;
using System.IO.Hashing;
using System.Security.Cryptography;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Analytics;

/// <summary>
/// 重复文件检测器 - 高性能版本
/// 使用 XxHash64 进行快速哈希，并行处理大量文件
/// </summary>
public class DuplicateDetector
{
    private readonly ILogger<DuplicateDetector>? _logger;

    /// <summary>
    /// 最小文件大小阈值（小于此值不检测重复）
    /// </summary>
    private const long MinFileSizeThreshold = 1024; // 1KB

    /// <summary>
    /// 快速哈希的读取字节数（头部 + 尾部）
    /// </summary>
    private const int QuickHashBytes = 4096;

    /// <summary>
    /// 中等文件大小阈值（超过此值使用分块哈希）
    /// </summary>
    private const long MediumFileSizeThreshold = 1024 * 1024; // 1MB

    /// <summary>
    /// 大文件阈值（超过此值使用采样哈希）
    /// </summary>
    private const long LargeFileSizeThreshold = 100 * 1024 * 1024; // 100MB

    /// <summary>
    /// 最大并行度
    /// </summary>
    private static readonly int MaxParallelism = Math.Max(2, Environment.ProcessorCount / 2);

    public DuplicateDetector(ILogger<DuplicateDetector>? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// 查找重复文件
    /// </summary>
    public async Task<IEnumerable<DuplicateGroup>> FindDuplicatesAsync(
        IEnumerable<CleanItem> items,
        CancellationToken cancellationToken = default)
    {
        var duplicateGroups = new List<DuplicateGroup>();

        // 按文件大小分组（相同大小才可能是重复文件）
        var sizeGroups = items
            .Where(i => i.Size >= MinFileSizeThreshold && File.Exists(i.Path))
            .GroupBy(i => i.Size)
            .Where(g => g.Count() > 1);

        foreach (var sizeGroup in sizeGroups)
        {
            if (cancellationToken.IsCancellationRequested) break;

            var hashGroups = await GroupByHashAsync(sizeGroup.ToList(), cancellationToken);
            
            foreach (var hashGroup in hashGroups.Where(g => g.HasDuplicates))
            {
                duplicateGroups.Add(hashGroup);
            }
        }

        var totalWasted = duplicateGroups.Sum(g => g.WastedSpace);
        _logger?.LogInformation("发现 {Count} 组重复文件，浪费空间: {Size:N0} 字节",
            duplicateGroups.Count, totalWasted);

        return duplicateGroups;
    }

    /// <summary>
    /// 按哈希值分组（并行优化版）
    /// </summary>
    private async Task<List<DuplicateGroup>> GroupByHashAsync(
        List<CleanItem> items,
        CancellationToken cancellationToken)
    {
        // 阶段1：并行计算快速哈希
        var quickHashResults = new System.Collections.Concurrent.ConcurrentDictionary<string, List<CleanItem>>();

        await Parallel.ForEachAsync(
            items,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = MaxParallelism,
                CancellationToken = cancellationToken
            },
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

        // 阶段2：对可能重复的文件计算完整哈希
        var possibleDuplicates = quickHashResults
            .Where(g => g.Value.Count > 1)
            .SelectMany(g => g.Value)
            .ToList();

        var hashGroups = new System.Collections.Concurrent.ConcurrentDictionary<string, DuplicateGroup>();

        await Parallel.ForEachAsync(
            possibleDuplicates,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = MaxParallelism,
                CancellationToken = cancellationToken
            },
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

    /// <summary>
    /// 计算快速哈希（读取文件头部和尾部，使用 XxHash64）
    /// </summary>
    private async Task<string?> ComputeQuickHashAsync(string path, long fileSize, CancellationToken ct)
    {
        try
        {
            await using var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 4096, useAsync: true);

            var buffer = ArrayPool<byte>.Shared.Rent(QuickHashBytes * 2);
            try
            {
                var bytesRead = 0;

                // 读取头部
                var headBytes = await stream.ReadAsync(buffer.AsMemory(0, QuickHashBytes), ct);
                bytesRead += headBytes;

                // 如果文件够大，也读取尾部
                if (fileSize > QuickHashBytes * 2)
                {
                    stream.Seek(-QuickHashBytes, SeekOrigin.End);
                    var tailBytes = await stream.ReadAsync(buffer.AsMemory(QuickHashBytes, QuickHashBytes), ct);
                    bytesRead += tailBytes;
                }

                // 使用 XxHash64（比 MD5 快 5-10 倍）
                var hash = XxHash64.HashToUInt64(buffer.AsSpan(0, bytesRead));
                return $"{fileSize:X16}{hash:X16}"; // 结合文件大小增加唯一性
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

    /// <summary>
    /// 计算完整文件哈希（根据文件大小选择策略）
    /// </summary>
    private async Task<string?> ComputeFullHashAsync(string path, long fileSize, CancellationToken ct)
    {
        try
        {
            // 大文件使用采样哈希
            if (fileSize > LargeFileSizeThreshold)
            {
                return await ComputeSampledHashAsync(path, fileSize, ct);
            }

            // 中等文件使用流式 XxHash
            await using var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 81920, useAsync: true);

            var xxHash = new XxHash64();
            var buffer = ArrayPool<byte>.Shared.Rent(81920);
            try
            {
                int bytesRead;
                while ((bytesRead = await stream.ReadAsync(buffer, ct)) > 0)
                {
                    xxHash.Append(buffer.AsSpan(0, bytesRead));
                }

                var hash = xxHash.GetCurrentHashAsUInt64();
                return $"{fileSize:X16}{hash:X16}";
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

    /// <summary>
    /// 对大文件进行采样哈希（读取多个位置的数据块）
    /// </summary>
    private async Task<string?> ComputeSampledHashAsync(string path, long fileSize, CancellationToken ct)
    {
        try
        {
            await using var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 4096, useAsync: true);

            const int sampleSize = 16384; // 16KB per sample
            const int sampleCount = 8;

            var xxHash = new XxHash64();
            var buffer = ArrayPool<byte>.Shared.Rent(sampleSize);
            try
            {
                // 计算采样位置（均匀分布）
                var step = fileSize / sampleCount;

                for (int i = 0; i < sampleCount; i++)
                {
                    var position = i * step;
                    stream.Seek(position, SeekOrigin.Begin);
                    var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, sampleSize), ct);
                    if (bytesRead > 0)
                    {
                        xxHash.Append(buffer.AsSpan(0, bytesRead));
                    }
                }

                // 也读取文件尾部
                stream.Seek(-sampleSize, SeekOrigin.End);
                var tailBytes = await stream.ReadAsync(buffer.AsMemory(0, sampleSize), ct);
                if (tailBytes > 0)
                {
                    xxHash.Append(buffer.AsSpan(0, tailBytes));
                }

                var hash = xxHash.GetCurrentHashAsUInt64();
                return $"S{fileSize:X16}{hash:X16}"; // 前缀 S 表示采样哈希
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

    /// <summary>
    /// 计算浪费的总空间
    /// </summary>
    public static long CalculateTotalWastedSpace(IEnumerable<DuplicateGroup> groups)
    {
        return groups.Sum(g => g.WastedSpace);
    }
}
