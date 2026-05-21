using CleanTools.Plugins.RogueSoftware.Data;
using CleanTools.Plugins.RogueSoftware.Models;
using CleanTools.SDK.Models;

namespace CleanTools.Plugins.RogueSoftware.Scanners;

/// <summary>
/// 流氓软件扫描器接口
/// </summary>
public interface IRogueScanner
{
    /// <summary>扫描器名称</summary>
    string Name { get; }

    /// <summary>扫描器描述</summary>
    string Description { get; }

    /// <summary>
    /// 执行扫描
    /// </summary>
    Task<List<RogueItem>> ScanAsync(
        RogueRuleService ruleService,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// 扫描器上下文，提供共享的规则和工具
/// </summary>
public class ScannerContext
{
    public RogueRuleService RuleService { get; }
    public HashSet<string> FolderPatterns { get; }
    public HashSet<string> Signatures { get; }
    public HashSet<string> Whitelist { get; }
    public HashSet<string> ExcludePaths { get; }

    public ScannerContext(RogueRuleService ruleService)
    {
        RuleService = ruleService;
        FolderPatterns = ruleService.GetFolderPatterns();
        Signatures = ruleService.GetSignatures();
        Whitelist = ruleService.GetWhitelist();
        ExcludePaths = ruleService.GetExcludePaths();
    }

    /// <summary>
    /// 检查路径是否匹配流氓软件目录特征
    /// </summary>
    public bool MatchesFolderPattern(string? path)
    {
        if (string.IsNullOrEmpty(path) || FolderPatterns.Count == 0)
            return false;

        var normalizedPath = path.Replace('/', '\\');
        if (!normalizedPath.EndsWith('\\'))
            normalizedPath += '\\';

        foreach (var pattern in FolderPatterns)
        {
            if (normalizedPath.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 检查签名/发布者是否在黑名单中
    /// </summary>
    public bool MatchesSignatureBlacklist(string? signature)
    {
        if (string.IsNullOrEmpty(signature) || Signatures.Count == 0)
            return false;

        foreach (var blacklisted in Signatures)
        {
            if (signature.Contains(blacklisted, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 检查是否在白名单中
    /// </summary>
    public bool IsWhitelisted(string? path)
    {
        if (string.IsNullOrEmpty(path) || Whitelist.Count == 0)
            return false;

        foreach (var pattern in Whitelist)
        {
            if (path.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 检查是否在排除路径中
    /// </summary>
    public bool IsExcludedPath(string? path)
    {
        if (string.IsNullOrEmpty(path) || ExcludePaths.Count == 0)
            return false;

        foreach (var pattern in ExcludePaths)
        {
            if (path.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 检查是否应该跳过该路径
    /// </summary>
    public bool ShouldSkip(string? path)
    {
        return IsWhitelisted(path) || IsExcludedPath(path);
    }
}
