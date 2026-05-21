using CleanTools.SDK.Models;
using CleanTools.SDK.Services.FileService;
using CleanTools.SDK.Services.FileService.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.UI.Services;

/// <summary>
/// UnifiedFileService 辅助类 - 提供与现有 UI 的集成
/// </summary>
public class UnifiedFileServiceHelper
{
    private readonly IUnifiedFileService _fileService;
    private readonly ILogger<UnifiedFileServiceHelper>? _logger;

    public UnifiedFileServiceHelper(
        IUnifiedFileService fileService,
        ILogger<UnifiedFileServiceHelper>? logger = null)
    {
        _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
        _logger = logger;
    }

    /// <summary>
    /// 使用 UnifiedFileService 执行高性能删除
    /// </summary>
    /// <param name="items">要删除的 CleanItem 列表</param>
    /// <param name="moveToRecycleBin">是否移动到回收站</param>
    /// <param name="progress">进度报告</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>删除结果</returns>
    public async Task<CleanResult> DeleteItemsAsync(
        IEnumerable<CleanItem> items,
        bool moveToRecycleBin = true,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var itemList = items.ToList();
        var result = new CleanResult
        {
            Success = true,
            CleanedItems = 0,
            FreedSpace = 0,
            SuccessItems = new List<CleanItem>(),
            FailedItems = new List<CleanItem>()
        };

        if (itemList.Count == 0)
        {
            result.Message = "没有要删除的项目";
            return result;
        }

        _logger?.LogInformation("开始高性能删除 {Count} 个项目", itemList.Count);

        // 转换为 FileItem
        var fileItems = itemList.Select(ToFileItem).ToList();

        // 创建删除选项
        var options = new UnifiedDeleteOptions
        {
            MoveToRecycleBin = moveToRecycleBin,
            ContinueOnError = true,
            AutoElevate = true
        };

        // 创建进度适配器
        var deleteProgress = progress != null
            ? new Progress<UnifiedDeleteProgress>(p =>
            {
                progress.Report(new CleanProgress
                {
                    ProcessedItems = p.ProcessedCount,
                    TotalItems = p.TotalCount,
                    FreedSpace = p.FreedSpace,
                    Percentage = (int)p.PercentComplete,
                    CurrentFile = p.CurrentFile
                });
            })
            : null;

        try
        {
            var deleteResult = await _fileService.DeleteAsync(fileItems, options, deleteProgress, cancellationToken);

            // 转换结果
            result.CleanedItems = deleteResult.SuccessCount;
            result.FreedSpace = deleteResult.FreedSpace;
            result.Success = deleteResult.FailedCount == 0;

            // 映射成功和失败的项目
            foreach (var itemResult in deleteResult.Results)
            {
                var originalItem = itemList.FirstOrDefault(i =>
                    i.Path.Equals(itemResult.Path, StringComparison.OrdinalIgnoreCase));

                if (originalItem != null)
                {
                    if (itemResult.Success)
                    {
                        result.SuccessItems.Add(originalItem);
                    }
                    else
                    {
                        result.FailedItems.Add(originalItem);
                    }
                }
            }

            // 生成消息
            if (deleteResult.FailedCount > 0)
            {
                var errorSummary = string.Join(", ",
                    deleteResult.ErrorsByCategory.Select(kv => $"{kv.Key}: {kv.Value.Count}"));
                result.Message = $"删除完成，成功 {deleteResult.SuccessCount} 项，失败 {deleteResult.FailedCount} 项 ({errorSummary})";
            }
            else
            {
                result.Message = $"删除完成，成功 {deleteResult.SuccessCount} 项";
            }

            _logger?.LogInformation("高性能删除完成: {Message}", result.Message);
        }
        catch (OperationCanceledException)
        {
            result.Success = false;
            result.Message = "删除操作被取消";
            _logger?.LogInformation("删除操作被取消");
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"删除失败: {ex.Message}";
            result.FailedItems = itemList;
            _logger?.LogError(ex, "高性能删除失败");
        }

        return result;
    }

    /// <summary>
    /// 使用 UnifiedFileService 执行高性能扫描
    /// </summary>
    /// <param name="paths">要扫描的目录路径</param>
    /// <param name="progress">进度报告</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>扫描摘要</returns>
    public async Task<ScanSummary> ScanDirectoriesAsync(
        IEnumerable<string> paths,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var options = new UnifiedScanOptions
        {
            IncludeSubdirectories = true,
            SkipSystemJunctions = true,
            BatchSize = 100,
            ProgressReportInterval = 50
        };

        // 创建进度适配器
        var scanProgress = progress != null
            ? new Progress<UnifiedScanProgress>(p =>
            {
                progress.Report(new ScanProgress
                {
                    Status = $"正在扫描: {p.CurrentDirectory}",
                    Percentage = (int)(p.PercentComplete ?? 0),
                    CurrentFile = p.CurrentFile,
                    CurrentPath = p.CurrentDirectory
                });
            })
            : null;

        return await _fileService.ScanWithSummaryAsync(paths, options, scanProgress, cancellationToken);
    }

    /// <summary>
    /// 检查路径是否安全
    /// </summary>
    public bool IsSafePath(string path)
    {
        return _fileService.IsSafePath(path);
    }

    /// <summary>
    /// 检查路径是否需要管理员权限
    /// </summary>
    public bool RequiresElevation(string path)
    {
        return _fileService.RequiresElevation(path);
    }

    /// <summary>
    /// 将 CleanItem 转换为 FileItem
    /// </summary>
    private static FileItem ToFileItem(CleanItem cleanItem)
    {
        return new FileItem
        {
            Path = cleanItem.Path,
            Name = cleanItem.Name,
            Size = cleanItem.Size,
            IsDirectory = cleanItem.Type == SDK.Enums.CleanItemType.Directory,
            LastModified = cleanItem.ModifiedTime ?? DateTime.MinValue,
            Category = cleanItem.Category,
            PluginId = cleanItem.PluginId
        };
    }
}
