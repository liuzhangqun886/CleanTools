using System.Runtime.CompilerServices;
using CleanTools.SDK.Interfaces;
using CleanTools.SDK.Services.FileService.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.SDK.Services.FileService.Internal;

/// <summary>
/// 批量删除器 - 高性能批量删除文件
/// </summary>
internal class BatchDeleter
{
    private readonly IAdminDeleteService? _adminService;
    private readonly PermissionChecker _permissionChecker;
    private readonly ILogger? _logger;

    public BatchDeleter(
        PermissionChecker permissionChecker,
        IAdminDeleteService? adminService = null,
        ILogger? logger = null)
    {
        _permissionChecker = permissionChecker;
        _adminService = adminService;
        _logger = logger;
    }

    /// <summary>
    /// 批量删除文件
    /// </summary>
    public async Task<UnifiedDeleteResult> DeleteAsync(
        IEnumerable<FileItem> items,
        UnifiedDeleteOptions options,
        IProgress<UnifiedDeleteProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = new UnifiedDeleteResult { StartTime = DateTime.Now };
        var itemList = items.ToList();
        result.TotalCount = itemList.Count;

        if (itemList.Count == 0)
        {
            result.EndTime = DateTime.Now;
            return result;
        }

        // 动态调整批次大小
        var batchSize = UnifiedDeleteOptions.CalculateBatchSize(itemList.Count);

        // 检测驱动器类型并调整并行度
        var firstPath = itemList.First().Path;
        var driveType = _permissionChecker.DetectDriveType(firstPath);
        var parallelism = options.MaxParallelism > 0
            ? options.MaxParallelism
            : UnifiedDeleteOptions.CalculateParallelism(driveType);

        // 分离普通文件和需要提权的文件
        var (normalFiles, adminFiles) = _permissionChecker.SeparateByPermission(itemList);

        var progressData = new UnifiedDeleteProgress
        {
            TotalCount = itemList.Count,
            TotalBatches = (int)Math.Ceiling((double)itemList.Count / batchSize)
        };

        // 并行处理普通文件和管理员文件
        var normalTask = DeleteNormalFilesAsync(normalFiles, options, batchSize, parallelism, progressData, progress, cancellationToken);
        var adminTask = options.AutoElevate && adminFiles.Count > 0
            ? DeleteAdminFilesAsync(adminFiles, options, progressData, progress, cancellationToken)
            : Task.FromResult(new List<DeleteItemResult>());

        await Task.WhenAll(normalTask, adminTask);

        // 合并结果
        var normalResults = await normalTask;
        var adminResults = await adminTask;

        result.Results.AddRange(normalResults);
        result.Results.AddRange(adminResults);

        foreach (var itemResult in result.Results)
        {
            if (itemResult.Success)
            {
                result.SuccessCount++;
                result.FreedSpace += itemResult.Size;
                if (itemResult.UsedElevation)
                    result.ElevatedDeleteCount++;
            }
            else if (itemResult.ErrorCategory == ErrorCategory.WhitelistProtected)
            {
                result.SkippedCount++;
                result.AddError(ErrorCategory.WhitelistProtected, itemResult.Path);
            }
            else
            {
                result.FailedCount++;
                if (itemResult.ErrorCategory.HasValue)
                {
                    result.AddError(itemResult.ErrorCategory.Value, itemResult.Path);
                }
            }
        }

        result.EndTime = DateTime.Now;
        return result;
    }

