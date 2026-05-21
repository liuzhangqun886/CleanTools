namespace CleanTools.SDK.Attributes;

/// <summary>
/// 插件依赖声明特性
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public class PluginDependencyAttribute : Attribute
{
    /// <summary>
    /// 依赖的插件 ID
    /// </summary>
    public string PluginId { get; }

    /// <summary>
    /// 最低版本
    /// </summary>
    public string MinVersion { get; set; } = "1.0.0";

    /// <summary>
    /// 最高版本
    /// </summary>
    public string? MaxVersion { get; set; }

    /// <summary>
    /// 初始化插件依赖特性
    /// </summary>
    /// <param name="pluginId">依赖的插件 ID</param>
    public PluginDependencyAttribute(string pluginId)
    {
        PluginId = pluginId;
    }
}
