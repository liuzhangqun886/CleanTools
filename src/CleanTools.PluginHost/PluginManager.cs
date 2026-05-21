using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using CleanTools.PluginHost.Discovery;
using CleanTools.PluginHost.Lifecycle;
using CleanTools.PluginHost.Loaders;
using CleanTools.PluginHost.Services;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost;

/// <summary>
/// 插件管理器 - 完整生命周期管理
/// </summary>
public class PluginManager
{
    private readonly ILogger<PluginManager> _logger;
    private readonly IPluginHost _host;
    private readonly IServiceProvider _services;
    private readonly PluginManifestReader _manifestReader;
    private readonly PluginLoader _pluginLoader;
    private readonly IPluginDiscoveryService? _discoveryService;
    private readonly IPluginLifecycleManager? _lifecycleManager;
    private readonly IPluginStateRepository? _stateRepository;
    
    private readonly Dictionary<string, LoadedPlugin> _loadedPlugins = new();
    private Dictionary<string, bool>? _savedPluginStates;

    /// <summary>
    /// 插件加载事件
    /// </summary>
    public event EventHandler<PluginEventArgs>? PluginLoaded;

    /// <summary>
    /// 插件卸载事件
    /// </summary>
    public event EventHandler<PluginEventArgs>? PluginUnloaded;

    /// <summary>
    /// 插件重载开始事件
    /// </summary>
    public event EventHandler<PluginReloadEventArgs>? PluginReloading;

    /// <summary>
    /// 插件重载完成事件
    /// </summary>
    public event EventHandler<PluginReloadEventArgs>? PluginReloaded;

    public PluginManager(
        ILogger<PluginManager> logger,
        IPluginHost host,
        IServiceProvider services,
        PluginManifestReader manifestReader,
        PluginLoader pluginLoader,
        IPluginDiscoveryService? discoveryService = null,
        IPluginLifecycleManager? lifecycleManager = null,
        IPluginStateRepository? stateRepository = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _manifestReader = manifestReader ?? throw new ArgumentNullException(nameof(manifestReader));
        _pluginLoader = pluginLoader ?? throw new ArgumentNullException(nameof(pluginLoader));
        _discoveryService = discoveryService;
        _lifecycleManager = lifecycleManager;
        _stateRepository = stateRepository;
    }
    
    /// <summary>
    /// 获取插件状态仓储
    /// </summary>
    public IPluginStateRepository? StateRepository => _stateRepository;

    /// <summary>
    /// 获取生命周期管理器
    /// </summary>
    public IPluginLifecycleManager? LifecycleManager => _lifecycleManager;

    /// <summary>
    /// 加载所有插件
    /// </summary>
    public async Task LoadAllPluginsAsync()
    {
        _logger.LogInformation("开始加载插件，内置插件目录: {PluginDirectory}", _host.PluginDirectory);

        // 加载保存的插件状态
        await LoadSavedPluginStatesAsync();

        // 使用 DiscoveryService（如果可用）
        if (_discoveryService != null)
        {
            await LoadAllPluginsWithDiscoveryAsync();
        }
        else
        {
            await LoadAllPluginsLegacyAsync();
        }

        _logger.LogInformation("插件加载完成，共加载 {Count} 个插件", _loadedPlugins.Count);
    }

    /// <summary>
    /// 使用 DiscoveryService 加载所有插件
    /// </summary>
    private async Task LoadAllPluginsWithDiscoveryAsync()
    {
        _logger.LogInformation("使用 PluginDiscoveryService 发现插件...");

        var discoveredPlugins = await _discoveryService!.DiscoverAllPluginsAsync();

        foreach (var discovered in discoveredPlugins)
        {
            if (!discovered.IsValid)
            {
                _logger.LogWarning("跳过无效插件: {Dir}, 错误: {Errors}",
                    discovered.Directory,
                    string.Join("; ", discovered.ValidationErrors));
                continue;
            }

            if (discovered.Manifest == null)
            {
                _logger.LogWarning("跳过无清单插件: {Dir}", discovered.Directory);
                continue;
            }

            try
            {
                await LoadPluginAsync(discovered.Directory, discovered.Manifest);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载插件失败: {PluginId}", discovered.PluginId);
            }
        }
    }

