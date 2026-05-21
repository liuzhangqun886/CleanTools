using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.Delete;

/// <summary>
/// 混合删除服务 - 根据文件数量自动选择最优策略
/// </summary>
public class HybridDeleteService
{
    private readonly FastDeleteService _fastDelete;
    private readonly WindowsShellDeleteService _shellDelete;
    private readonly ILogger<HybridDeleteService> _logger;

    public HybridDeleteService(
        FastDeleteService fastDelete,
        WindowsShellDeleteService shellDelete,
        ILogger<HybridDeleteService> logger)
    {
        _fastDelete = fastDelete;
        _shellDelete = shellDelete;
        _logger = logger;
    }

    /// <summary>
    /// 智能删除 - 自动选择最优策略
    /// </summary>
    public async Task<DeleteResult> DeleteAsync(
        IEnumerable<string> filePaths,
        DeleteOptions options,
        IProgress<DeleteProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var paths = filePaths.ToList();
        var totalCount = paths.Count;

        _logger.LogInformation("开始删除 {Count} 个文件", totalCount);

        // 策略选择
        if (totalCount == 0)
        {
            return new DeleteResult { TotalCount = 0 };
        }
        else if (totalCount < 100)
        {
            // 少量文件：使用并行删除
            _logger.LogInformation("使用并行删除策略 (文件数: {Count})", totalCount);
            return await _fastDelete.DeleteAsync(paths, options, progress, cancellationToken);
        }
        else if (totalCount < 10000)
        {
            // 中等数量：使用批量删除
            _logger.LogInformation("使用批量删除策略 (文件数: {Count})", totalCount);
            return await BatchDeleteWithProgressAsync(paths, options, progress, cancellationToken);
        }
        else
        {
            // 大量文件：分块处理
            _logger.LogInformation("使用分块处理策略 (文件数: {Count})", totalCount);
            return await ChunkedDeleteAsync(paths, options, progress, cancellationToken);
        }
    }

    /// <summary>
    /// 批量删除（带进度报告）
    /// </summary>
    private async Task<DeleteResult> BatchDeleteWithProgressAsync(
        List<string> files,
        DeleteOptions options,
        IProgress<DeleteProgress>? progress,
        CancellationToken cancellationToken)
    {
        const int batchSize = 500; // Windows Shell API 一次最多处理的文件数
        var batches = files.Chunk(batchSize).ToList();
        
        var deletedCount = 0;
        var failedCount = 0;
        var totalSize = 0L;

        for (int i = 0; i < batches.Count; i++)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var batch = batches[i];
            var batchPaths = batch.ToList();

            progress?.Report(new DeleteProgress
            {
                Status = $"正在删除批次 {i + 1}/{batches.Count}...",
                TotalCount = files.Count,
                DeletedCount = deletedCount,
                FailedCount = failedCount,
                Percentage = i * 100 / batches.Count
            });

            // 计算批次大小
            var batchSize_bytes = batchPaths.Sum(p =>
            {
                try
                {
                    return new FileInfo(p).Length;
                }
                catch
                {
                    return 0L;
                }
            });

            var success = await _shellDelete.BatchDeleteAsync(
                batchPaths,
                options.MoveToRecycleBin,
                cancellationToken);

            if (success)
            {
                deletedCount += batchPaths.Count;
                totalSize += batchSize_bytes;
            }
            else
            {
                failedCount += batchPaths.Count;
            }
        }

        progress?.Report(new DeleteProgress
        {
            Status = "删除完成",
            TotalCount = files.Count,
            DeletedCount = deletedCount,
            FailedCount = failedCount,
            Percentage = 100
        });

        return new DeleteResult
        {
            TotalCount = files.Count,
            DeletedCount = deletedCount,
            FailedCount = failedCount,
            TotalSize = totalSize
        };
    }

    /// <summary>
    /// 分块删除（大量文件）
    /// </summary>
    private async Task<DeleteResult> ChunkedDeleteAsync(
        List<string> files,
        DeleteOptions options,
        IProgress<DeleteProgress>? progress,
        CancellationToken cancellationToken)
    {
        // 将大量文件分成多个块，每个块独立处理
        const int chunkSize = 5000;
        var chunks = files.Chunk(chunkSize).ToList();

        var totalDeleted = 0;
        var totalFailed = 0;
        var totalSize = 0L;

        for (int i = 0; i < chunks.Count; i++)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var chunk = chunks[i].ToList();

            progress?.Report(new DeleteProgress
            {
                Status = $"正在处理分块 {i + 1}/{chunks.Count}...",
                TotalCount = files.Count,
                DeletedCount = totalDeleted,
                FailedCount = totalFailed,
                Percentage = i * 100 / chunks.Count
            });

            var result = await BatchDeleteWithProgressAsync(
                chunk,
                options,
                null, // 不传递进度，避免嵌套进度报告
                cancellationToken);

            totalDeleted += result.DeletedCount;
            totalFailed += result.FailedCount;
            totalSize += result.TotalSize;
        }

        progress?.Report(new DeleteProgress
        {
            Status = "删除完成",
            TotalCount = files.Count,
            DeletedCount = totalDeleted,
            FailedCount = totalFailed,
            Percentage = 100
        });

        return new DeleteResult
        {
            TotalCount = files.Count,
            DeletedCount = totalDeleted,
            FailedCount = totalFailed,
            TotalSize = totalSize
        };
    }
}
