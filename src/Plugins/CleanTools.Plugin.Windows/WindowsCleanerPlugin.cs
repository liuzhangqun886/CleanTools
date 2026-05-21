using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using CleanTools.SDK.Services.FileService;
using CleanTools.SDK.Services.FileService.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Windows;

/// <summary>
/// Windows 清理插件 - 统一清理系统垃圾文件
/// 包含：临时文件、日志文件、缩略图缓存、预读文件
/// </summary>
public class WindowsCleanerPlugin : BaseCleanerPlugin
{
    private readonly ILogger<WindowsCleanerPlugin> _logger;
    private IEverythingService? _everythingService;

    public WindowsCleanerPlugin(ILogger<WindowsCleanerPlugin> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.windows",
        Name = "Windows 清理",
        Category = "系统清理",
        Description = "清理 Windows 系统垃圾文件，包括临时文件、日志、缩略图缓存和预读文件",
        Icon = "Windows"
    };

    public override async Task InitializeAsync(IPluginContext context)
    {
        await base.InitializeAsync(context);
        _everythingService = context.GetService<IEverythingService>();
        _logger.LogInformation("Windows 清理插件初始化完成，加载了 {Count} 个清理项", CleanItems.Count);
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        if (_everythingService == null)
        {
            _logger.LogError("Everything 服务未初始化");
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = false,
                ErrorMessage = "Everything 服务未初始化",
                Groups = new List<ScanResultGroup>()
            };
        }

        var groups = new List<ScanResultGroup>();
        _logger.LogInformation("开始扫描 Windows 系统垃圾文件");