    /// <summary>
    /// 传统方式加载所有插件（兼容旧代码）
    /// </summary>
    private async Task LoadAllPluginsLegacyAsync()
    {
        _logger.LogInformation("使用传统方式加载插件...");

        // 1. 加载内置插件
        await LoadPluginsFromDirectoryAsync(_host.PluginDirectory, SDK.Models.ModuleSource.BuiltIn);

        // 2. 加载第三方插件（Official 和 Community）
        var thirdPartyPluginsRoot = Path.Combine(_host.RootDirectory, "plugins");

        var officialDir = Path.Combine(thirdPartyPluginsRoot, PluginPathConstants.OfficialPluginFolder);
        if (Directory.Exists(officialDir))
        {
            _logger.LogInformation("加载官方认证插件，目录: {Dir}", officialDir);
            await LoadPluginsFromDirectoryAsync(officialDir, SDK.Models.ModuleSource.Official);
        }

        var communityDir = Path.Combine(thirdPartyPluginsRoot, PluginPathConstants.CommunityPluginFolder);
        if (Directory.Exists(communityDir))
        {
            _logger.LogInformation("加载社区插件，目录: {Dir}", communityDir);
            await LoadPluginsFromDirectoryAsync(communityDir, SDK.Models.ModuleSource.Community);
        }
    }

    /// <summary>
    /// 从指定目录加载插件
    /// </summary>
    private async Task LoadPluginsFromDirectoryAsync(string directory, SDK.Models.ModuleSource defaultSource)
    {
        if (!Directory.Exists(directory))
        {
            _logger.LogWarning("插件目录不存在: {Directory}", directory);
            return;
        }

        var pluginDirs = Directory.GetDirectories(directory);

        foreach (var pluginDir in pluginDirs)
        {
            try
            {
                // 开发环境：检查 bin/Debug/net8.0 或 net8.0-windows 子目录
                string actualPluginDir = pluginDir;
                
#if DEBUG
                // 优先检查 net8.0-windows（Windows 特定插件）
                var debugBinDirWindows = Path.Combine(pluginDir, "bin", "Debug", "net8.0-windows");
                var debugBinDir = Path.Combine(pluginDir, "bin", "Debug", "net8.0");
                
                if (Directory.Exists(debugBinDirWindows))
                {
                    actualPluginDir = debugBinDirWindows;
                    _logger.LogDebug("使用开发编译输出目录 (Windows): {Dir}", actualPluginDir);
                }
                else if (Directory.Exists(debugBinDir))
                {
                    actualPluginDir = debugBinDir;
                    _logger.LogDebug("使用开发编译输出目录: {Dir}", actualPluginDir);
                }
#endif

                // 读取插件清单
                var manifest = await _manifestReader.ReadManifestFromDirectoryAsync(actualPluginDir);
                if (manifest == null)
                {
                    _logger.LogWarning("插件目录缺少有效清单: {Dir}", actualPluginDir);
                    continue;
                }

                // 如果 manifest 没有指定 source，使用默认值
                if (manifest.Source == default)
                {
                    manifest.Source = defaultSource;
                }

                // 加载插件
                await LoadPluginAsync(actualPluginDir, manifest);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载插件失败: {PluginDir}", pluginDir);
            }
        }
    }

