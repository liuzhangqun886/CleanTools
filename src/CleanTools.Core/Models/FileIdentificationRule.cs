namespace CleanTools.Core.Models;

/// <summary>
/// 文件识别规则模型
/// 支持多维度文件识别：路径模式、文件名模式、大小范围、哈希等
/// </summary>
public class FileIdentificationRule
{
    public int Id { get; set; }
    public string RuleName { get; set; } = string.Empty;
    
    /// <summary>
    /// 规则类型: Extension, PathPattern, FileNamePattern, SizeRange, Hash, Combined
    /// </summary>
    public string RuleType { get; set; } = "PathPattern";
    
    // 匹配条件
    public string? PathPattern { get; set; }
    public string? FileNamePattern { get; set; }
    public string? Extension { get; set; }
    public long? MinSizeBytes { get; set; }
    public long? MaxSizeBytes { get; set; }
    public string? Hash { get; set; }
    public string HashType { get; set; } = "MD5";
    
    // 文件类型信息
    public string Category { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string RiskLevel { get; set; } = "Low";
    public string? Icon { get; set; }
    
    // 规则元数据
    public int Priority { get; set; } = 100;
    public bool IsEnabled { get; set; } = true;
    public bool IsCaseSensitive { get; set; } = false;
    public string Source { get; set; } = "user";
    
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

/// <summary>
/// 规则类型枚举
/// </summary>
public static class RuleTypes
{
    public const string Extension = "Extension";
    public const string PathPattern = "PathPattern";
    public const string FileNamePattern = "FileNamePattern";
    public const string SizeRange = "SizeRange";
    public const string Hash = "Hash";
    public const string Combined = "Combined";
}
