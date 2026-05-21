namespace CleanTools.PluginHost.Lifecycle;

/// <summary>
/// 插件生命周期管理器接口
/// </summary>
public interface IPluginLifecycleManager
{
    /// <summary>
    /// 获取插件当前状态
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <returns>插件状态</returns>
    PluginState GetState(string pluginId);

    /// <summary>
    /// 转换插件状态
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <param name="newState">新状态</param>
    /// <returns>是否成功</returns>
    Task<bool> TransitionAsync(string pluginId, PluginState newState);

    /// <summary>
    /// 设置插件错误状态
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <param name="error">错误信息</param>
    Task SetErrorStateAsync(string pluginId, Exception error);

    /// <summary>
    /// 重置插件状态（从错误状态恢复）
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    Task ResetStateAsync(string pluginId);

    /// <summary>
    /// 移除插件状态跟踪
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    void RemoveState(string pluginId);

    /// <summary>
    /// 状态变更事件
    /// </summary>
    event EventHandler<PluginStateChangedEventArgs>? StateChanged;
}

/// <summary>
/// 插件状态枚举
/// </summary>
public enum PluginState
{
    /// <summary>
    /// 未知状态
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// 已发现
    /// </summary>
    Discovered,

    /// <summary>
    /// 加载中
    /// </summary>
    Loading,

    /// <summary>
    /// 已加载
    /// </summary>
    Loaded,

    /// <summary>
    /// 初始化中
    /// </summary>
    Initializing,

    /// <summary>
    /// 就绪
    /// </summary>
    Ready,

    /// <summary>
    /// 已启用
    /// </summary>
    Enabled,

    /// <summary>
    /// 已禁用
    /// </summary>
    Disabled,

    /// <summary>
    /// 卸载中
    /// </summary>
    Unloading,

    /// <summary>
    /// 已卸载
    /// </summary>
    Unloaded,

    /// <summary>
    /// 错误
    /// </summary>
    Error
}

/// <summary>
/// 插件状态变更事件参数
/// </summary>
public class PluginStateChangedEventArgs : EventArgs
{
    /// <summary>
    /// 插件ID
    /// </summary>
    public required string PluginId { get; init; }

    /// <summary>
    /// 旧状态
    /// </summary>
    public PluginState OldState { get; init; }

    /// <summary>
    /// 新状态
    /// </summary>
    public PluginState NewState { get; init; }

    /// <summary>
    /// 错误信息（如果进入错误状态）
    /// </summary>
    public Exception? Error { get; init; }

    /// <summary>
    /// 状态变更时间
    /// </summary>
    public DateTime Timestamp { get; init; } = DateTime.Now;
}
