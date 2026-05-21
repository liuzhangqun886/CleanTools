namespace CleanTools.SDK.Models;

/// <summary>
/// 环境诊断结果
/// </summary>
public class EnvironmentDiagnostic
{
    /// <summary>
    /// 诊断级别
    /// </summary>
    public DiagnosticLevel Level { get; set; }

    /// <summary>
    /// 分类
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// 问题描述
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 建议操作
    /// </summary>
    public string Suggestion { get; set; } = string.Empty;

    /// <summary>
    /// 修复操作
    /// </summary>
    public Action? FixAction { get; set; }

    /// <summary>
    /// 详细信息
    /// </summary>
    public Dictionary<string, string> Details { get; set; } = new();

    /// <summary>
    /// 是否可以自动修复
    /// </summary>
    public bool CanAutoFix => FixAction != null;

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>
/// 诊断级别
/// </summary>
public enum DiagnosticLevel
{
    /// <summary>
    /// 信息
    /// </summary>
    Info,

    /// <summary>
    /// 警告
    /// </summary>
    Warning,

    /// <summary>
    /// 错误
    /// </summary>
    Error,

    /// <summary>
    /// 严重错误
    /// </summary>
    Critical
}
