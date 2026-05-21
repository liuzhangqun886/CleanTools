using CleanTools.SDK.Enums;

namespace CleanTools.SDK.Models;

/// <summary>
/// 清理项
/// </summary>
public class CleanItem
{
    /// <summary>
    /// 名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 完整路径
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// 大小（字节）
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// 类型
    /// </summary>
    public CleanItemType Type { get; set; }

    /// <summary>
    /// 分类
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// 描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 是否可以清理
    /// </summary>
    public bool CanClean { get; set; } = true;

    /// <summary>
    /// 风险级别
    /// </summary>
    public RiskLevel Risk { get; set; } = RiskLevel.Low;

    /// <summary>
    /// 最后修改时间
    /// </summary>
    public DateTime? ModifiedTime { get; set; }

    /// <summary>
    /// 最后修改时间（别名）
    /// </summary>
    public DateTime? LastModified
    {
        get => ModifiedTime;
        set => ModifiedTime = value;
    }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime? CreatedTime { get; set; }

    /// <summary>
    /// 是否已选中
    /// </summary>
    public bool IsSelected { get; set; } = true;

    /// <summary>
    /// 插件 ID
    /// </summary>
    public string PluginId { get; set; } = string.Empty;

    /// <summary>
    /// 扩展数据
    /// </summary>
    public Dictionary<string, object> ExtendedData { get; set; } = new();
}
