using CleanTools.SDK.Enums;

namespace CleanTools.Plugins.RogueSoftware.Models;

/// <summary>
/// 流氓软件检测项
/// </summary>
public class RogueItem
{
    /// <summary>显示名称</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>路径（文件/注册表/服务名等）</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>项目类型</summary>
    public RogueItemType ItemType { get; set; }

    /// <summary>大小（字节）</summary>
    public long Size { get; set; }

    /// <summary>描述信息</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>风险评估</summary>
    public RiskAssessment Assessment { get; set; } = new();

    /// <summary>关联的进程ID（如果是进程类型）</summary>
    public int? ProcessId { get; set; }

    /// <summary>关联的服务名（如果是服务类型）</summary>
    public string? ServiceName { get; set; }

    /// <summary>关联的计划任务名（如果是计划任务类型）</summary>
    public string? TaskName { get; set; }

    /// <summary>注册表键路径（如果是注册表类型）</summary>
    public string? RegistryKeyPath { get; set; }

    /// <summary>注册表值名（如果是注册表类型）</summary>
    public string? RegistryValueName { get; set; }

    /// <summary>数字签名者</summary>
    public string? Signer { get; set; }

    /// <summary>是否有有效数字签名</summary>
    public bool HasValidSignature { get; set; }

    /// <summary>发布者（来自注册表）</summary>
    public string? Publisher { get; set; }

    /// <summary>卸载命令（如果是应用程序类型）</summary>
    public string? UninstallCommand { get; set; }

    /// <summary>检测来源</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>风险等级（快捷访问）</summary>
    public RiskLevel RiskLevel => Assessment.Level;

    /// <summary>是否默认选中（高危默认选中）</summary>
    public bool DefaultSelected => Assessment.IsConfirmed;
}
