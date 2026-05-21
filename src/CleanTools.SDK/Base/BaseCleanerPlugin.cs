using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Interfaces;
using CleanTools.SDK.Models;
using CleanTools.SDK.Services.FileService;
using CleanTools.SDK.Services.FileService.Models;

namespace CleanTools.SDK.Base;

/// <summary>
/// 清理插件基类 - 提供默认实现
/// 所有插件应继承此基类以获得统一的行为
/// </summary>
public abstract class BaseCleanerPlugin : ICleanerPlugin
{
    /// <summary>
    /// 插件上下文
    /// </summary>
    protected IPluginContext? Context { get; private set; }

    /// <summary>
    /// 从 plugin.json 加载的清理项定义
    /// 子类可以在 InitializeAsync 中修改此列表
    /// </summary>
    protected List<CleanItemDefinition> CleanItems { get; set; } = new();

    /// <summary>
    /// 插件信息
    /// </summary>
    public abstract PluginInfo Info { get; }

    /// <summary>
    /// 初始化插件
    /// 自动从 manifest 加载 CleanItems
    /// </summary>
    public virtual Task InitializeAsync(IPluginContext context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
        
        // 自动从 manifest 加载 CleanItems
        if (context.Manifest.CleanItems != null && context.Manifest.CleanItems.Count > 0)
        {
            CleanItems = context.Manifest.CleanItems;
        }
        
        return Task.CompletedTask;
    }

    /// <summary>
    /// 检查是否支持
    /// </summary>
    public virtual Task<bool> IsSupportedAsync()
    {
        return Task.FromResult(true);
    }
    
    /// <summary>
    /// 获取插件的清理项定义
    /// 返回从 plugin.json 加载的 CleanItems
    /// </summary>
    public virtual List<CleanItemDefinition> GetCleanItems()
    {
        return CleanItems;
    }
    
    /// <summary>
    /// 获取插件的参数配置
    /// 默认返回null，子类可以重写此方法提供参数配置
    /// </summary>
    public virtual PluginParameters? GetParameters()
    {
        return null;
    }

