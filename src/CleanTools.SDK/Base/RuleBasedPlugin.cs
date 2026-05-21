using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CleanTools.SDK.Base;

/// <summary>
/// 基于规则的插件基类
/// </summary>
public abstract class RuleBasedPlugin : BaseCleanerPlugin
{
    private List<CleanRule>? _rules;

    /// <summary>
    /// 获取规则配置文件路径
    /// </summary>
    protected abstract string GetRuleConfigPath();

    /// <summary>
    /// 加载规则
    /// </summary>
    protected virtual async Task<List<CleanRule>> LoadRulesAsync()
    {
        if (_rules != null)
        {
            return _rules;
        }

        try
        {
            var configPath = GetRuleConfigPath();
            if (!File.Exists(configPath))
            {
                Context?.Logger.LogWarning($"规则配置文件不存在: {configPath}");
                return new List<CleanRule>();
            }

            var json = await File.ReadAllTextAsync(configPath);
            var config = JsonSerializer.Deserialize<RuleConfig>(json);

            _rules = config?.Rules ?? new List<CleanRule>();
            return _rules;
        }
        catch (JsonException ex)
        {
            Context?.Logger.LogError(ex, "加载规则配置失败: JSON格式错误");
            return new List<CleanRule>();
        }
        catch (IOException ex)
        {
            Context?.Logger.LogError(ex, "加载规则配置失败: IO错误");
            return new List<CleanRule>();
        }
        catch (UnauthorizedAccessException ex)
        {
            Context?.Logger.LogError(ex, "加载规则配置失败: 权限错误");
            return new List<CleanRule>();
        }
        catch (Exception ex)
        {
            // 作为最后手段，捕获其他未预期的异常
            Context?.Logger.LogError(ex, "加载规则配置失败: 未预期的错误");
            return new List<CleanRule>();
        }
    }

    /// <summary>
    /// 扫描可清理项 - 返回结构化结果
    /// </summary>
    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var result = new PluginScanResult
        {
            PluginId = Info.Id,
            DisplayName = Info.Name,
            Icon = Info.Icon,
            Success = false
        };

        try
        {
            var rules = await LoadRulesAsync();
            var enabledRules = rules.Where(r => r.Enabled).ToList();

            ReportScanProgress(progress, "开始扫描...", 0);

            // 按规则分组
            var groups = new List<ScanResultGroup>();

            for (int i = 0; i < enabledRules.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    result.ErrorMessage = "扫描已取消";
                    return result;
                }

                var rule = enabledRules[i];
                var percentage = (int)((double)(i + 1) / enabledRules.Count * 100);

                ReportScanProgress(progress, $"扫描: {rule.Name}", percentage);

                var items = await ProcessRuleAsync(rule, cancellationToken);
                
                if (items.Any())
                {
                    var group = new ScanResultGroup
                    {
                        Name = rule.Name,
                        Description = rule.Description,
                        Items = items,
                        IsSelectedByDefault = true
                    };
                    groups.Add(group);
                }
            }

