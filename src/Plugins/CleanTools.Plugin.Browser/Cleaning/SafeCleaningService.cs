using CleanTools.Plugins.Browser.Detection;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using CleanTools.SDK.Services.FileService;
using CleanTools.SDK.Services.FileService.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Cleaning;

/// <summary>
/// 安全清理服务实现
/// </summary>
public class SafeCleaningService : ISafeCleaningService
{
    private readonly IProcessChecker _processChecker;
    private readonly IBrowserDetector _browserDetector;
    private readonly IFileService? _fileService;
    private readonly IUnifiedFileService? _unifiedFileService;
    private readonly ILogger<SafeCleaningService>? _logger;

    /// <summary>
    /// 浏览器ID到分类前缀的映射
    /// </summary>
    private static readonly Dictionary<string, string> BrowserCategoryPrefixes = new()
    {
        ["chrome"] = "Chrome",
        ["edge"] = "Edge",
        ["firefox"] = "Firefox",
        ["360chrome"] = "360",
        ["qqbrowser"] = "QQ"
    };

    public SafeCleaningService(
        IProcessChecker processChecker,
        IBrowserDetector browserDetector,
        IFileService? fileService = null,
        IUnifiedFileService? unifiedFileService = null,
        ILogger<SafeCleaningService>? logger = null)
    {
        _processChecker = processChecker;
        _browserDetector = browserDetector;
        _fileService = fileService;
        _unifiedFileService = unifiedFileService;
        _logger = logger;
    }

    public async Task<SafeCleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        SafeCleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = new SafeCleanResult();
        var itemList = items.ToList();

        if (itemList.Count == 0)
        {
            result.Message = "没有需要清理的项目";
            return result;
        }

        // 预检查
        var preCheck = PreCheck(itemList);

        // 如果有浏览器在运行
        if (!preCheck.CanCleanSafely)
        {
            if (options.AutoCloseBrowsers)
            {
                // 自动关闭浏览器
                var closeResult = await CloseBrowsersAsync(
                    preCheck.RunningBrowsers,
                    options.ForceKillOnTimeout);

                result.BrowsersClosed = closeResult.AllClosed;
                result.ClosedBrowsers = closeResult.ClosedBrowsers;

                if (!closeResult.AllClosed)
                {
                    _logger?.LogWarning("部分浏览器未能关闭: {Browsers}",
                        string.Join(", ", closeResult.FailedBrowsers));

                    // 过滤掉无法清理的项目
                    var (cleanableItems, skippedItems) = FilterByRunningBrowsers(
                        itemList, closeResult.FailedBrowsers);

                    itemList = cleanableItems;
                    result.SkippedItems.AddRange(skippedItems);

                    foreach (var skipped in skippedItems)
                    {
                        result.FailureReasons[skipped.Path] = "浏览器正在运行，无法清理";
                    }
                }
            }
            else
            {
                // 不自动关闭，将受影响的项目标记为跳过
                var (cleanableItems, skippedItems) = FilterByRunningBrowsers(
                    itemList, preCheck.RunningBrowsers);

                itemList = cleanableItems;
                result.SkippedItems.AddRange(skippedItems);

                foreach (var skipped in skippedItems)
                {
                    result.FailureReasons[skipped.Path] = $"浏览器正在运行: {GetBrowserNameForItem(skipped)}";
                }

                _logger?.LogInformation("跳过 {Count} 个项目，因为浏览器正在运行",
                    skippedItems.Count);
            }
        }

        if (itemList.Count == 0)
        {
            result.Message = "所有项目都被跳过（浏览器正在运行）";
            return result;
        }

        // 执行清理
        if (_unifiedFileService != null)
        {
            await CleanWithUnifiedServiceAsync(itemList, options, result, progress, cancellationToken);
        }
        else if (_fileService != null)
        {
            await CleanWithFileServiceAsync(itemList, options, result, progress, cancellationToken);
        }
        else
        {
            await CleanDirectAsync(itemList, options, result, progress, cancellationToken);
        }

        // 生成结果消息
        result.Message = GenerateResultMessage(result);

