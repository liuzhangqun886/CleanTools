using System.Text.RegularExpressions;
using CleanTools.Core.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.FileIdentification;

/// <summary>
/// 文件识别规则匹配引擎
/// </summary>
public class FileIdentificationRuleEngine
{
    private readonly ILogger<FileIdentificationRuleEngine> _logger;

    public FileIdentificationRuleEngine(ILogger<FileIdentificationRuleEngine> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 查找最佳匹配规则（按优先级排序）
    /// </summary>
    public FileIdentificationRule? FindBestMatch(
        string filePath, 
        long? fileSize, 
        IEnumerable<FileIdentificationRule> rules)
    {
        return rules
            .Where(r => r.IsEnabled)
            .OrderByDescending(r => r.Priority)
            .FirstOrDefault(r => MatchRule(filePath, fileSize, r));
    }

    /// <summary>
    /// 匹配单个规则
    /// </summary>
    public bool MatchRule(string filePath, long? fileSize, FileIdentificationRule rule)
    {
        try
        {
            var result = rule.RuleType switch
            {
                RuleTypes.Extension => MatchExtension(filePath, rule),
                RuleTypes.PathPattern => MatchPathPattern(filePath, rule),
                RuleTypes.FileNamePattern => MatchFileNamePattern(filePath, rule),
                RuleTypes.SizeRange => MatchSizeRange(fileSize, rule),
                RuleTypes.Hash => false, // Hash 匹配需要额外计算，暂不支持
                RuleTypes.Combined => MatchCombined(filePath, fileSize, rule),
                _ => MatchPathPattern(filePath, rule) // 默认使用路径模式
            };
            
            // 调试日志：仅记录匹配成功的规则
            if (result)
            {
                _logger.LogDebug("规则匹配成功: {RuleName} -> {FilePath}", rule.RuleName, filePath);
            }
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "规则匹配失败: {RuleName}", rule.RuleName);
            return false;
        }
    }

    /// <summary>
    /// 扩展名匹配
    /// </summary>
    private bool MatchExtension(string filePath, FileIdentificationRule rule)
    {
        if (string.IsNullOrEmpty(rule.Extension)) return false;
        
        var ext = Path.GetExtension(filePath);
        var comparison = rule.IsCaseSensitive 
            ? StringComparison.Ordinal 
            : StringComparison.OrdinalIgnoreCase;
        
        return ext.Equals(rule.Extension, comparison);
    }

    /// <summary>
    /// 路径模式匹配（支持通配符 *, ? 和环境变量）
    /// </summary>
    private bool MatchPathPattern(string filePath, FileIdentificationRule rule)
    {
        if (string.IsNullOrEmpty(rule.PathPattern)) return false;
        
        // 展开环境变量
        var pattern = Environment.ExpandEnvironmentVariables(rule.PathPattern);
        
        var comparison = rule.IsCaseSensitive 
            ? StringComparison.Ordinal 
            : StringComparison.OrdinalIgnoreCase;
        
        // 规范化路径分隔符，并移除末尾的分隔符
        pattern = pattern.Replace('/', '\\').TrimEnd('\\');
        var normalizedFilePath = filePath.Replace('/', '\\').TrimEnd('\\');
        
        // 如果没有通配符，使用简单的路径匹配
        if (!pattern.Contains('*') && !pattern.Contains('?'))
        {
            // 精确匹配（文件或文件夹的完整路径）
            if (normalizedFilePath.Equals(pattern, comparison))
            {
                _logger.LogDebug("精确匹配成功: {Pattern} == {FilePath}", pattern, normalizedFilePath);
                return true;
            }
            
            // 目录前缀匹配（文件在该目录下）
            var prefixPattern = pattern + Path.DirectorySeparatorChar;
            if (normalizedFilePath.StartsWith(prefixPattern, comparison))
            {
                _logger.LogDebug("前缀匹配成功: {FilePath} 以 {Pattern} 开头", normalizedFilePath, prefixPattern);
                return true;
            }
            
            return false;
        }
        
        // 转换通配符为正则表达式
        return MatchWildcard(normalizedFilePath, pattern, rule.IsCaseSensitive);
    }

    /// <summary>
    /// 文件名模式匹配
    /// </summary>
    private bool MatchFileNamePattern(string filePath, FileIdentificationRule rule)
    {
        if (string.IsNullOrEmpty(rule.FileNamePattern)) return false;
        
        var fileName = Path.GetFileName(filePath);
        return MatchWildcard(fileName, rule.FileNamePattern, rule.IsCaseSensitive);
    }

    /// <summary>
    /// 文件大小范围匹配
    /// </summary>
    private bool MatchSizeRange(long? fileSize, FileIdentificationRule rule)
    {
        if (!fileSize.HasValue) return false;
        
        var size = fileSize.Value;
        
        if (rule.MinSizeBytes.HasValue && size < rule.MinSizeBytes.Value)
            return false;
        
        if (rule.MaxSizeBytes.HasValue && size > rule.MaxSizeBytes.Value)
            return false;
        
        return true;
    }

    /// <summary>
    /// 组合条件匹配（AND 逻辑）
    /// </summary>
    private bool MatchCombined(string filePath, long? fileSize, FileIdentificationRule rule)
    {
        // 所有指定的条件都必须满足
        
        if (!string.IsNullOrEmpty(rule.PathPattern) && !MatchPathPattern(filePath, rule))
            return false;
        
        if (!string.IsNullOrEmpty(rule.FileNamePattern) && !MatchFileNamePattern(filePath, rule))
            return false;
        
        if (!string.IsNullOrEmpty(rule.Extension) && !MatchExtension(filePath, rule))
            return false;
        
        if ((rule.MinSizeBytes.HasValue || rule.MaxSizeBytes.HasValue) && !MatchSizeRange(fileSize, rule))
            return false;
        
        return true;
    }

    /// <summary>
    /// 通配符匹配（*, ?）
    /// </summary>
    private bool MatchWildcard(string input, string pattern, bool caseSensitive)
    {
        try
        {
            // 转换通配符为正则表达式
            var regexPattern = "^" + Regex.Escape(pattern)
                .Replace("\\*", ".*")
                .Replace("\\?", ".") + "$";
            
            var options = caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase;
            return Regex.IsMatch(input, regexPattern, options);
        }
        catch
        {
            return false;
        }
    }
}
