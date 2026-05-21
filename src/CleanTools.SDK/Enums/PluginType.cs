namespace CleanTools.SDK.Enums;

/// <summary>
/// 插件类型
/// </summary>
public enum PluginType
{
    /// <summary>
    /// 目录清理型 - 有子项树形配置
    /// </summary>
    DirectoryCleaner,
    
    /// <summary>
    /// 单一任务型 - 有参数配置
    /// </summary>
    SingleTask,
    
    /// <summary>
    /// 自定义UI型 - 完全自定义配置界面
    /// </summary>
    CustomUI,
    
    /// <summary>
    /// 简单型 - 无配置
    /// </summary>
    Simple
}