            result.Groups = groups;
            result.TotalItems = groups.Sum(g => g.Items.Count);
            result.TotalSize = groups.Sum(g => g.Size);
            result.Success = true;
        }
        catch (Exception ex)
        {
            Context?.Logger.LogError(ex, "扫描失败");
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    /// <summary>
    /// 处理单个规则
    /// </summary>
    protected virtual async Task<List<CleanItem>> ProcessRuleAsync(
        CleanRule rule,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var items = new List<CleanItem>();

        try
        {
            IEnumerable<SearchResult> searchResults;

            switch (rule.Type)
            {
                case RuleType.EverythingQuery:
                    var everythingService = Context!.GetService<IEverythingService>();
                    if (everythingService == null)
                        throw new InvalidOperationException("EverythingService 未注册");
                    searchResults = await everythingService.SearchAsync(
                        rule.Pattern,
                        cancellationToken);
                    break;

                case RuleType.FilePath:
                    searchResults = await SearchByFilePathAsync(rule.Pattern, cancellationToken);
                    break;

                default:
                    return items;
            }

            foreach (var result in searchResults)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                // 应用过滤条件
                if (!PassesFilters(result, rule))
                    continue;

                // 检查路径安全性
                var fileService = Context!.GetService<IFileService>();
                if (fileService != null && !fileService.IsSafePath(result.FullPath))
                    continue;

                items.Add(new CleanItem
                {
                    Name = result.Name,
                    Path = result.FullPath,
                    Size = result.Size,
                    Type = result.IsFolder ? CleanItemType.Folder : CleanItemType.File,
                    Category = rule.Category,
                    Description = rule.Description,
                    Risk = rule.Risk,
                    ModifiedTime = result.DateModified,
                    PluginId = Info.Id
                });
            }
        }
        catch (IOException ex)
        {
            Context?.Logger.LogError(ex, $"处理规则失败: {rule.Name}, IO错误");
        }
        catch (UnauthorizedAccessException ex)
        {
            Context?.Logger.LogError(ex, $"处理规则失败: {rule.Name}, 权限错误");
        }
        catch (Exception ex)
        {
            // 作为最后手段，捕获其他未预期的异常
            Context?.Logger.LogError(ex, $"处理规则失败: {rule.Name}, 未预期的错误");
        }

        return items;
    }

    /// <summary>
    /// 按文件路径搜索
    /// </summary>
    protected virtual Task<IEnumerable<SearchResult>> SearchByFilePathAsync(
        string pattern,
        CancellationToken cancellationToken = default)
    {
        // 展开环境变量
        var expandedPath = Environment.ExpandEnvironmentVariables(pattern);

        var results = new List<SearchResult>();

        try
        {
            if (Directory.Exists(expandedPath))
            {
                var files = Directory.GetFiles(expandedPath, "*", SearchOption.AllDirectories);

                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    var fileInfo = new FileInfo(file);
                    results.Add(new SearchResult
                    {
                        Name = fileInfo.Name,
                        FullPath = fileInfo.FullName,
                        Size = fileInfo.Length,
                        IsFolder = false,
                        DateModified = fileInfo.LastWriteTime,
                        DateCreated = fileInfo.CreationTime
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Context?.Logger.LogError(ex, $"搜索文件路径失败: {pattern}");
        }

        return Task.FromResult<IEnumerable<SearchResult>>(results);
    }

    /// <summary>
    /// 检查是否通过过滤条件
    /// </summary>
    protected virtual bool PassesFilters(SearchResult result, CleanRule rule)
    {
        // 大小过滤
        if (rule.MinSize.HasValue && result.Size < rule.MinSize.Value)
            return false;

        // 时间过滤
        if (rule.DaysOld.HasValue)
        {
            var threshold = DateTime.Now.AddDays(-rule.DaysOld.Value);
            if (result.DateModified > threshold)
                return false;
        }

        // 排除项
        if (rule.Excludes?.Any(e => result.FullPath.Contains(e, StringComparison.OrdinalIgnoreCase)) == true)
            return false;

        return true;
    }

    /// <summary>
    /// 执行清理
    /// </summary>
    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var result = new CleanResult
        {
            Status = CleanStatus.Cleaning,
            StartTime = DateTime.Now
        };

        var itemList = items.ToList();
        var processedCount = 0;
        var freedSpace = 0L;
        var fileService = Context!.GetService<IFileService>();
        if (fileService == null)
            throw new InvalidOperationException("FileService 未注册");

        try
        {
            foreach (var item in itemList)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    result.Status = CleanStatus.Cancelled;
                    break;
                }

                try
                {
                    ReportCleanProgress(progress, processedCount, itemList.Count, freedSpace, item.Path);

                    var deleted = await fileService.DeleteFileAsync(
                        item.Path,
                        options.MoveToRecycleBin);

                    if (deleted)
                    {
                        processedCount++;
                        freedSpace += item.Size;
                    }
                    else
                    {
                        result.FailedItems.Add(item);
                    }
                }
                catch (IOException ex)
                {
                    Context?.Logger.LogError(ex, $"删除文件失败(IO错误): {item.Path}");
                    result.FailedItems.Add(item);
                }
                catch (UnauthorizedAccessException ex)
                {
                    Context?.Logger.LogError(ex, $"删除文件失败(权限错误): {item.Path}");
                    result.FailedItems.Add(item);
                }
                catch (Exception ex)
                {
                    // 作为最后手段，捕获其他未预期的异常
                    Context?.Logger.LogError(ex, $"删除文件失败(未预期错误): {item.Path}");
                    result.FailedItems.Add(item);
                }
            }

            result.CleanedItems = processedCount;
            result.FreedSpace = freedSpace;
            result.Status = CleanStatus.Completed;
            result.Success = result.FailedItems.Count == 0;
            result.Message = $"成功清理 {processedCount} 项，释放 {fileService.FormatSize(freedSpace)}";
        }
        catch (OperationCanceledException)
        {
            Context?.Logger.LogInformation("清理操作被取消");
            result.Status = CleanStatus.Cancelled;
            result.Success = false;
        }
        catch (IOException ex)
        {
            Context?.Logger.LogError(ex, "清理失败(IO错误)");
            result.Status = CleanStatus.Failed;
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }
        catch (UnauthorizedAccessException ex)
        {
            Context?.Logger.LogError(ex, "清理失败(权限错误)");
            result.Status = CleanStatus.Failed;
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            // 作为最后手段，捕获其他未预期的异常
            Context?.Logger.LogError(ex, "清理失败(未预期错误)");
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
    /// 规则配置
    /// </summary>
    private class RuleConfig
    {
        public List<CleanRule> Rules { get; set; } = new();
    }
}