    /// <summary>
    /// 流式批量删除
    /// </summary>
    public async IAsyncEnumerable<BatchDeleteResult> DeleteBatchAsync(
        IEnumerable<FileItem> items,
        UnifiedDeleteOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var itemList = items.ToList();
        if (itemList.Count == 0)
            yield break;

        var batchSize = UnifiedDeleteOptions.CalculateBatchSize(itemList.Count);
        var batches = itemList.Chunk(batchSize).ToList();

        var cumulativeSuccess = 0;
        var cumulativeFailed = 0;
        long cumulativeFreed = 0;

        for (int i = 0; i < batches.Count; i++)
        {
            if (cancellationToken.IsCancellationRequested)
                yield break;

            var batch = batches[i];
            var batchResult = new BatchDeleteResult
            {
                BatchNumber = i + 1,
                BatchCount = batch.Length,
                IsLastBatch = i == batches.Count - 1
            };

            foreach (var item in batch)
            {
                var itemResult = await DeleteSingleFileAsync(item, options, cancellationToken);
                batchResult.Results.Add(itemResult);

                if (itemResult.Success)
                {
                    batchResult.SuccessCount++;
                    batchResult.FreedSpace += itemResult.Size;
                }
                else if (itemResult.ErrorCategory == ErrorCategory.WhitelistProtected)
                {
                    batchResult.SkippedCount++;
                }
                else
                {
                    batchResult.FailedCount++;
                }
            }

            cumulativeSuccess += batchResult.SuccessCount;
            cumulativeFailed += batchResult.FailedCount;
            cumulativeFreed += batchResult.FreedSpace;

            batchResult.CumulativeSuccessCount = cumulativeSuccess;
            batchResult.CumulativeFailedCount = cumulativeFailed;
            batchResult.CumulativeFreedSpace = cumulativeFreed;

            yield return batchResult;
        }
    }

    /// <summary>
    /// 删除单个文件
    /// </summary>
    public async Task<DeleteItemResult> DeleteSingleFileAsync(
        FileItem item,
        UnifiedDeleteOptions options,
        CancellationToken cancellationToken = default)
    {
        var result = new DeleteItemResult
        {
            Path = item.Path,
            Size = item.Size
        };

        // 检查白名单
        if (item.IsWhitelisted || !_permissionChecker.IsSafePath(item.Path))
        {
            result.Success = false;
            result.ErrorCategory = ErrorCategory.WhitelistProtected;
            result.ErrorMessage = "File is protected by whitelist";
            return result;
        }

        // 尝试普通删除
        var deleted = await TryDeleteWithRetryAsync(item.Path, options, result, cancellationToken);

        if (deleted)
        {
            result.Success = true;
            return result;
        }

        // 如果普通删除失败且是权限问题，尝试管理员删除
        if (result.ErrorCategory == ErrorCategory.PermissionDenied && options.AutoElevate && _adminService != null)
        {
            try
            {
                var adminResult = await _adminService.DeleteSingleAsync(item.Path, options.MoveToRecycleBin);
                if (adminResult)
                {
                    result.Success = true;
                    result.UsedElevation = true;
                    result.ErrorCategory = null;
                    result.ErrorMessage = null;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Admin delete failed for: {Path}", item.Path);
            }
        }

        return result;
    }

    /// <summary>
    /// 删除普通文件（并行）
    /// </summary>
    private async Task<List<DeleteItemResult>> DeleteNormalFilesAsync(
        List<FileItem> files,
        UnifiedDeleteOptions options,
        int batchSize,
        int parallelism,
        UnifiedDeleteProgress progressData,
        IProgress<UnifiedDeleteProgress>? progress,
        CancellationToken cancellationToken)
    {
        var results = new List<DeleteItemResult>();
        var processedCount = 0;
        var lockObj = new object();

        await Parallel.ForEachAsync(
            files,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = parallelism,
                CancellationToken = cancellationToken
            },
            async (item, ct) =>
            {
                var result = await DeleteSingleFileAsync(item, options, ct);

                lock (lockObj)
                {
                    results.Add(result);
                    processedCount++;

                    if (progress != null && processedCount % options.ProgressReportInterval == 0)
                    {
                        progressData.ProcessedCount = processedCount;
                        progressData.SuccessCount = results.Count(r => r.Success);
                        progressData.FailedCount = results.Count(r => !r.Success && r.ErrorCategory != ErrorCategory.WhitelistProtected);
                        progressData.FreedSpace = results.Where(r => r.Success).Sum(r => r.Size);
                        progressData.CurrentFile = item.Path;
                        progress.Report(progressData);
                    }
                }
            });

        return results;
    }

