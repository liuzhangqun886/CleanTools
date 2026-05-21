namespace CleanTools.SDK.Models;

/// <summary>
/// 模块来源类型
/// </summary>
public enum ModuleSource
{
    /// <summary>
    /// 内置核心模块（极简功能，不可禁用）
    /// </summary>
    BuiltIn,

    /// <summary>
    /// 官方插件（作者开发，完全信任）
    /// </summary>
    Official,

    /// <summary>
    /// 社区插件（第三方开发，用户自担风险）
    /// </summary>
    Community
}
