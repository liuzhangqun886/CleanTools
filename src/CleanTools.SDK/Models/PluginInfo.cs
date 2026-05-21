namespace CleanTools.SDK.Models;

/// <summary>
/// 插件信息
/// </summary>
public class PluginInfo
{
    /// <summary>
    /// 插件 ID（唯一标识）
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// 插件名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 版本
    /// </summary>
    public Version Version { get; set; } = new Version(1, 0, 0);

    /// <summary>
    /// 作者
    /// </summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>
    /// 描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 分类
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// 图标路径
    /// </summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>
    /// 是否启用
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// 优先级（0-100）
    /// </summary>
    public int Priority { get; set; } = 50;

    /// <summary>
    /// 安装路径
    /// </summary>
    public string InstallPath { get; set; } = string.Empty;

    /// <summary>
    /// 主页
    /// </summary>
    public string? Homepage { get; set; }

    /// <summary>
    /// 许可证
    /// </summary>
    public string? License { get; set; }

    /// <summary>
    /// 插件来源（内置/第三方）
    /// </summary>
    public CleanTools.SDK.Enums.PluginSource Source { get; set; } = CleanTools.SDK.Enums.PluginSource.BuiltIn;
}
