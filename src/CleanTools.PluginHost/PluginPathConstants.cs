namespace CleanTools.PluginHost;

/// <summary>
/// 插件系统路径常量
/// </summary>
public static class PluginPathConstants
{
    /// <summary>
    /// 开发模式下从编译输出目录到源码 Plugins 目录的相对路径
    /// 路径：bin/Debug/net8.0-windows/ -> CleanTools.UI/ -> src/ -> Plugins/
    /// </summary>
    public const string DevSourcePluginRelativePath = @"..\..\..\..\Plugins";

    /// <summary>
    /// 开发模式下从编译输出目录到项目根目录的相对路径
    /// </summary>
    public const string DevProjectRootRelativePath = @"..\..\..\..\..";

    /// <summary>
    /// 生产模式下的插件目录名
    /// </summary>
    public const string PluginDirectoryName = "Plugins";

    /// <summary>
    /// 官方插件子目录
    /// </summary>
    public const string OfficialPluginFolder = "Official";

    /// <summary>
    /// 社区插件子目录
    /// </summary>
    public const string CommunityPluginFolder = "Community";

    /// <summary>
    /// 插件清单文件名
    /// </summary>
    public const string PluginManifestFileName = "plugin.json";

    /// <summary>
    /// 数据目录名
    /// </summary>
    public const string DataDirectoryName = "Data";
}
