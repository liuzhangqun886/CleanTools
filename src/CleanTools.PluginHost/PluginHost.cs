using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost;

/// <summary>
/// 插件宿主实现
/// </summary>
public class PluginHost : IPluginHost
{
    private readonly ILogger<PluginHost> _logger;
    private readonly Func<IEnumerable<PluginInfo>> _getLoadedPluginsFunc;
    private readonly Func<string, string, Task> _showMessageFunc;
    private readonly Func<string, string, Task<bool>> _showConfirmFunc;
    private readonly Func<string, NotificationType, Task> _showNotificationFunc;
    private readonly Func<string, Task> _navigateFunc;

    /// <summary>
    /// 宿主名称
    /// </summary>
    public string Name => "CleanTools";

    /// <summary>
    /// 宿主版本
    /// </summary>
    public string Version => "1.0.0";

    /// <summary>
    /// API 版本
    /// </summary>
    public string ApiVersion => "1.0";

    /// <summary>
    /// 应用程序根目录
    /// </summary>
    public string RootDirectory { get; }

    /// <summary>
    /// 数据目录
    /// </summary>
    public string DataDirectory { get; }

    /// <summary>
    /// 插件目录
    /// </summary>
    public string PluginDirectory { get; }

    /// <summary>
    /// 初始化插件宿主
    /// </summary>
    public PluginHost(
        ILogger<PluginHost> logger,
        Func<IEnumerable<PluginInfo>> getLoadedPluginsFunc,
        Func<string, string, Task> showMessageFunc,
        Func<string, string, Task<bool>> showConfirmFunc,
        Func<string, NotificationType, Task> showNotificationFunc,
        Func<string, Task> navigateFunc,
        string? rootDirectory = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _getLoadedPluginsFunc = getLoadedPluginsFunc ?? throw new ArgumentNullException(nameof(getLoadedPluginsFunc));
        _showMessageFunc = showMessageFunc ?? throw new ArgumentNullException(nameof(showMessageFunc));
        _showConfirmFunc = showConfirmFunc ?? throw new ArgumentNullException(nameof(showConfirmFunc));
        _showNotificationFunc = showNotificationFunc ?? throw new ArgumentNullException(nameof(showNotificationFunc));
        _navigateFunc = navigateFunc ?? throw new ArgumentNullException(nameof(navigateFunc));

        RootDirectory = rootDirectory ?? AppDomain.CurrentDomain.BaseDirectory;
        DataDirectory = Path.Combine(RootDirectory, PluginPathConstants.DataDirectoryName);

        // 开发环境：从源代码目录加载插件
        // 生产环境：从安装目录加载插件
#if DEBUG
        // 开发模式：从编译输出目录回退到源码 Plugins 目录
        var sourcePluginDir = Path.GetFullPath(Path.Combine(RootDirectory, PluginPathConstants.DevSourcePluginRelativePath));
        if (Directory.Exists(sourcePluginDir))
        {
            PluginDirectory = sourcePluginDir;
            _logger.LogInformation("开发模式：从源代码目录加载插件 = {Dir}", PluginDirectory);
        }
        else
        {
            PluginDirectory = Path.Combine(RootDirectory, PluginPathConstants.PluginDirectoryName);
            _logger.LogWarning("源代码插件目录不存在，使用默认目录: {Dir}", PluginDirectory);
        }
#else
        PluginDirectory = Path.Combine(RootDirectory, PluginPathConstants.PluginDirectoryName);
        _logger.LogInformation("生产模式：插件目录 = {Dir}", PluginDirectory);
#endif

        // 确保目录存在
        EnsureDirectoriesExist();
    }

    private void EnsureDirectoriesExist()
    {
        if (!Directory.Exists(DataDirectory))
        {
            Directory.CreateDirectory(DataDirectory);
            _logger.LogInformation("创建数据目录: {Path}", DataDirectory);
        }

        if (!Directory.Exists(PluginDirectory))
        {
            Directory.CreateDirectory(PluginDirectory);
            _logger.LogInformation("创建插件目录: {Path}", PluginDirectory);
        }
    }

    /// <summary>
    /// 获取已加载的插件列表
    /// </summary>
    public IEnumerable<PluginInfo> GetLoadedPlugins()
    {
        return _getLoadedPluginsFunc();
    }

    /// <summary>
    /// 检查插件是否已加载
    /// </summary>
    public Task<bool> IsPluginLoadedAsync(string pluginId)
    {
        if (string.IsNullOrWhiteSpace(pluginId))
            return Task.FromResult(false);

        var isLoaded = GetLoadedPlugins().Any(p => p.Id == pluginId);
        return Task.FromResult(isLoaded);
    }

    /// <summary>
    /// 显示消息对话框
    /// </summary>
    public Task ShowMessageAsync(string title, string message)
    {
        return _showMessageFunc(title, message);
    }

    /// <summary>
    /// 显示确认对话框
    /// </summary>
    public Task<bool> ShowConfirmAsync(string title, string message)
    {
        return _showConfirmFunc(title, message);
    }

    /// <summary>
    /// 显示通知
    /// </summary>
    public Task ShowNotificationAsync(string message, NotificationType type = NotificationType.Info)
    {
        return _showNotificationFunc(message, type);
    }

    /// <summary>
    /// 导航到指定页面
    /// </summary>
    public Task NavigateToPageAsync(string pageId)
    {
        return _navigateFunc(pageId);
    }
}
