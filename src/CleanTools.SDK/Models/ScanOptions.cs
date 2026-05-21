using CleanTools.SDK.Enums;

namespace CleanTools.SDK.Models;

/// <summary>
/// 扫描选项 - 只包含通用参数（遵循 ADR-001: 插件完全自治原则）
/// </summary>
/// <remarks>
/// 根据 ADR-001 架构决策，ScanOptions 不包含插件特定的开关（如 IncludeTempFiles）。
/// 插件完全自治，自己决定扫描什么。UI层通过启用/禁用插件或 SelectedModuleIds 控制哪些插件参与扫描。
/// 详见: Docs/Architecture/ADR-001-PLUGIN-AUTONOMY.md
/// </remarks>
public class ScanOptions
{
    /// <summary>
    /// 扫描模式 - 影响所有插件的扫描深度
    /// </summary>
    public ScanMode ScanMode { get; set; } = ScanMode.Deep;

    /// <summary>
    /// 最小文件大小（字节）- 过滤太小的文件
    /// </summary>
    public long MinFileSize { get; set; } = 0;

    /// <summary>
    /// 最大文件大小（字节）- 过滤太大的文件
    /// </summary>
    public long MaxFileSize { get; set; } = long.MaxValue;

    /// <summary>
    /// 修改时间过滤 - 只扫描此时间之后修改的文件
    /// </summary>
    public DateTime? ModifiedAfter { get; set; }

    /// <summary>
    /// 修改时间过滤 - 只扫描此时间之前修改的文件
    /// </summary>
    public DateTime? ModifiedBefore { get; set; }

    /// <summary>
    /// 目录深度限制 - 防止递归过深
    /// </summary>
    public int MaxDepth { get; set; } = 10;

    /// <summary>
    /// 是否递归扫描子目录
    /// </summary>
    public bool Recursive { get; set; } = true;

    /// <summary>
    /// 是否跟随符号链接
    /// </summary>
    public bool FollowSymlinks { get; set; } = false;

    /// <summary>
    /// 超时时间（秒）
    /// </summary>
    public int TimeoutSeconds { get; set; } = 300;

    /// <summary>
    /// 选中的插件ID列表 - 控制哪些插件参与扫描
    /// </summary>
    /// <remarks>
    /// 如果为空，则扫描所有启用的插件。
    /// 如果指定了ID列表，则只扫描列表中的插件。
    /// </remarks>
    public List<string> SelectedModuleIds { get; set; } = new();
}
