namespace CleanTools.SDK.Models;

/// <summary>
/// 白名单规则模型
/// </summary>
public class WhitelistRule
{
    /// <summary>
    /// 规则ID
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// 规则名称
    /// </summary>
    public string RuleName { get; set; } = string.Empty;

    /// <summary>
    /// 规则类型：Path, Extension, Pattern, FileSize, FileAge, Combined
    /// </summary>
    public string RuleType { get; set; } = string.Empty;

    /// <summary>
    /// 规则模式（正则表达式）
    /// </summary>
    public string RulePattern { get; set; } = string.Empty;

    /// <summary>
    /// 最小文件大小（字节）
    /// </summary>
    public long? MinSizeBytes { get; set; }

    /// <summary>
    /// 最大文件大小（字节）
    /// </summary>
    public long? MaxSizeBytes { get; set; }

    /// <summary>
    /// 最小文件年龄（天）
    /// </summary>
    public int? MinAgeDays { get; set; }

    /// <summary>
    /// 最大文件年龄（天）
    /// </summary>
    public int? MaxAgeDays { get; set; }

    /// <summary>
    /// 规则分类
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// 优先级（数字越小优先级越高）
    /// </summary>
    public int Priority { get; set; } = 100;

    /// <summary>
    /// 是否启用
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// 规则说明
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 保护原因
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// 是否大小写敏感
    /// </summary>
    public bool IsCaseSensitive { get; set; }

    /// <summary>
    /// 是否匹配子目录
    /// </summary>
    public bool MatchSubdirectories { get; set; } = true;

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 更新时间
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// 创建者
    /// </summary>
    public string? CreatedBy { get; set; }

    /// <summary>
    /// 来源：system, user, plugin
    /// </summary>
    public string Source { get; set; } = "user";

    /// <summary>
    /// 匹配次数统计
    /// </summary>
    public int MatchCount { get; set; }

    /// <summary>
    /// 最后匹配时间
    /// </summary>
    public DateTime? LastMatchedAt { get; set; }
}
