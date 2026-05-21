namespace CleanTools.Core.Models;

/// <summary>
/// 文件识别结果
/// </summary>
public class FileIdentificationResult
{
    public string Category { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RiskLevel { get; set; } = "Low";
    public string? Icon { get; set; }
    
    /// <summary>
    /// 匹配来源: Rule (规则匹配), Extension (扩展名回退), None (无匹配)
    /// </summary>
    public string MatchSource { get; set; } = "None";
    
    /// <summary>
    /// 匹配的规则ID (如果是规则匹配)
    /// </summary>
    public int? MatchedRuleId { get; set; }
    
    /// <summary>
    /// 匹配的规则名称
    /// </summary>
    public string? MatchedRuleName { get; set; }
    
    /// <summary>
    /// 是否找到匹配
    /// </summary>
    public bool IsMatched => MatchSource != "None";
    
    /// <summary>
    /// 创建默认的未知文件类型结果
    /// </summary>
    public static FileIdentificationResult Unknown => new()
    {
        Category = "未知",
        DisplayName = "未知文件类型",
        Description = "该文件类型暂无详细说明",
        RiskLevel = "Low",
        MatchSource = "None"
    };
}

/// <summary>
/// 匹配来源类型
/// </summary>
public static class MatchSources
{
    public const string Rule = "Rule";
    public const string Extension = "Extension";
    public const string None = "None";
}
