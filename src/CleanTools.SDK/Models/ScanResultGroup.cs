namespace CleanTools.SDK.Models;

/// <summary>
/// 扫描结果分组 - 由插件定义
/// </summary>
public class ScanResultGroup
{
    /// <summary>
    /// 分组名称（如："缓存文件"、"日志文件"）
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// 分组描述
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// 该分组的项
    /// </summary>
    public List<CleanItem> Items { get; set; } = new();
    
    /// <summary>
    /// 该分组的总大小（字节）- 自动从Items计算
    /// </summary>
    public long Size => Items?.Sum(i => i.Size) ?? 0;
    
    /// <summary>
    /// 默认是否选中
    /// </summary>
    public bool IsSelectedByDefault { get; set; } = true;
    
    /// <summary>
    /// 子分组（支持嵌套）
    /// </summary>
    public List<ScanResultGroup>? SubGroups { get; set; }
}
