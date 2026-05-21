using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Community.ExamplePlugin;

/// <summary>
/// 示例社区插件
/// 演示如何创建 CleanTools 社区清理插件
/// </summary>
public class ExampleCleanerPlugin : BaseCleanerPlugin
{
    private readonly ILogger<ExampleCleanerPlugin> _logger;
    private IEverythingService? _everythingService;

    public ExampleCleanerPlugin(ILogger<ExampleCleanerPlugin> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.example.cleaner",
        Name = "示例清理插件",
        Category = "示例",
        Description = "这是一个示例插件，演示如何创建 CleanTools 社区插件",
        Author = "CleanTools Team",
        Icon = "Broom"
    };

    public override async Task InitializeAsync(IPluginContext context)
    {
        await base.InitializeAsync(context);
        _everythingService = context.GetService<IEverythingService>();
        _logger.LogInformation("示例清理插件初始化完成");
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var groups = new List<ScanResultGroup>();
        _logger.LogInformation("开始扫描示例目录");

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
                        if (!Directory.Exists(path)) continue;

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
            _logger.LogError(ex, "扫描示例目录失败");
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

        // 优先使用 Everything 搜索
        if (_everythingService != null)
        {
            try
            {
                var query = $"path:\"{path}\"";
                var results = await _everythingService.SearchAsync(query, cancellationToken);

                foreach (var result in results.Where(r => !r.IsFolder && r.Size > 0))
                {
                    if (cancellationToken.IsCancellationRequested) break;

                    if (patterns != null && patterns.Count > 0 && !patterns.Contains("*"))
                    {
                        if (!patterns.Any(p => MatchesPattern(result.Name, p)))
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
                        Risk = RiskLevel.Low
                    });
                }

                if (items.Count > 0)
                    return items;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Everything 搜索失败，使用传统方式扫描");
            }
        }

        // 传统方式扫描
        if (Directory.Exists(path))
        {
            try
            {
                var searchPatterns = patterns ?? new List<string> { "*" };
                foreach (var pattern in searchPatterns)
                {
                    foreach (var file in Directory.GetFiles(path, pattern, SearchOption.AllDirectories))
                    {
                        if (cancellationToken.IsCancellationRequested) break;

                        var fileInfo = new FileInfo(file);
                        items.Add(new CleanItem
                        {
                            PluginId = Info.Id,
                            Name = fileInfo.Name,
                            Path = file,
                            Size = fileInfo.Length,
                            Type = CleanItemType.File,
                            Category = category,
                            Risk = RiskLevel.Low
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "传统方式扫描失败: {Path}", path);
            }
        }

        return items;
    }

    private static bool MatchesPattern(string fileName, string pattern)
    {
        if (pattern == "*") return true;
        if (pattern.StartsWith("*."))
        {
            var ext = pattern.Substring(1);
            return fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase);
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
                MaxParallelism = 4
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
            Message = $"清理完成：成功{successItems.Count}个，失败{failedItems.Count}个"
        };
    }
}