    /// <summary>
    /// 扫描可清理项 - 返回结构化结果
    /// </summary>
    public abstract Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 执行清理
    /// </summary>
    public abstract Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取配置界面
    /// </summary>
    public virtual object? GetConfigurationUI()
    {
        return null;
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public virtual ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// 确保已初始化
    /// </summary>
    protected void EnsureInitialized()
    {
        if (Context == null)
        {
            throw new InvalidOperationException("插件尚未初始化，请先调用 InitializeAsync 方法");
        }
    }

    /// <summary>
    /// 报告扫描进度
    /// </summary>
    protected void ReportScanProgress(
        IProgress<ScanProgress>? progress,
        string status,
        int percentage = 0,
        string currentFile = "")
    {
        progress?.Report(new ScanProgress
        {
            Status = status,
            Percentage = percentage,
            CurrentFile = currentFile
        });
    }

    /// <summary>
    /// 报告清理进度
    /// </summary>
    protected void ReportCleanProgress(
        IProgress<CleanProgress>? progress,
        int processedItems,
        int totalItems,
        long freedSpace = 0,
        string currentFile = "")
    {
        var percentage = totalItems > 0 ? (int)((double)processedItems / totalItems * 100) : 0;

        progress?.Report(new CleanProgress
        {
            ProcessedItems = processedItems,
            TotalItems = totalItems,
            FreedSpace = freedSpace,
            Percentage = percentage,
            CurrentFile = currentFile
        });
    }

    /// <summary>
    /// 获取管理员删除服务
    /// </summary>
    protected IAdminDeleteService? GetAdminDeleteService()
    {
        return Context?.GetService<IAdminDeleteService>();
    }

    /// <summary>
    /// 使用管理员权限删除文件或目录
    /// 如果管理员服务不可用，则回退到普通删除
    /// </summary>
    protected async Task<(bool success, string? error)> DeleteWithAdminAsync(string path, bool moveToRecycleBin = true)
    {
        var adminService = GetAdminDeleteService();
        
        // 尝试使用管理员服务
        if (adminService != null)
        {
            try
            {
                var success = await adminService.DeleteSingleAsync(path, moveToRecycleBin);
                if (success)
                {
                    return (true, null);
                }
            }
            catch
            {
                // 管理员服务失败，回退到普通删除
            }
        }

        // 回退到普通删除
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
                return (true, null);
            }
            else if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
                return (true, null);
            }
            return (false, "文件或目录不存在");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// 批量使用管理员权限删除
    /// </summary>
    protected async Task<AdminDeleteResult> DeleteBatchWithAdminAsync(
        IEnumerable<string> paths, 
        bool moveToRecycleBin = true)
    {
        var adminService = GetAdminDeleteService();
        
        if (adminService != null)
        {
            try
            {
                return await adminService.DeleteAsync(paths, moveToRecycleBin);
            }
            catch
            {
                // 管理员服务失败，回退到普通删除
            }
        }

        // 回退到普通删除
        var result = new AdminDeleteResult { Success = true };
        foreach (var path in paths)
        {
            var itemResult = new AdminDeleteItemResult { Path = path };
            try
            {
                if (File.Exists(path))
                {
                    var size = new FileInfo(path).Length;
                    File.Delete(path);
                    itemResult.Success = true;
                    itemResult.Size = size;
                    result.DeletedCount++;
                    result.FreedSpace += size;
                }
                else if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                    itemResult.Success = true;
                    result.DeletedCount++;
                }
                else
                {
                    itemResult.Success = false;
                    itemResult.ErrorMessage = "文件或目录不存在";
                    result.FailedCount++;
                }
            }
            catch (Exception ex)
            {
                itemResult.Success = false;
                itemResult.ErrorMessage = ex.Message;
                result.FailedCount++;
                result.Success = false;
            }
            result.Results.Add(itemResult);
        }
        return result;
    }

    #region UnifiedFileService 辅助方法

    /// <summary>
    /// 获取统一文件服务
    /// </summary>
    protected IUnifiedFileService? GetFileService()
    {
        return Context?.GetService<IUnifiedFileService>();
    }

    /// <summary>
    /// 使用统一文件服务扫描目录
    /// </summary>
    /// <param name="paths">要扫描的目录路径</param>
    /// <param name="options">扫描选项</param>
    /// <param name="progress">进度报告</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>扫描摘要</returns>
    protected async Task<ScanSummary> ScanFilesAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions? options = null,
        IProgress<UnifiedScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var fileService = GetFileService();
        if (fileService != null)
        {
            return await fileService.ScanWithSummaryAsync(paths, options, progress, cancellationToken);
        }

        // 回退到简单扫描
        return await FallbackScanAsync(paths, options, cancellationToken);
    }

    /// <summary>
    /// 使用统一文件服务流式扫描目录
    /// </summary>
    protected IAsyncEnumerable<ScanBatch> ScanFilesStreamAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var fileService = GetFileService();
        if (fileService != null)
        {
            return fileService.ScanAsync(paths, options, cancellationToken);
        }

        // 回退到空枚举
        return EmptyScanBatchEnumerable();
    }

    /// <summary>
    /// 使用统一文件服务删除文件
    /// </summary>
    /// <param name="items">要删除的文件项</param>
    /// <param name="options">删除选项</param>
    /// <param name="progress">进度报告</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>删除结果</returns>
    protected async Task<UnifiedDeleteResult> DeleteFilesAsync(
        IEnumerable<FileItem> items,
        UnifiedDeleteOptions? options = null,
        IProgress<UnifiedDeleteProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var fileService = GetFileService();
        if (fileService != null)
        {
            return await fileService.DeleteAsync(items, options, progress, cancellationToken);
        }

        // 回退到简单删除
        return await FallbackDeleteAsync(items, options, cancellationToken);
    }

    /// <summary>
    /// 使用统一文件服务删除单个文件
    /// </summary>
    protected async Task<DeleteItemResult> DeleteSingleFileAsync(
        string path,
        UnifiedDeleteOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var fileService = GetFileService();
        if (fileService != null)
        {
            return await fileService.DeleteSingleAsync(path, options, cancellationToken);
        }

        // 回退到简单删除
        return await FallbackDeleteSingleAsync(path, options?.MoveToRecycleBin ?? true);
    }

    /// <summary>
    /// 检查路径是否安全（不在白名单中）
    /// </summary>
    protected bool IsPathSafe(string path)
    {
        var fileService = GetFileService();
        return fileService?.IsSafePath(path) ?? true;
    }

    /// <summary>
    /// 检查路径是否需要管理员权限
    /// </summary>
    protected bool PathRequiresElevation(string path)
    {
        var fileService = GetFileService();
        return fileService?.RequiresElevation(path) ?? false;
    }

    /// <summary>
    /// 将 CleanItem 转换为 FileItem
    /// </summary>
    protected static FileItem ToFileItem(CleanItem cleanItem)
    {
        return new FileItem
        {
            Path = cleanItem.Path,
            Name = cleanItem.Name,
            Size = cleanItem.Size,
            IsDirectory = cleanItem.Type == Enums.CleanItemType.Directory,
            LastModified = cleanItem.ModifiedTime ?? DateTime.MinValue,
            Category = cleanItem.Category,
            PluginId = cleanItem.PluginId
        };
    }

    /// <summary>
    /// 将 FileItem 转换为 CleanItem
    /// </summary>
    protected static CleanItem ToCleanItem(FileItem fileItem, string pluginId)
    {
        return new CleanItem
        {
            Path = fileItem.Path,
            Name = fileItem.Name,
            Size = fileItem.Size,
            Type = fileItem.IsDirectory ? Enums.CleanItemType.Directory : Enums.CleanItemType.File,
            ModifiedTime = fileItem.LastModified,
            Category = fileItem.Category,
            PluginId = pluginId,
            CanClean = !fileItem.IsWhitelisted
        };
    }

    /// <summary>
    /// 回退扫描实现
    /// </summary>
    private async Task<ScanSummary> FallbackScanAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions? options,
        CancellationToken cancellationToken)
    {
        var summary = new ScanSummary { StartTime = DateTime.Now };

        foreach (var path in paths)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            if (!Directory.Exists(path))
                continue;

            try
            {
                var files = Directory.EnumerateFiles(path, "*", new EnumerationOptions
                {
                    IgnoreInaccessible = true,
                    RecurseSubdirectories = options?.IncludeSubdirectories ?? true
                });

                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        var info = new FileInfo(file);
                        summary.TotalFileCount++;
                        summary.TotalSize += info.Length;
                    }
                    catch
                    {
                        // 忽略无法访问的文件
                    }
                }
            }
            catch
            {
                summary.SkippedDirectoryCount++;
            }
        }

        summary.EndTime = DateTime.Now;
        summary.Success = true;
        return summary;
    }

    /// <summary>
    /// 回退删除实现
    /// </summary>
    private async Task<UnifiedDeleteResult> FallbackDeleteAsync(
        IEnumerable<FileItem> items,
        UnifiedDeleteOptions? options,
        CancellationToken cancellationToken)
    {
        var result = new UnifiedDeleteResult { StartTime = DateTime.Now };
        var moveToRecycleBin = options?.MoveToRecycleBin ?? true;

        foreach (var item in items)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            result.TotalCount++;
            var itemResult = await FallbackDeleteSingleAsync(item.Path, moveToRecycleBin);
            result.Results.Add(itemResult);

            if (itemResult.Success)
            {
                result.SuccessCount++;
                result.FreedSpace += item.Size;
            }
            else
            {
                result.FailedCount++;
            }
        }

        result.EndTime = DateTime.Now;
        return result;
    }

    /// <summary>
    /// 回退单文件删除实现
    /// </summary>
    private async Task<DeleteItemResult> FallbackDeleteSingleAsync(string path, bool moveToRecycleBin)
    {
        var result = new DeleteItemResult { Path = path };

        try
        {
            if (File.Exists(path))
            {
                result.Size = new FileInfo(path).Length;
                if (moveToRecycleBin)
                {
                    Services.FileService.Internal.RecycleBinHelper.MoveToRecycleBin(path);
                }
                else
                {
                    File.Delete(path);
                }
                result.Success = true;
            }
            else if (Directory.Exists(path))
            {
                if (moveToRecycleBin)
                {
                    Services.FileService.Internal.RecycleBinHelper.MoveToRecycleBin(path);
                }
                else
                {
                    Directory.Delete(path, true);
                }
                result.Success = true;
            }
            else
            {
                result.ErrorCategory = ErrorCategory.FileNotFound;
                result.ErrorMessage = "File or directory not found";
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            result.ErrorCategory = ErrorCategory.PermissionDenied;
            result.ErrorMessage = ex.Message;
        }
        catch (IOException ex)
        {
            result.ErrorCategory = ErrorCategory.FileInUse;
            result.ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            result.ErrorCategory = ErrorCategory.Unknown;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    /// <summary>
    /// 返回空的 ScanBatch 异步枚举
    /// </summary>
    private static async IAsyncEnumerable<ScanBatch> EmptyScanBatchEnumerable()
    {
        await Task.CompletedTask;
        yield break;
    }

    #endregion
}
