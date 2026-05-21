using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.Delete;

/// <summary>
/// 快速删除服务 - 使用并行处理加速删除
/// </summary>
public class FastDeleteService
{
    private readonly ILogger<FastDeleteService> _logger;
    private readonly SemaphoreSlim _semaphore;

    public FastDeleteService(ILogger<FastDeleteService> logger)
    {
        _logger = logger;
        // 限制并发数，避免系统过载
        _semaphore = new SemaphoreSlim(Environment.ProcessorCount * 2);
    }

    /// <summary>
    /// 快速删除文件列表
    /// </summary>
    public async Task<DeleteResult> DeleteAsync(
        IEnumerable<string> filePaths,
        DeleteOptions options,
        IProgress<DeleteProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var paths = filePaths.ToList();
        var totalCount = paths.Count;
        var deletedCount = 0;
        var failedCount = 0;
        var skippedCount = 0;
        var errors = new List<string>();
        var warnings = new List<string>();

        _logger.LogInformation("开始快速删除 {Count} 个文件", totalCount);

        // 分批处理，避免内存占用过大
        const int batchSize = 1000;
        var batches = paths.Chunk(batchSize);

        foreach (var batch in batches)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                warnings.Add("删除操作已取消");
                break;
            }

            // 并行删除当前批次
            var tasks = batch.Select(async filePath =>
            {
                await _semaphore.WaitAsync(cancellationToken);
                try
                {
                    var result = await DeleteSingleFileAsync(filePath, options, cancellationToken);
                    
                    switch (result.Status)
                    {
                        case DeleteStatus.Success:
                            Interlocked.Increment(ref deletedCount);
                            break;
                        case DeleteStatus.Failed:
                            Interlocked.Increment(ref failedCount);
                            lock (errors)
                            {
                                errors.Add($"删除失败: {filePath} - {result.Error}");
                            }
                            break;
                        case DeleteStatus.Skipped:
                            Interlocked.Increment(ref skippedCount);
                            lock (warnings)
                            {
                                warnings.Add($"跳过: {filePath} - {result.Error}");
                            }
                            break;
                    }

                    // 报告进度
                    progress?.Report(new DeleteProgress
                    {
                        TotalCount = totalCount,
                        DeletedCount = deletedCount,
                        FailedCount = failedCount,
                        CurrentFile = filePath,
                        Percentage = (deletedCount + failedCount + skippedCount) * 100 / totalCount
                    });
                }
                finally
                {
                    _semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);
        }

        var result = new DeleteResult
        {
            TotalCount = totalCount,
            DeletedCount = deletedCount,
            FailedCount = failedCount,
            SkippedCount = skippedCount,
            Errors = errors,
            Warnings = warnings
        };

        _logger.LogInformation(
            "删除完成: 总数={Total}, 成功={Success}, 失败={Failed}, 跳过={Skipped}",
            totalCount, deletedCount, failedCount, skippedCount);

        return result;
    }

    /// <summary>
    /// 删除单个文件
    /// </summary>
    private async Task<SingleDeleteResult> DeleteSingleFileAsync(
        string filePath,
        DeleteOptions options,
        CancellationToken cancellationToken)
    {
        try
        {
            // 1. 检查文件是否存在
            if (!System.IO.File.Exists(filePath))
            {
                return new SingleDeleteResult
                {
                    Status = DeleteStatus.Skipped,
                    Error = "文件不存在"
                };
            }

            // 2. 检查文件是否被锁定
            if (options.SkipLockedFiles && IsFileLocked(filePath))
            {
                _logger.LogDebug("文件被锁定，跳过: {Path}", filePath);
                return new SingleDeleteResult
                {
                    Status = DeleteStatus.Skipped,
                    Error = "文件被锁定"
                };
            }

            // 3. 检查只读属性
            var fileInfo = new FileInfo(filePath);
            if (options.SkipReadOnlyFiles && fileInfo.IsReadOnly)
            {
                return new SingleDeleteResult
                {
                    Status = DeleteStatus.Skipped,
                    Error = "文件为只读"
                };
            }

            // 4. 检查隐藏属性
            if (options.SkipHiddenFiles && (fileInfo.Attributes & FileAttributes.Hidden) != 0)
            {
                return new SingleDeleteResult
                {
                    Status = DeleteStatus.Skipped,
                    Error = "文件为隐藏"
                };
            }

            // 5. 删除文件
            await Task.Run(() =>
            {
                if (options.MoveToRecycleBin)
                {
                    // 移到回收站
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(
                        filePath,
                        Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                        Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                }
                else
                {
                    // 直接删除
                    System.IO.File.Delete(filePath);
                }
            }, cancellationToken);

            return new SingleDeleteResult { Status = DeleteStatus.Success };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "删除文件失败: {Path}", filePath);
            return new SingleDeleteResult
            {
                Status = DeleteStatus.Failed,
                Error = ex.Message
            };
        }
    }

    /// <summary>
    /// 检查文件是否被锁定
    /// </summary>
    private bool IsFileLocked(string filePath)
    {
        try
        {
            using var stream = System.IO.File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 单个文件删除结果
    /// </summary>
    private class SingleDeleteResult
    {
        public DeleteStatus Status { get; set; }
        public string? Error { get; set; }
    }

    /// <summary>
    /// 删除状态
    /// </summary>
    private enum DeleteStatus
    {
        Success,
        Failed,
        Skipped
    }
}
