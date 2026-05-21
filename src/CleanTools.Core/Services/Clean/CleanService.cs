using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.Clean;

/// <summary>
/// 清理服务实现
/// </summary>
public class CleanService
{
    private readonly ILogger<CleanService> _logger;
    private readonly IFileService _fileService;

    public CleanService(
        ILogger<CleanService> logger,
        IFileService fileService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
    }

    /// <summary>
    /// 清理选中的项
    /// </summary>
    public async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items, nameof(items));
        ArgumentNullException.ThrowIfNull(options, nameof(options));

        var result = new CleanResult
        {
            Status = CleanStatus.Cleaning,
            StartTime = DateTime.Now
        };

        var itemList = items.Where(i => i.IsSelected).ToList();

        try
        {
            _logger.LogInformation("开始清理，共 {Count} 项", itemList.Count);

            var processedCount = 0;
            var freedSpace = 0L;

            foreach (var item in itemList)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    result.Status = CleanStatus.Cancelled;
                    break;
                }

                try
                {
                    // 报告进度
                    var percentage = (int)((double)processedCount / itemList.Count * 100);
                    progress?.Report(new CleanProgress
                    {
                        CurrentFile = item.Path,
                        ProcessedItems = processedCount,
                        TotalItems = itemList.Count,
                        FreedSpace = freedSpace,
                        Percentage = percentage,
                        Status = $"正在清理: {item.Name}"
                    });

                    // 执行删除
                    var deleted = await _fileService.DeleteFileAsync(item.Path, options.MoveToRecycleBin);

                    if (deleted)
                    {
                        processedCount++;
                        freedSpace += item.Size;
                        _logger.LogDebug("已清理: {Path}", item.Path);
                    }
                    else
                    {
                        result.FailedItems.Add(item);
                        _logger.LogWarning("清理失败: {Path}", item.Path);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "清理文件时出错: {Path}", item.Path);
                    result.FailedItems.Add(item);

                    if (!options.ContinueOnError)
                    {
                        throw;
                    }
                }
            }

            result.CleanedItems = processedCount;
            result.FreedSpace = freedSpace;
            result.Status = CleanStatus.Completed;
            result.Success = result.FailedItems.Count == 0;
            result.Message = $"清理完成，成功 {processedCount} 项，失败 {result.FailedItems.Count} 项，释放 {FormatSize(freedSpace)}";

            _logger.LogInformation(result.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清理失败");
            result.Status = CleanStatus.Failed;
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }
        finally
        {
            result.EndTime = DateTime.Now;
        }

        return result;
    }

    /// <summary>
    /// 检查是否可以清理
    /// </summary>
    public async Task<bool> CanCleanAsync(CleanItem item)
    {
        ArgumentNullException.ThrowIfNull(item, nameof(item));

        return await Task.Run(() =>
        {
            if (!item.CanClean)
            {
                return false;
            }

            if (!_fileService.IsSafePath(item.Path))
            {
                _logger.LogWarning("路径不安全，不能清理: {Path}", item.Path);
                return false;
            }

            return true;
        });
    }

    private static string FormatSize(long bytes)
    {
        return SDK.Helpers.SizeHelper.FormatBytes(bytes);
    }
}
