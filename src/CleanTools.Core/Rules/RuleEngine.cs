using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Rules;

/// <summary>
/// 规则引擎实现
/// </summary>
public class RuleEngine
{
    private readonly ILogger<RuleEngine> _logger;
    private readonly IEverythingService _everythingService;
    private readonly IFileService _fileService;

    public RuleEngine(
        ILogger<RuleEngine> logger,
        IEverythingService everythingService,
        IFileService fileService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _everythingService = everythingService ?? throw new ArgumentNullException(nameof(everythingService));
        _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
    }

    /// <summary>
    /// 执行规则
    /// </summary>
    public async Task<List<CleanItem>> ExecuteRuleAsync(
        CleanRule rule,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rule, nameof(rule));

        if (!rule.Enabled)
        {
            return new List<CleanItem>();
        }

        try
        {
            return rule.Type switch
            {
                RuleType.EverythingQuery => await ExecuteEverythingRuleAsync(rule, cancellationToken),
                RuleType.FilePath => await ExecuteFilePathRuleAsync(rule, cancellationToken),
                RuleType.FolderSize => await ExecuteFolderSizeRuleAsync(rule, cancellationToken),
                _ => new List<CleanItem>()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行规则失败: {RuleName}", rule.Name);
            return new List<CleanItem>();
        }
    }

    /// <summary>
    /// 执行 Everything 查询规则
    /// </summary>
    private async Task<List<CleanItem>> ExecuteEverythingRuleAsync(
        CleanRule rule,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();

        try
        {
            var results = await _everythingService.SearchAsync(rule.Pattern, cancellationToken);

            foreach (var result in results)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                if (!PassesFilters(result, rule))
                {
                    continue;
                }

                if (!_fileService.IsSafePath(result.FullPath))
                {
                    continue;
                }

                items.Add(new CleanItem
                {
                    Name = result.Name,
                    Path = result.FullPath,
                    Size = result.Size,
                    Type = result.IsFolder ? CleanItemType.Folder : CleanItemType.File,
                    Category = rule.Category,
                    Description = rule.Description,
                    Risk = rule.Risk,
                    ModifiedTime = result.DateModified
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行 Everything 规则失败: {RuleName}", rule.Name);
        }

        return items;
    }

    /// <summary>
    /// 执行文件路径规则
    /// </summary>
    private async Task<List<CleanItem>> ExecuteFilePathRuleAsync(
        CleanRule rule,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();

        try
        {
            var expandedPath = Environment.ExpandEnvironmentVariables(rule.Pattern);

            if (!Directory.Exists(expandedPath))
            {
                return items;
            }

            await Task.Run(() =>
            {
                var files = Directory.GetFiles(expandedPath, "*", SearchOption.AllDirectories);

                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        break;
                    }

                    var fileInfo = new FileInfo(file);

                    var searchResult = new SearchResult
                    {
                        Name = fileInfo.Name,
                        FullPath = fileInfo.FullName,
                        Size = fileInfo.Length,
                        IsFolder = false,
                        DateModified = fileInfo.LastWriteTime,
                        DateCreated = fileInfo.CreationTime
                    };

                    if (!PassesFilters(searchResult, rule))
                    {
                        continue;
                    }

                    if (!_fileService.IsSafePath(fileInfo.FullName))
                    {
                        continue;
                    }

                    items.Add(new CleanItem
                    {
                        Name = fileInfo.Name,
                        Path = fileInfo.FullName,
                        Size = fileInfo.Length,
                        Type = CleanItemType.File,
                        Category = rule.Category,
                        Description = rule.Description,
                        Risk = rule.Risk,
                        ModifiedTime = fileInfo.LastWriteTime
                    });
                }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行文件路径规则失败: {RuleName}", rule.Name);
        }

        return items;
    }

    /// <summary>
    /// 执行文件夹大小规则
    /// </summary>
    private async Task<List<CleanItem>> ExecuteFolderSizeRuleAsync(
        CleanRule rule,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();

        try
        {
            var expandedPath = Environment.ExpandEnvironmentVariables(rule.Pattern);

            if (!Directory.Exists(expandedPath))
            {
                return items;
            }

            var size = await _fileService.GetFolderSizeAsync(expandedPath);

            if (rule.MinSize.HasValue && size < rule.MinSize.Value)
            {
                return items;
            }

            if (_fileService.IsSafePath(expandedPath))
            {
                items.Add(new CleanItem
                {
                    Name = Path.GetFileName(expandedPath),
                    Path = expandedPath,
                    Size = size,
                    Type = CleanItemType.Folder,
                    Category = rule.Category,
                    Description = rule.Description,
                    Risk = rule.Risk
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行文件夹大小规则失败: {RuleName}", rule.Name);
        }

        return items;
    }

    /// <summary>
    /// 检查是否通过过滤条件
    /// </summary>
    private bool PassesFilters(SearchResult result, CleanRule rule)
    {
        // 大小过滤
        if (rule.MinSize.HasValue && result.Size < rule.MinSize.Value)
        {
            return false;
        }

        // 时间过滤
        if (rule.DaysOld.HasValue)
        {
            var threshold = DateTime.Now.AddDays(-rule.DaysOld.Value);
            if (result.DateModified > threshold)
            {
                return false;
            }
        }

        // 排除项
        if (rule.Excludes?.Any(e => result.FullPath.Contains(e, StringComparison.OrdinalIgnoreCase)) == true)
        {
            return false;
        }

        return true;
    }
}
