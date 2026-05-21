namespace CleanTools.SDK.Enums;

/// <summary>
/// 插件来源类型
/// </summary>
public enum PluginSource
{
    /// <summary>
    /// 内置插件 - 随应用发布，不可卸载只能禁用
    /// UI 显示蓝色 [内置] 标签
    /// </summary>
    BuiltIn,

    /// <summary>
    /// 官方认证插件 - 作者开发或认证的第三方插件，可安装/卸载
    /// UI 显示绿色 [官方] 标签
    /// </summary>
    Official,

    /// <summary>
    /// 社区插件 - 社区开发者贡献的插件，用户自担风险
    /// UI 显示橙色 [社区] 标签
    /// </summary>
    Community,

    /// <summary>
    /// 第三方插件（兼容旧代码，等同于 Community）
    /// </summary>
    [Obsolete("请使用 Community 或 Official")]
    ThirdParty = Community,

    /// <summary>
    /// 开发中插件（调试用）
    /// </summary>
    Development
}