        return result;
    }

    public PreCleanCheckResult PreCheck(IEnumerable<CleanItem> items)
    {
        var result = new PreCleanCheckResult();
        var itemList = items.ToList();

        // 提取涉及的浏览器ID
        var browserIds = ExtractBrowserIds(itemList).ToList();

        // 检查哪些浏览器正在运行
        result.RunningBrowsers = _processChecker.GetRunningBrowsers(browserIds);
        result.RunningBrowserNames = _processChecker.GetRunningBrowserNames(result.RunningBrowsers);

        // 统计受影响的清理项数量
        foreach (var browserId in result.RunningBrowsers)
        {
            var count = itemList.Count(i => GetBrowserIdForItem(i) == browserId);
            result.AffectedItemCounts[browserId] = count;
        }

        if (result.RunningBrowsers.Count > 0)
        {
            result.WarningMessage = $"以下浏览器正在运行: {string.Join(", ", result.RunningBrowserNames)}。" +
                                   $"清理这些浏览器的数据可能失败或导致数据损坏。";
        }

        return result;
    }

    public async Task<BrowserCloseResult> CloseBrowsersAsync(
        IEnumerable<string> browserIds,
        bool forceKill = false)
    {
        var result = new BrowserCloseResult();
        var timeout = TimeSpan.FromSeconds(10);

        foreach (var browserId in browserIds)
        {
            _logger?.LogInformation("尝试关闭浏览器: {BrowserId}", browserId);

            // 先尝试优雅关闭
            var closeResult = await _processChecker.RequestCloseAsync(browserId, timeout);

            if (closeResult.Success)
            {
                result.ClosedBrowsers.Add(browserId);
                _logger?.LogInformation("浏览器 {BrowserId} 已优雅关闭", browserId);
            }
            else if (forceKill && closeResult.RequiresForceKill)
            {
                // 强制终止
                var killed = _processChecker.ForceKillProcesses(browserId);
                if (killed > 0)
                {
                    result.ClosedBrowsers.Add(browserId);
                    result.UsedForceKill = true;
                    _logger?.LogWarning("浏览器 {BrowserId} 已强制终止 ({Count} 个进程)",
                        browserId, killed);
                }
                else
                {
                    result.FailedBrowsers.Add(browserId);
                }
            }
            else
            {
                result.FailedBrowsers.Add(browserId);
                _logger?.LogWarning("无法关闭浏览器 {BrowserId}: {Error}",
                    browserId, closeResult.ErrorMessage);
            }
        }

        result.AllClosed = result.FailedBrowsers.Count == 0;

        if (!result.AllClosed)
        {
            result.ErrorMessage = $"以下浏览器无法关闭: {string.Join(", ", result.FailedBrowsers)}";
        }

        return result;
    }

    /// <summary>
    /// 使用 UnifiedFileService 执行清理
    /// </summary>
    private async Task CleanWithUnifiedServiceAsync(
        List<CleanItem> items,
        SafeCleanOptions options,
        SafeCleanResult result,
        IProgress<CleanProgress>? progress,
        CancellationToken cancellationToken)
    {
        // 转换为 FileItem
        var fileItems = items.Select(ConvertToFileItem).ToList();

        var deleteOptions = new UnifiedDeleteOptions
        {
            MoveToRecycleBin = options.MoveToRecycleBin,
            MaxRetries = options.MaxRetries,
            RetryDelay = options.RetryDelay,
            ContinueOnError = options.ContinueOnError
        };

        // 创建进度适配器
        var progressAdapter = progress != null
            ? new Progress<UnifiedDeleteProgress>(p => ReportProgress(progress, p, items.Count))
            : null;

        var deleteResult = await _unifiedFileService!.DeleteAsync(
            fileItems, deleteOptions, progressAdapter, cancellationToken);

        // 转换结果
        ProcessDeleteResults(deleteResult.Results, items, result);
        result.FreedSpace = deleteResult.FreedSpace;
    }

    /// <summary>
    /// 使用 FileService 执行清理
    /// </summary>
    private async Task CleanWithFileServiceAsync(
        List<CleanItem> items,
        SafeCleanOptions options,
        SafeCleanResult result,
        IProgress<CleanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var totalItems = items.Count;
        var processedCount = 0;
        long freedSpace = 0;

        foreach (var item in items)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            // 安全检查
            if (!_fileService!.IsSafePath(item.Path))
            {
                result.SkippedItems.Add(item);
                result.FailureReasons[item.Path] = "路径被白名单保护";
                processedCount++;
                continue;
            }

            // 执行删除
            var success = await _fileService.DeleteFileAsync(item.Path, options.MoveToRecycleBin);

            if (success)
            {
                result.SuccessItems.Add(item);
                freedSpace += item.Size;
            }
            else
            {
                if (options.SkipLockedFiles)
                {
                    result.SkippedItems.Add(item);
                    result.FailureReasons[item.Path] = "文件被锁定或无法访问";
                }
                else
                {
                    result.FailedItems.Add(item);
                    result.FailureReasons[item.Path] = "删除失败";
                }
            }

            processedCount++;
            ReportProgress(progress, processedCount, totalItems, freedSpace, item.Path);
        }

        result.FreedSpace = freedSpace;
    }

    /// <summary>
    /// 直接执行清理（带安全增强）
    /// </summary>
    private async Task CleanDirectAsync(
        List<CleanItem> items,
        SafeCleanOptions options,
        SafeCleanResult result,
        IProgress<CleanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var totalItems = items.Count;
        var processedCount = 0;
        long freedSpace = 0;

        foreach (var item in items)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var deleted = false;
            Exception? lastException = null;

            // 重试循环
            for (var retry = 0; retry <= options.MaxRetries; retry++)
            {
                try
                {
                    if (File.Exists(item.Path))
                    {
                        if (options.MoveToRecycleBin)
                        {
                            MoveToRecycleBin(item.Path);
                        }
                        else
                        {
                            File.Delete(item.Path);
                        }
                        deleted = true;
                        break;
                    }
                    else if (Directory.Exists(item.Path))
                    {
                        if (options.MoveToRecycleBin)
                        {
                            MoveToRecycleBin(item.Path);
                        }
                        else
                        {
                            Directory.Delete(item.Path, recursive: true);
                        }
                        deleted = true;
                        break;
                    }
                    else
                    {
                        // 文件不存在，视为已删除
                        deleted = true;
                        break;
                    }
                }
                catch (IOException ex) when (IsFileLockedException(ex))
                {
                    lastException = ex;
                    if (retry < options.MaxRetries)
                    {
                        _logger?.LogDebug("文件被锁定，重试 ({Retry}/{MaxRetries}): {Path}",
                            retry + 1, options.MaxRetries, item.Path);
                        await Task.Delay(options.RetryDelay, cancellationToken);
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    lastException = ex;
                    _logger?.LogWarning("权限不足: {Path}", item.Path);
                    break; // 权限问题不重试
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    _logger?.LogError(ex, "删除失败: {Path}", item.Path);
                    break;
                }
            }

            if (deleted)
            {
                result.SuccessItems.Add(item);
                freedSpace += item.Size;
            }
            else if (lastException != null)
            {
                if (options.SkipLockedFiles && IsFileLockedException(lastException))
                {
                    result.SkippedItems.Add(item);
                    result.FailureReasons[item.Path] = "文件被锁定";
                }
                else
                {
                    result.FailedItems.Add(item);
                    result.FailureReasons[item.Path] = lastException.Message;
                }
            }

            processedCount++;
            ReportProgress(progress, processedCount, totalItems, freedSpace, item.Path);
        }

        result.FreedSpace = freedSpace;
    }

    /// <summary>
    /// 移动文件到回收站
    /// </summary>
    private static void MoveToRecycleBin(string path)
    {
        // 使用 SDK 的 RecycleBinHelper（如果可用）或 Shell32 API
        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(
            path,
            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
    }

    /// <summary>
    /// 检查是否为文件锁定异常
    /// </summary>
    private static bool IsFileLockedException(Exception ex)
    {
        return ex is IOException ioEx &&
               (ioEx.HResult == unchecked((int)0x80070020) || // ERROR_SHARING_VIOLATION
                ioEx.HResult == unchecked((int)0x80070021));  // ERROR_LOCK_VIOLATION
    }

    /// <summary>
    /// 从清理项中提取浏览器ID
    /// </summary>
    private IEnumerable<string> ExtractBrowserIds(IEnumerable<CleanItem> items)
    {
        var browserIds = new HashSet<string>();

        foreach (var item in items)
        {
            var browserId = GetBrowserIdForItem(item);
            if (!string.IsNullOrEmpty(browserId))
            {
                browserIds.Add(browserId);
            }
        }

        return browserIds;
    }

    /// <summary>
    /// 获取清理项对应的浏览器ID
    /// </summary>
    private static string? GetBrowserIdForItem(CleanItem item)
    {
        // 从分类或扩展数据中获取浏览器ID
        if (item.ExtendedData.TryGetValue("BrowserId", out var browserId))
        {
            return browserId?.ToString();
        }

        // 从分类名称推断
        foreach (var (id, prefix) in BrowserCategoryPrefixes)
        {
            if (item.Category?.Contains(prefix, StringComparison.OrdinalIgnoreCase) == true)
            {
                return id;
            }
        }

        return null;
    }

    /// <summary>
    /// 获取清理项对应的浏览器名称
    /// </summary>
    private string GetBrowserNameForItem(CleanItem item)
    {
        var browserId = GetBrowserIdForItem(item);
        if (browserId == null)
            return "未知浏览器";

        var browsers = _browserDetector.DetectInstalledBrowsers();
        return browsers.TryGetValue(browserId, out var info) ? info.Name : browserId;
    }

    /// <summary>
    /// 根据运行中的浏览器过滤清理项
    /// </summary>
    private static (List<CleanItem> Cleanable, List<CleanItem> Skipped) FilterByRunningBrowsers(
        List<CleanItem> items,
        IEnumerable<string> runningBrowserIds)
    {
        var runningSet = runningBrowserIds.ToHashSet();
        var cleanable = new List<CleanItem>();
        var skipped = new List<CleanItem>();

        foreach (var item in items)
        {
            var browserId = GetBrowserIdForItem(item);
            if (browserId != null && runningSet.Contains(browserId))
            {
                skipped.Add(item);
            }
            else
            {
                cleanable.Add(item);
            }
        }

        return (cleanable, skipped);
    }

    /// <summary>
    /// 将 CleanItem 转换为 FileItem
    /// </summary>
    private static FileItem ConvertToFileItem(CleanItem item)
    {
        return new FileItem
        {
            Path = item.Path,
            Name = item.Name,
            Size = item.Size,
            IsDirectory = item.Type == SDK.Enums.CleanItemType.Directory,
            LastModified = item.ModifiedTime ?? DateTime.MinValue,
            CreatedTime = item.CreatedTime ?? DateTime.MinValue,
            Category = item.Category,
            PluginId = item.PluginId,
            ExtendedData = item.ExtendedData
        };
    }

    /// <summary>
    /// 处理删除结果
    /// </summary>
    private static void ProcessDeleteResults(
        IEnumerable<DeleteItemResult> deleteResults,
        List<CleanItem> originalItems,
        SafeCleanResult result)
    {
        var itemDict = originalItems.ToDictionary(
            i => i.Path,
            StringComparer.OrdinalIgnoreCase);

        foreach (var deleteResult in deleteResults)
        {
            if (!itemDict.TryGetValue(deleteResult.Path, out var item))
                continue;

            if (deleteResult.Success)
            {
                result.SuccessItems.Add(item);
            }
            else if (deleteResult.ErrorCategory == ErrorCategory.WhitelistProtected)
            {
                result.SkippedItems.Add(item);
                result.FailureReasons[item.Path] = "路径被白名单保护";
            }
            else
            {
                result.FailedItems.Add(item);
                result.FailureReasons[item.Path] = deleteResult.ErrorMessage ?? "删除失败";
            }
        }
    }

    /// <summary>
    /// 报告清理进度
    /// </summary>
    private static void ReportProgress(
        IProgress<CleanProgress>? progress,
        int processedCount,
        int totalCount,
        long freedSpace,
        string currentPath)
    {
        progress?.Report(new CleanProgress
        {
            TotalItems = totalCount,
            ProcessedItems = processedCount,
            CurrentFile = currentPath,
            FreedSpace = freedSpace,
            Percentage = totalCount > 0 ? (int)((double)processedCount / totalCount * 100) : 0
        });
    }

    /// <summary>
    /// 从 UnifiedDeleteProgress 适配进度报告
    /// </summary>
    private static void ReportProgress(
        IProgress<CleanProgress> progress,
        UnifiedDeleteProgress unifiedProgress,
        int totalItems)
    {
        progress.Report(new CleanProgress
        {
            TotalItems = totalItems,
            ProcessedItems = unifiedProgress.ProcessedCount,
            CurrentFile = unifiedProgress.CurrentFile ?? string.Empty,
            FreedSpace = unifiedProgress.FreedSpace,
            Percentage = totalItems > 0 ? (int)((double)unifiedProgress.ProcessedCount / totalItems * 100) : 0
        });
    }

    /// <summary>
    /// 生成结果消息
    /// </summary>
    private static string GenerateResultMessage(SafeCleanResult result)
    {
        var parts = new List<string>();

        if (result.SuccessItems.Count > 0)
        {
            parts.Add($"成功清理 {result.SuccessItems.Count} 项");
        }

        if (result.FailedItems.Count > 0)
        {
            parts.Add($"失败 {result.FailedItems.Count} 项");
        }

        if (result.SkippedItems.Count > 0)
        {
            parts.Add($"跳过 {result.SkippedItems.Count} 项");
        }

        if (result.BrowsersClosed && result.ClosedBrowsers.Count > 0)
        {
            parts.Add($"已关闭浏览器: {string.Join(", ", result.ClosedBrowsers)}");
        }

        return string.Join("，", parts);
    }
}