    /// <summary>
    /// 删除需要管理员权限的文件（批量）
    /// </summary>
    private async Task<List<DeleteItemResult>> DeleteAdminFilesAsync(
        List<FileItem> files,
        UnifiedDeleteOptions options,
        UnifiedDeleteProgress progressData,
        IProgress<UnifiedDeleteProgress>? progress,
        CancellationToken cancellationToken)
    {
        var results = new List<DeleteItemResult>();

        if (_adminService == null || files.Count == 0)
            return results;

        try
        {
            // 检查管理员服务是否可用
            if (!await _adminService.IsAvailableAsync())
            {
                foreach (var file in files)
                {
                    results.Add(new DeleteItemResult
                    {
                        Path = file.Path,
                        Size = file.Size,
                        Success = false,
                        ErrorCategory = ErrorCategory.PermissionDenied,
                        ErrorMessage = "Admin service is not available"
                    });
                }
                return results;
            }

            // 批量删除
            var paths = files.Select(f => f.Path).ToList();
            var adminResult = await _adminService.DeleteAsync(paths, options.MoveToRecycleBin);

            // 转换结果
            foreach (var itemResult in adminResult.Results)
            {
                var file = files.FirstOrDefault(f => f.Path.Equals(itemResult.Path, StringComparison.OrdinalIgnoreCase));
                results.Add(new DeleteItemResult
                {
                    Path = itemResult.Path,
                    Size = file?.Size ?? itemResult.Size,
                    Success = itemResult.Success,
                    UsedElevation = true,
                    ErrorCategory = itemResult.Success ? null : ErrorCategory.PermissionDenied,
                    ErrorMessage = itemResult.ErrorMessage
                });
            }

            // 报告进度
            if (progress != null)
            {
                progressData.IsElevated = true;
                progress.Report(progressData);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during admin batch delete");

            foreach (var file in files)
            {
                results.Add(new DeleteItemResult
                {
                    Path = file.Path,
                    Size = file.Size,
                    Success = false,
                    ErrorCategory = ErrorCategory.Unknown,
                    ErrorMessage = ex.Message
                });
            }
        }

        return results;
    }

    /// <summary>
    /// 带重试的删除
    /// </summary>
    private async Task<bool> TryDeleteWithRetryAsync(
        string path,
        UnifiedDeleteOptions options,
        DeleteItemResult result,
        CancellationToken cancellationToken)
    {
        for (int retry = 0; retry <= options.MaxRetries; retry++)
        {
            if (cancellationToken.IsCancellationRequested)
                return false;

            try
            {
                if (File.Exists(path))
                {
                    if (options.MoveToRecycleBin)
                    {
                        RecycleBinHelper.MoveToRecycleBin(path);
                    }
                    else
                    {
                        File.Delete(path);
                    }
                    return true;
                }
                else if (Directory.Exists(path))
                {
                    if (options.MoveToRecycleBin)
                    {
                        RecycleBinHelper.MoveToRecycleBin(path);
                    }
                    else
                    {
                        Directory.Delete(path, true);
                    }
                    return true;
                }
                else
                {
                    result.ErrorCategory = ErrorCategory.FileNotFound;
                    result.ErrorMessage = "File or directory not found";
                    return false;
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                result.ErrorCategory = ErrorCategory.PermissionDenied;
                result.ErrorMessage = ex.Message;
                result.RetryCount = retry;
                // 权限错误不重试
                return false;
            }
            catch (IOException ex) when (ex.HResult == unchecked((int)0x80070020)) // ERROR_SHARING_VIOLATION
            {
                result.ErrorCategory = ErrorCategory.FileInUse;
                result.ErrorMessage = ex.Message;
                result.RetryCount = retry;

                if (retry < options.MaxRetries)
                {
                    await Task.Delay(options.RetryDelay, cancellationToken);
                    continue;
                }
                return false;
            }
            catch (PathTooLongException ex)
            {
                result.ErrorCategory = ErrorCategory.PathTooLong;
                result.ErrorMessage = ex.Message;
                return false;
            }
            catch (FileNotFoundException)
            {
                result.ErrorCategory = ErrorCategory.FileNotFound;
                result.ErrorMessage = "File not found";
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                result.ErrorCategory = ErrorCategory.FileNotFound;
                result.ErrorMessage = "Directory not found";
                return false;
            }
            catch (Exception ex)
            {
                result.ErrorCategory = ErrorCategory.Unknown;
                result.ErrorMessage = ex.Message;
                _logger?.LogWarning(ex, "Unexpected error deleting: {Path}", path);
                return false;
            }
        }

        return false;
    }
}
