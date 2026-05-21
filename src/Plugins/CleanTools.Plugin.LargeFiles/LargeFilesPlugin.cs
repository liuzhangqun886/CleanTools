using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.LargeFiles;

/// <summary>
/// 大文件查找插件
/// 继承 BaseCleanerPlugin，从 plugin.json 加载 CleanItems
/// </summary>
public class LargeFilesPlugin : BaseCleanerPlugin
{
    private readonly ILogger<LargeFilesPlugin> _logger;
    private IEverythingService? _everythingService;

    public LargeFilesPlugin(ILogger<LargeFilesPlugin> logger)
    {
        _logger = logger;
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.largefiles",
        Name = "大文件查找",
        Category = "深度扫描",
        Description = "查找系统中的大文件",
        Icon = "FileAlert",
        IsEnabled = false // 默认禁用，需要用户手动启用
    };

    public override async Task InitializeAsync(IPluginContext context)
    {
        await base.InitializeAsync(context);
        
        _everythingService = context.GetService<IEverythingService>();
        
        _logger.LogInformation("大文件查找插件初始化完成，加载了 {Count} 个清理项", CleanItems.Count);
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var allItems = new List<CleanItem>();

        if (_everythingService == null)
        {
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = true,
                Groups = new List<ScanResultGroup>()
            };
        }

        try
        {
            ReportScanProgress(progress, "扫描大文件...", 0);

            // 扫描启用的清理项
            foreach (var item in CleanItems.Where(i => i.Enabled || i.SubItems.Any(s => s.Enabled)))
            {
                foreach (var subItem in item.SubItems.Where(s => s.Enabled))
                {
                    var items = await ScanSubItemAsync(item, subItem, cancellationToken);
                    allItems.AddRange(items);
                }
            }

            // 如果没有配置清理项，使用默认扫描逻辑
            if (!CleanItems.Any())
            {
                var query = "size:>100mb";
                var results = await _everythingService.SearchAsync(query, cancellationToken);

                foreach (var result in results.Where(r => !r.IsFolder).Take(100))
                {
                    allItems.Add(new CleanItem
                    {
                        PluginId = Info.Id,
                        Name = result.Name,
                        Path = result.FullPath,
                        Size = result.Size,
                        Type = CleanItemType.File,
                        Category = "大文件",
                        Risk = RiskLevel.Medium
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "扫描大文件失败");
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = false,
                ErrorMessage = ex.Message,
                Groups = new List<ScanResultGroup>()
            };
        }

        // 按类别分组
        var groups = allItems
            .GroupBy(i => i.Category)
            .Select(g => new ScanResultGroup
            {
                Name = g.Key,
                Description = $"{g.Key}",
                Items = g.ToList()
            })
            .ToList();

        return new PluginScanResult
        {
            PluginId = Info.Id,
            DisplayName = Info.Name,
            Icon = Info.Icon,
            Success = true,
            Groups = groups
        };
    }

    private async Task<List<CleanItem>> ScanSubItemAsync(
        CleanItemDefinition item,
        CleanSubItem subItem,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();

        if (_everythingService == null)
            return items;

        try
        {
            // 从 subItem 获取大小阈值，默认 100MB
            var sizeThreshold = subItem.EstimatedSize ?? "100MB";
            var query = $"size:>{sizeThreshold.ToLower()}";

            // 如果指定了路径，添加路径过滤
            if (subItem.Paths.Any())
            {
                var pathFilters = string.Join("|", subItem.Paths.Select(p => 
                    $"path:\"{Environment.ExpandEnvironmentVariables(p)}\""));
                query = $"({pathFilters}) {query}";
            }

            var results = await _everythingService.SearchAsync(query, cancellationToken);

            foreach (var result in results.Where(r => !r.IsFolder).Take(100))
            {
                items.Add(new CleanItem
                {
                    PluginId = Info.Id,
                    Name = result.Name,
                    Path = result.FullPath,
                    Size = result.Size,
                    Type = CleanItemType.File,
                    Category = $"{item.Name} - {subItem.Name}",
                    Risk = subItem.Risk == "warning" ? RiskLevel.Medium : RiskLevel.High
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "扫描大文件失败");
        }

        return items;
    }

    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var itemList = items.ToList();
        var fileItems = itemList.Select(ToFileItem).ToList();

        // 使用 UnifiedFileService 删除
        var deleteProgress = new Progress<SDK.Services.FileService.Models.UnifiedDeleteProgress>(p =>
        {
            ReportCleanProgress(progress, p.ProcessedCount, p.TotalCount, p.FreedSpace, p.CurrentFile);
        });

        var deleteResult = await DeleteFilesAsync(
            fileItems,
            new SDK.Services.FileService.Models.UnifiedDeleteOptions
            {
                MoveToRecycleBin = options.MoveToRecycleBin,
                UseParallel = true,
                MaxDegreeOfParallelism = 4
            },
            deleteProgress,
            cancellationToken);

        // 转换结果
        var successItems = new List<CleanItem>();
        var failedItems = new List<CleanItem>();
        var failureReasons = new Dictionary<string, string>();

        foreach (var result in deleteResult.Results)
        {
            var item = itemList.FirstOrDefault(i => i.Path == result.Path);
            if (item == null) continue;

            if (result.Success)
            {
                successItems.Add(item);
            }
            else
            {
                failedItems.Add(item);
                failureReasons[result.Path] = result.ErrorMessage ?? "未知错误";
            }
        }

        return new CleanResult
        {
            Success = failedItems.Count == 0,
            FreedSpace = deleteResult.FreedSpace,
            CleanedItems = successItems.Count,
            TotalItems = itemList.Count,
            SuccessItems = successItems,
            FailedItems = failedItems,
            FailureReasons = failureReasons,
            Status = successItems.Count > 0 ? CleanStatus.Completed : CleanStatus.Failed,
            Message = $"已清理 {successItems.Count} 个文件"
        };
    }
}