        try
        {
            foreach (var cleanItem in CleanItems.Where(i => i.Enabled || i.SubItems.Any(s => s.Enabled)))
            {
                foreach (var subItem in cleanItem.SubItems.Where(s => s.Enabled))
                {
                    var categoryName = $"{cleanItem.Name} - {subItem.Name}";
                    var allItems = new List<CleanItem>();

                    foreach (var pathTemplate in subItem.Paths)
                    {
                        var path = Environment.ExpandEnvironmentVariables(pathTemplate);
                        
                        try
                        {
                            var items = await ScanPathAsync(path, categoryName, subItem.Patterns, cancellationToken);
                            allItems.AddRange(items);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "扫描路径失败: {Path}", path);
                        }
                    }

                    if (allItems.Count > 0)
                    {
                        groups.Add(new ScanResultGroup
                        {
                            Name = categoryName,
                            Description = subItem.Description,
                            Items = allItems
                        });
                        _logger.LogInformation("找到 {Count} 个文件: {Category}", allItems.Count, categoryName);
                    }
                }
            }

            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = true,
                Groups = groups
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "扫描 Windows 系统垃圾文件失败");
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = false,
                ErrorMessage = $"扫描失败: {ex.Message}",
                Groups = groups
            };
        }
    }


    private async Task<List<CleanItem>> ScanPathAsync(
        string path, 
        string category, 
        List<string>? patterns,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();

        if (_everythingService == null)
            return items;

        try
        {
            // 构建 Everything 查询
            var query = $"path:\"{path}\"";
            
            // 如果有特定模式，添加到查询
            if (patterns != null && patterns.Count > 0 && !patterns.Contains("*"))
            {
                var patternQuery = string.Join(" | ", patterns.Select(p => $"ext:{p.TrimStart('*', '.')}"));
                query = $"({query}) ({patternQuery})";
            }

            var results = await _everythingService.SearchAsync(query, cancellationToken);

            foreach (var result in results.Where(r => !r.IsFolder && r.Size > 0))
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                // 如果有模式限制，检查文件是否匹配
                if (patterns != null && patterns.Count > 0 && !patterns.Contains("*"))
                {
                    var matchesPattern = patterns.Any(p => 
                        MatchesPattern(result.Name, p));
                    if (!matchesPattern)
                        continue;
                }

                items.Add(new CleanItem
                {
                    PluginId = Info.Id,
                    Name = result.Name,
                    Path = result.FullPath,
                    Size = result.Size,
                    Type = CleanItemType.File,
                    Category = category,
                    Description = $"系统文件: {result.Name}",
                    Risk = RiskLevel.Low
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描路径失败: {Path}", path);
        }

        return items;
    }

    private static bool MatchesPattern(string fileName, string pattern)
    {
        if (pattern == "*") return true;
        
        // 简单的通配符匹配
        if (pattern.StartsWith("*."))
        {
            var ext = pattern.Substring(1); // 包含点
            return fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase);
        }
        
        if (pattern.EndsWith("*"))
        {
            var prefix = pattern.TrimEnd('*');
            return fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }
        
        if (pattern.Contains("*"))
        {
            var parts = pattern.Split('*');
            if (parts.Length == 2)
            {
                return fileName.StartsWith(parts[0], StringComparison.OrdinalIgnoreCase) &&
                       fileName.EndsWith(parts[1], StringComparison.OrdinalIgnoreCase);
            }
        }
        
        return fileName.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }

    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var itemList = items.ToList();
        var totalCount = itemList.Count;
        var successItems = new List<CleanItem>();
        var failedItems = new List<CleanItem>();
        var failureReasons = new Dictionary<string, string>();

        _logger.LogInformation("开始清理 {Count} 个项目（使用 UnifiedFileService）", totalCount);

        // 尝试使用 UnifiedFileService 高性能删除
        var fileService = GetFileService();
        if (fileService != null)
        {
            // 转换为 FileItem
            var fileItems = itemList.Select(ToFileItem).ToList();

            // 创建删除选项
            var deleteOptions = new UnifiedDeleteOptions
            {
                MoveToRecycleBin = options.MoveToRecycleBin,
                ContinueOnError = true,
                AutoElevate = true
            };

            // 创建进度适配器
            var deleteProgress = progress != null
                ? new Progress<UnifiedDeleteProgress>(p =>
                {
                    ReportCleanProgress(progress, p.ProcessedCount, p.TotalCount, p.FreedSpace, p.CurrentFile);
                })
                : null;

            var deleteResult = await fileService.DeleteAsync(fileItems, deleteOptions, deleteProgress, cancellationToken);

            // 处理结果
            foreach (var itemResult in deleteResult.Results)
            {
                var originalItem = itemList.FirstOrDefault(i =>
                    i.Path.Equals(itemResult.Path, StringComparison.OrdinalIgnoreCase));

                if (originalItem != null)
                {
                    if (itemResult.Success)
                    {
                        successItems.Add(originalItem);
                    }
                    else
                    {
                        failedItems.Add(originalItem);
                        failureReasons[originalItem.Path] = itemResult.ErrorMessage ?? "未知错误";
                        _logger.LogWarning("删除失败: {Path} - {Error}", originalItem.Path, itemResult.ErrorMessage);
                    }
                }
            }

            _logger.LogInformation("清理完成，成功 {Success}，失败 {Failed}", deleteResult.SuccessCount, deleteResult.FailedCount);

            return new CleanResult
            {
                Success = deleteResult.FailedCount == 0,
                FreedSpace = deleteResult.FreedSpace,
                CleanedItems = deleteResult.SuccessCount,
                TotalItems = totalCount,
                SuccessItems = successItems,
                FailedItems = failedItems,
                FailureReasons = failureReasons,
                Status = deleteResult.SuccessCount > 0 ? CleanStatus.Completed : CleanStatus.Failed,
                Message = $"清理完成：成功{deleteResult.SuccessCount}个，失败{deleteResult.FailedCount}个"
            };
        }

        // 回退到旧方法
        _logger.LogInformation("UnifiedFileService 不可用，使用旧方法删除");
        var paths = itemList.Select(i => i.Path).ToList();
        var adminResult = await DeleteBatchWithAdminAsync(paths, options.MoveToRecycleBin);

        var deletedCount = 0;
        var totalSize = 0L;

        foreach (var item in itemList)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var itemResult = adminResult.Results.FirstOrDefault(r => r.Path == item.Path);
            if (itemResult != null && itemResult.Success)
            {
                deletedCount++;
                totalSize += item.Size;
                successItems.Add(item);
            }
            else
            {
                failedItems.Add(item);
                failureReasons[item.Path] = itemResult?.ErrorMessage ?? "未知错误";
            }

            ReportCleanProgress(progress, deletedCount + failedItems.Count, totalCount, totalSize, item.Path);
        }

        return new CleanResult
        {
            Success = failedItems.Count == 0,
            FreedSpace = totalSize,
            CleanedItems = deletedCount,
            TotalItems = totalCount,
            SuccessItems = successItems,
            FailedItems = failedItems,
            FailureReasons = failureReasons,
            Status = deletedCount > 0 ? CleanStatus.Completed : CleanStatus.Failed,
            Message = $"清理完成：成功{deletedCount}个，失败{failedItems.Count}个"
        };
    }
}
