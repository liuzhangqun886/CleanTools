using System.Collections.Generic;

namespace CleanTools.SDK.Models;

/// <summary>
/// 清理项定义
/// </summary>
public class CleanItemDefinition
{
    /// <summary>
    /// 清理项ID（如chrome、edge）
    /// </summary>
    public string Id { get; set; } = string.Empty;
    
    /// <summary>
    /// 清理项名称（如Google Chrome）
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// 描述
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// 图标路径
    /// </summary>
    public string Icon { get; set; } = string.Empty;
    
    /// <summary>
    /// 是否启用
    /// </summary>
    public bool Enabled { get; set; } = true;
    
    /// <summary>
    /// 是否需要检测（如检测浏览器是否安装）
    /// </summary>
    public bool RequiresDetection { get; set; } = false;
    
    /// <summary>
    /// 清理子项列表
    /// </summary>
    public List<CleanSubItem> SubItems { get; set; } = new();
}

/// <summary>
/// 清理子项（如Chrome缓存、Cookie）
/// </summary>
public class CleanSubItem
{
    /// <summary>
    /// 子项ID（如chrome_cache）
    /// </summary>
    public string Id { get; set; } = string.Empty;
    
    /// <summary>
    /// 子项名称（如缓存文件）
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// 描述
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// 是否启用
    /// </summary>
    public bool Enabled { get; set; } = true;
    
    /// <summary>
    /// 清理路径列表
    /// </summary>
    public List<string> Paths { get; set; } = new();
    
    /// <summary>
    /// 预估大小
    /// </summary>
    public string EstimatedSize { get; set; } = string.Empty;
    
    /// <summary>
    /// 文件模式（如*.tmp）
    /// </summary>
    public List<string> Patterns { get; set; } = new();
    
    /// <summary>
    /// 风险等级（safe/warning/danger）
    /// </summary>
    public string? Risk { get; set; }
}
