namespace CleanTools.SDK.Models;

/// <summary>
/// 插件扫描结果 - 插件完全控制结果的组织方式
/// </summary>
public class PluginScanResult
{
    /// <summary>
    /// 插件ID
    /// </summary>
    public string PluginId { get; set; } = string.Empty;
    
    /// <summary>
    /// 显示名称（如："钉钉"、"QQ"、"Chrome浏览器"）
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    
    /// <summary>
    /// 图标（可选）
    /// </summary>
    public string? Icon { get; set; }
    
    /// <summary>
    /// 总大小（字节）
    /// </summary>
    public long TotalSize { get; set; }
    
    /// <summary>
    /// 总项数
    /// </summary>
    public int TotalItems { get; set; }
    
    /// <summary>
    /// 分组列表 - 插件决定如何分组
    /// </summary>
    public List<ScanResultGroup> Groups { get; set; } = new();
    
    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; set; } = true;
    
    /// <summary>
    /// 错误消息
    /// </summary>
    public string? ErrorMessage { get; set; }
}
