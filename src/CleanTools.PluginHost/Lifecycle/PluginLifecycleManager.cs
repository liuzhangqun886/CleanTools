using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost.Lifecycle;

/// <summary>
/// 插件生命周期管理器实现
/// </summary>
public class PluginLifecycleManager : IPluginLifecycleManager
{
    private readonly ILogger<PluginLifecycleManager> _logger;
    private readonly Dictionary<string, PluginStateInfo> _pluginStates = new();
    private readonly object _lock = new();

    // 有效的状态转换表
    private static readonly Dictionary<PluginState, HashSet<PluginState>> ValidTransitions = new()
    {
        // Unknown 状态允许转换到任何初始状态（支持插件首次加载时跳过 Discovered）
        [PluginState.Unknown] = new() { PluginState.Discovered, PluginState.Loading, PluginState.Loaded, PluginState.Initializing, PluginState.Ready, PluginState.Enabled, PluginState.Disabled, PluginState.Error },
        [PluginState.Discovered] = new() { PluginState.Loading, PluginState.Error },
        [PluginState.Loading] = new() { PluginState.Loaded, PluginState.Error },
        [PluginState.Loaded] = new() { PluginState.Initializing, PluginState.Unloading, PluginState.Error },
        [PluginState.Initializing] = new() { PluginState.Ready, PluginState.Error },
        [PluginState.Ready] = new() { PluginState.Enabled, PluginState.Disabled, PluginState.Unloading, PluginState.Error },
        [PluginState.Enabled] = new() { PluginState.Disabled, PluginState.Unloading, PluginState.Error },
        [PluginState.Disabled] = new() { PluginState.Enabled, PluginState.Unloading, PluginState.Error },
        [PluginState.Unloading] = new() { PluginState.Unloaded, PluginState.Error },
        [PluginState.Unloaded] = new() { PluginState.Discovered }, // 允许重新加载
        [PluginState.Error] = new() { PluginState.Discovered } // 允许从错误状态重试
    };

    /// <summary>
    /// 状态变更事件
    /// </summary>
    public event EventHandler<PluginStateChangedEventArgs>? StateChanged;

    public PluginLifecycleManager(ILogger<PluginLifecycleManager> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 获取插件当前状态
    /// </summary>
    public PluginState GetState(string pluginId)
    {
        lock (_lock)
        {
            return _pluginStates.TryGetValue(pluginId, out var info) 
                ? info.State 
                : PluginState.Unknown;
        }
    }

    /// <summary>
    /// 转换插件状态
    /// </summary>
    public Task<bool> TransitionAsync(string pluginId, PluginState newState)
    {
        lock (_lock)
        {
            var currentState = GetState(pluginId);

            // 验证状态转换是否有效
            if (!IsValidTransition(currentState, newState))
            {
                _logger.LogError("无效的状态转换: {PluginId} {CurrentState} -> {NewState}",
                    pluginId, currentState, newState);
                throw new InvalidOperationException(
                    $"无效的状态转换: {currentState} -> {newState}");
            }

            // 更新状态
            var oldState = currentState;
            if (!_pluginStates.TryGetValue(pluginId, out var info))
            {
                info = new PluginStateInfo { PluginId = pluginId };
                _pluginStates[pluginId] = info;
            }

            info.State = newState;
            info.LastStateChange = DateTime.Now;
            info.Error = null; // 清除错误

            _logger.LogDebug("插件状态转换: {PluginId} {OldState} -> {NewState}",
                pluginId, oldState, newState);

            // 触发事件
            OnStateChanged(new PluginStateChangedEventArgs
            {
                PluginId = pluginId,
                OldState = oldState,
                NewState = newState
            });

            return Task.FromResult(true);
        }
    }

    /// <summary>
    /// 设置插件错误状态
    /// </summary>
    public Task SetErrorStateAsync(string pluginId, Exception error)
    {
        lock (_lock)
        {
            var currentState = GetState(pluginId);

            if (!_pluginStates.TryGetValue(pluginId, out var info))
            {
                info = new PluginStateInfo { PluginId = pluginId };
                _pluginStates[pluginId] = info;
            }

            var oldState = info.State;
            info.State = PluginState.Error;
            info.Error = error;
            info.LastStateChange = DateTime.Now;

            _logger.LogError(error, "插件进入错误状态: {PluginId}", pluginId);

            // 触发事件
            OnStateChanged(new PluginStateChangedEventArgs
            {
                PluginId = pluginId,
                OldState = oldState,
                NewState = PluginState.Error,
                Error = error
            });

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// 重置插件状态（从错误状态恢复）
    /// </summary>
    public Task ResetStateAsync(string pluginId)
    {
        lock (_lock)
        {
            if (_pluginStates.TryGetValue(pluginId, out var info) && info.State == PluginState.Error)
            {
                var oldState = info.State;
                info.State = PluginState.Discovered;
                info.Error = null;
                info.LastStateChange = DateTime.Now;

                _logger.LogInformation("插件状态重置: {PluginId} Error -> Discovered", pluginId);

                // 触发事件
                OnStateChanged(new PluginStateChangedEventArgs
                {
                    PluginId = pluginId,
                    OldState = oldState,
                    NewState = PluginState.Discovered
                });
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// 移除插件状态跟踪
    /// </summary>
    public void RemoveState(string pluginId)
    {
        lock (_lock)
        {
            if (_pluginStates.Remove(pluginId))
            {
                _logger.LogDebug("移除插件状态跟踪: {PluginId}", pluginId);
            }
        }
    }

    /// <summary>
    /// 检查状态转换是否有效
    /// </summary>
    private static bool IsValidTransition(PluginState from, PluginState to)
    {
        if (ValidTransitions.TryGetValue(from, out var validTargets))
        {
            return validTargets.Contains(to);
        }
        return false;
    }

    /// <summary>
    /// 触发状态变更事件
    /// </summary>
    private void OnStateChanged(PluginStateChangedEventArgs args)
    {
        StateChanged?.Invoke(this, args);
    }

    /// <summary>
    /// 插件状态信息
    /// </summary>
    private class PluginStateInfo
    {
        public required string PluginId { get; init; }
        public PluginState State { get; set; } = PluginState.Unknown;
        public DateTime LastStateChange { get; set; } = DateTime.Now;
        public Exception? Error { get; set; }
    }
}
