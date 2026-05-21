using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost;

/// <summary>
/// 插件上下文实现 - 开放架构
/// </summary>
public class PluginContext : IPluginContext
{
    private readonly List<IDisposable> _disposables = new();

    /// <summary>
    /// 插件唯一标识符
    /// </summary>
    public string PluginId { get; }

    /// <summary>
    /// 插件目录路径
    /// </summary>
    public string PluginDirectory { get; }

    /// <summary>
    /// 插件清单
    /// </summary>
    public PluginManifest Manifest { get; }

    /// <summary>
    /// 插件宿主服务
    /// </summary>
    public IPluginHost Host { get; }

    /// <summary>
    /// 服务提供者 - 完整访问宿主服务
    /// </summary>
    public IServiceProvider Services { get; }

    /// <summary>
    /// 日志服务
    /// </summary>
    public ILogger Logger { get; }

    /// <summary>
    /// 配置服务
    /// </summary>
    public IPluginConfiguration Configuration { get; }

    /// <summary>
    /// 初始化插件上下文
    /// </summary>
    public PluginContext(
        string pluginId,
        string pluginDirectory,
        PluginManifest manifest,
        IPluginHost host,
        IServiceProvider services,
        ILogger logger,
        IPluginConfiguration configuration)
    {
        PluginId = pluginId ?? throw new ArgumentNullException(nameof(pluginId));
        PluginDirectory = pluginDirectory ?? throw new ArgumentNullException(nameof(pluginDirectory));
        Manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
        Host = host ?? throw new ArgumentNullException(nameof(host));
        Services = services ?? throw new ArgumentNullException(nameof(services));
        Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        Configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// 获取服务实例
    /// </summary>
    public T? GetService<T>() where T : class
    {
        try
        {
            return Services.GetService(typeof(T)) as T;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "获取服务失败: {ServiceType}", typeof(T).Name);
            return null;
        }
    }

    /// <summary>
    /// 注册可释放资源
    /// </summary>
    public void RegisterDisposable(IDisposable resource)
    {
        if (resource == null)
            throw new ArgumentNullException(nameof(resource));

        lock (_disposables)
        {
            _disposables.Add(resource);
        }

        Logger.LogDebug("注册资源: {ResourceType}", resource.GetType().Name);
    }

    /// <summary>
    /// 释放所有已注册的资源
    /// </summary>
    public void ReleaseResources()
    {
        lock (_disposables)
        {
            foreach (var disposable in _disposables)
            {
                try
                {
                    disposable.Dispose();
                    Logger.LogDebug("释放资源: {ResourceType}", disposable.GetType().Name);
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "释放资源失败: {ResourceType}", disposable.GetType().Name);
                }
            }

            _disposables.Clear();
        }

        Logger.LogInformation("插件资源已释放: {PluginId}", PluginId);
    }
}