    /// <summary>
    /// 加载单个插件
    /// </summary>
    public async Task<bool> LoadPluginAsync(string pluginDirectory, PluginManifest manifest)
    {
        try
        {
            // 检查是否已加载
            if (_loadedPlugins.ContainsKey(manifest.Id))
            {
                _logger.LogWarning("插件已加载: {PluginId}", manifest.Id);
                return false;
            }

            _logger.LogInformation("正在加载插件: {PluginId} v{Version}", manifest.Id, manifest.Version);

            // 更新生命周期状态: Loading
            await UpdateLifecycleStateAsync(manifest.Id, PluginState.Loading);

            // 使用 PluginLoader 加载插件程序集
            var plugin = await _pluginLoader.LoadPluginAsync(pluginDirectory, manifest);
            if (plugin == null)
            {
                _logger.LogError("插件加载失败: {PluginId}", manifest.Id);
                await SetLifecycleErrorAsync(manifest.Id, new InvalidOperationException("插件程序集加载失败"));
                return false;
            }

            // 更新生命周期状态: Loaded
            await UpdateLifecycleStateAsync(manifest.Id, PluginState.Loaded);

            // 创建插件数据目录
            var pluginDataDir = Path.Combine(_host.DataDirectory, "Plugins", manifest.Id);
            if (!Directory.Exists(pluginDataDir))
            {
                Directory.CreateDirectory(pluginDataDir);
            }

            // 创建插件配置服务
            var configLogger = _services.GetService(typeof(ILogger<PluginConfiguration>)) as ILogger<PluginConfiguration>
                ?? throw new InvalidOperationException("无法获取配置日志服务");
            var configuration = new PluginConfiguration(manifest.Id, pluginDataDir, configLogger);
            await configuration.LoadAsync();

            // 创建插件上下文
            var pluginLogger = _services.GetService(typeof(ILoggerFactory)) as ILoggerFactory;
            var logger = pluginLogger?.CreateLogger(manifest.Id) 
                ?? throw new InvalidOperationException("无法创建插件日志");

            var context = new PluginContext(
                manifest.Id,
                pluginDirectory,
                manifest,
                _host,
                _services,
                logger,
                configuration);

            // 更新生命周期状态: Initializing
            await UpdateLifecycleStateAsync(manifest.Id, PluginState.Initializing);

            // 初始化插件
            await plugin.InitializeAsync(context);

            // 更新生命周期状态: Ready
            await UpdateLifecycleStateAsync(manifest.Id, PluginState.Ready);

            // 应用保存的启用状态
            var defaultEnabled = manifest.Enabled;
            var savedEnabled = GetSavedEnabledState(manifest.Id, defaultEnabled);
            plugin.Info.IsEnabled = savedEnabled;
            plugin.Info.InstallPath = pluginDirectory;
            _logger.LogDebug("插件 {PluginId} 启用状态: {Enabled} (默认: {Default}), 路径: {Path}", 
                manifest.Id, savedEnabled, defaultEnabled, pluginDirectory);

            // 加载用户保存的配置并合并到插件CleanItems
            try
            {
                var configService = _services.GetService(typeof(CleanTools.Core.Services.Config.IPluginConfigService)) 
                    as CleanTools.Core.Services.Config.IPluginConfigService;
                
                if (configService != null)
                {
                    var savedConfig = await configService.GetCleanItemsConfigAsync(manifest.Id);
                    if (savedConfig != null && savedConfig.Any())
                    {
                        var pluginCleanItems = plugin.GetCleanItems();
                        if (pluginCleanItems != null && pluginCleanItems.Any())
                        {
                            MergeCleanItemsConfig(pluginCleanItems, savedConfig);
                            _logger.LogInformation("已合并用户配置到插件: {PluginId}, Items={Count}", 
                                manifest.Id, pluginCleanItems.Count);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "合并用户配置失败: {PluginId}", manifest.Id);
            }

            // 保存加载信息
            var loadedPlugin = new LoadedPlugin
            {
                Plugin = plugin,
                Manifest = manifest,
                Context = context,
                Configuration = configuration,
                Directory = pluginDirectory
            };

            _loadedPlugins[manifest.Id] = loadedPlugin;

            _logger.LogInformation(
                "插件加载成功: {PluginName} (ID: {PluginId}, Version: {Version}, Source: {Source}, Enabled: {Enabled})",
                manifest.Name,
                manifest.Id,
                manifest.Version,
                manifest.Source,
                savedEnabled);

            // 更新生命周期状态: Enabled 或 Disabled
            var finalState = savedEnabled ? PluginState.Enabled : PluginState.Disabled;
            await UpdateLifecycleStateAsync(manifest.Id, finalState);

            // 触发事件
            PluginLoaded?.Invoke(this, new PluginEventArgs(plugin));

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载插件失败: {PluginId}", manifest.Id);
            await SetLifecycleErrorAsync(manifest.Id, ex);
            return false;
        }
    }

    /// <summary>
    /// 获取所有插件
    /// </summary>
    public IEnumerable<ICleanerPlugin> GetAllPlugins()
    {
        return _loadedPlugins.Values.Select(p => p.Plugin);
    }

    /// <summary>
    /// 获取所有已加载插件信息
    /// </summary>
    public IEnumerable<PluginInfo> GetAllPluginInfos()
    {
        return _loadedPlugins.Values.Select(p => p.Plugin.Info);
    }

    /// <summary>
    /// 获取启用的插件
    /// </summary>
    public IEnumerable<ICleanerPlugin> GetEnabledPlugins()
    {
        return _loadedPlugins.Values
            .Where(p => p.Plugin.Info.IsEnabled)
            .Select(p => p.Plugin);
    }

    /// <summary>
    /// 获取插件
    /// </summary>
    public ICleanerPlugin? GetPlugin(string pluginId)
    {
        return _loadedPlugins.TryGetValue(pluginId, out var loaded) ? loaded.Plugin : null;
    }

    /// <summary>
    /// 获取插件清单
    /// </summary>
    public PluginManifest? GetPluginManifest(string pluginId)
    {
        return _loadedPlugins.TryGetValue(pluginId, out var loaded) ? loaded.Manifest : null;
    }

    /// <summary>
    /// 卸载插件
    /// </summary>
    public async Task<bool> UnloadPluginAsync(string pluginId)
    {
        if (!_loadedPlugins.TryGetValue(pluginId, out var loaded))
        {
            _logger.LogWarning("插件未加载: {PluginId}", pluginId);
            return false;
        }

        try
        {
            _logger.LogInformation("正在卸载插件: {PluginId}", pluginId);

            // 释放插件上下文资源
            loaded.Context.ReleaseResources();

            // 保存插件配置
            try
            {
                await loaded.Configuration.SaveAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "保存插件配置失败: {PluginId}", pluginId);
            }

            // 释放插件资源
            await loaded.Plugin.DisposeAsync();

            // 卸载插件程序集
            _pluginLoader.UnloadPlugin(pluginId);

            // 移除插件
            _loadedPlugins.Remove(pluginId);

            _logger.LogInformation("插件卸载成功: {PluginId}", pluginId);

            // 触发事件
            PluginUnloaded?.Invoke(this, new PluginEventArgs(loaded.Plugin));

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "卸载插件失败: {PluginId}", pluginId);
            return false;
        }
    }

    /// <summary>
    /// 卸载所有插件
    /// </summary>
    public async Task UnloadAllPluginsAsync()
    {
        _logger.LogInformation("正在卸载所有插件");

        var pluginIds = _loadedPlugins.Keys.ToList();

        foreach (var pluginId in pluginIds)
        {
            await UnloadPluginAsync(pluginId);
        }

        _logger.LogInformation("所有插件已卸载");
    }

    /// <summary>
    /// 获取插件数量
    /// </summary>
    public int GetPluginCount()
    {
        return _loadedPlugins.Count;
    }

    /// <summary>
    /// 合并清理项配置
    /// </summary>
    private void MergeCleanItemsConfig(
        List<SDK.Models.CleanItemDefinition> current,
        List<SDK.Models.CleanItemDefinition> saved)
    {
        foreach (var currentItem in current)
        {
            var savedItem = saved.FirstOrDefault(s => s.Id == currentItem.Id);
            if (savedItem != null)
            {
                currentItem.Enabled = savedItem.Enabled;
                
                foreach (var currentSubItem in currentItem.SubItems)
                {
                    var savedSubItem = savedItem.SubItems.FirstOrDefault(s => s.Id == currentSubItem.Id);
                    if (savedSubItem != null)
                    {
                        currentSubItem.Enabled = savedSubItem.Enabled;
                    }
                }
            }
        }
    }

    /// <summary>
    /// 检查插件是否已加载
    /// </summary>
    public bool IsPluginLoaded(string pluginId)
    {
        return _loadedPlugins.ContainsKey(pluginId);
    }

    /// <summary>
    /// 更新插件生命周期状态
    /// </summary>
    private async Task UpdateLifecycleStateAsync(string pluginId, PluginState state)
    {
        if (_lifecycleManager != null)
        {
            try
            {
                await _lifecycleManager.TransitionAsync(pluginId, state);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "生命周期状态转换失败: {PluginId} -> {State}", pluginId, state);
            }
        }
    }

    /// <summary>
    /// 设置插件生命周期错误状态
    /// </summary>
    private async Task SetLifecycleErrorAsync(string pluginId, Exception error)
    {
        if (_lifecycleManager != null)
        {
            await _lifecycleManager.SetErrorStateAsync(pluginId, error);
        }
    }

    /// <summary>
    /// 重载插件
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <returns>是否成功</returns>
    public async Task<bool> ReloadPluginAsync(string pluginId)
    {
        if (!_loadedPlugins.TryGetValue(pluginId, out var loaded))
        {
            _logger.LogWarning("无法重载未加载的插件: {PluginId}", pluginId);
            return false;
        }

        _logger.LogInformation("开始重载插件: {PluginId}", pluginId);

        // 触发重载开始事件
        PluginReloading?.Invoke(this, new PluginReloadEventArgs { PluginId = pluginId });

        // 保存当前配置（配置文件会保留在磁盘上）
        try
        {
            await loaded.Configuration.SaveAsync();
            _logger.LogDebug("已保存插件配置: {PluginId}", pluginId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "保存插件配置失败: {PluginId}", pluginId);
        }

        // 保存清单和目录信息用于回滚
        var manifest = loaded.Manifest;
        var directory = loaded.Directory;
        var originalEnabled = loaded.Plugin.Info.IsEnabled;

        // 卸载插件
        var unloadSuccess = await UnloadPluginAsync(pluginId);
        if (!unloadSuccess)
        {
            _logger.LogError("重载失败：无法卸载插件: {PluginId}", pluginId);
            PluginReloaded?.Invoke(this, new PluginReloadEventArgs 
            { 
                PluginId = pluginId, 
                Success = false, 
                Error = new InvalidOperationException("无法卸载插件") 
            });
            return false;
        }

        // 重新加载插件
        var loadSuccess = await LoadPluginAsync(directory, manifest);
        if (!loadSuccess)
        {
            _logger.LogError("重载失败：无法重新加载插件，尝试回滚: {PluginId}", pluginId);
            
            // 尝试回滚：重新加载原插件
            var rollbackSuccess = await TryRollbackPluginAsync(pluginId, directory, manifest, originalEnabled);
            
            PluginReloaded?.Invoke(this, new PluginReloadEventArgs 
            { 
                PluginId = pluginId, 
                Success = false, 
                Error = new InvalidOperationException(rollbackSuccess 
                    ? "重载失败，已回滚到原状态" 
                    : "重载失败，回滚也失败") 
            });
            return false;
        }

        // 配置会在 LoadPluginAsync 中自动从磁盘加载
        _logger.LogDebug("插件配置已从磁盘恢复: {PluginId}", pluginId);

        _logger.LogInformation("插件重载成功: {PluginId}", pluginId);

        // 触发重载完成事件
        PluginReloaded?.Invoke(this, new PluginReloadEventArgs { PluginId = pluginId, Success = true });

        return true;
    }

    /// <summary>
    /// 加载保存的插件状态
    /// </summary>
    private async Task LoadSavedPluginStatesAsync()
    {
        if (_stateRepository == null)
        {
            _logger.LogDebug("PluginStateRepository 未配置，跳过状态加载");
            return;
        }

        try
        {
            _savedPluginStates = await _stateRepository.GetAllPluginStatesAsync();
            _logger.LogInformation("已加载 {Count} 个插件的保存状态", _savedPluginStates.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "加载插件状态失败，将使用默认状态");
            _savedPluginStates = new Dictionary<string, bool>();
        }
    }

    /// <summary>
    /// 获取插件的保存启用状态
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <param name="defaultEnabled">默认启用状态（来自 plugin.json）</param>
    /// <returns>应该使用的启用状态</returns>
    private bool GetSavedEnabledState(string pluginId, bool defaultEnabled)
    {
        if (_savedPluginStates != null && _savedPluginStates.TryGetValue(pluginId, out var savedEnabled))
        {
            _logger.LogDebug("使用保存的启用状态: {PluginId} = {Enabled}", pluginId, savedEnabled);
            return savedEnabled;
        }
        
        _logger.LogDebug("使用默认启用状态: {PluginId} = {Enabled}", pluginId, defaultEnabled);
        return defaultEnabled;
    }

    /// <summary>
    /// 设置插件启用状态并持久化
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <param name="enabled">是否启用</param>
    public async Task SetPluginEnabledAsync(string pluginId, bool enabled)
    {
        if (!_loadedPlugins.TryGetValue(pluginId, out var loaded))
        {
            _logger.LogWarning("插件未加载: {PluginId}", pluginId);
            return;
        }

        // 更新插件状态
        loaded.Plugin.Info.IsEnabled = enabled;
        _logger.LogInformation("插件 {PluginId} 已{Action}", pluginId, enabled ? "启用" : "禁用");

        // 持久化状态
        if (_stateRepository != null)
        {
            try
            {
                await _stateRepository.SavePluginEnabledAsync(pluginId, enabled);
                _logger.LogDebug("已保存插件启用状态: {PluginId} = {Enabled}", pluginId, enabled);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "保存插件启用状态失败: {PluginId}", pluginId);
            }
        }

        // 更新生命周期状态
        var newState = enabled ? PluginState.Enabled : PluginState.Disabled;
        await UpdateLifecycleStateAsync(pluginId, newState);
    }

    /// <summary>
    /// 获取插件启用状态
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <returns>是否启用，如果插件未加载返回 null</returns>
    public bool? GetPluginEnabled(string pluginId)
    {
        if (_loadedPlugins.TryGetValue(pluginId, out var loaded))
        {
            return loaded.Plugin.Info.IsEnabled;
        }
        return null;
    }

    /// <summary>
    /// 尝试回滚插件到原状态
    /// </summary>
    private async Task<bool> TryRollbackPluginAsync(
        string pluginId, 
        string directory, 
        PluginManifest manifest,
        bool originalEnabled)
    {
        _logger.LogWarning("尝试回滚插件: {PluginId}", pluginId);

        try
        {
            // 尝试重新加载原插件
            var success = await LoadPluginAsync(directory, manifest);
            if (success)
            {
                // 恢复原启用状态
                if (_loadedPlugins.TryGetValue(pluginId, out var loaded))
                {
                    loaded.Plugin.Info.IsEnabled = originalEnabled;
                }
                _logger.LogInformation("插件回滚成功: {PluginId}", pluginId);
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "插件回滚失败: {PluginId}", pluginId);
        }

        _logger.LogError("插件回滚失败，插件将处于未加载状态: {PluginId}", pluginId);
        return false;
    }
}

/// <summary>
/// 插件重载事件参数
/// </summary>
public class PluginReloadEventArgs : EventArgs
{
    /// <summary>
    /// 插件ID
    /// </summary>
    public required string PluginId { get; init; }

    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// 错误信息（如果失败）
    /// </summary>
    public Exception? Error { get; init; }
}

/// <summary>
/// 已加载的插件信息
/// </summary>
internal class LoadedPlugin
{
    public required ICleanerPlugin Plugin { get; init; }
    public required PluginManifest Manifest { get; init; }
    public required PluginContext Context { get; init; }
    public required IPluginConfiguration Configuration { get; init; }
    public required string Directory { get; init; }
}

/// <summary>
/// 插件事件参数
/// </summary>
public class PluginEventArgs : EventArgs
{
    public ICleanerPlugin Plugin { get; }

    public PluginEventArgs(ICleanerPlugin plugin)
    {
        Plugin = plugin ?? throw new ArgumentNullException(nameof(plugin));
    }
}
