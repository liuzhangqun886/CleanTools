using System.Reflection;
using System.Runtime.Loader;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost.Loaders;

/// <summary>
/// 插件加载器 - 负责加载插件程序集
/// </summary>
public class PluginLoader
{
    private readonly ILogger<PluginLoader> _logger;
    private readonly IServiceProvider _services;
    private readonly Dictionary<string, PluginLoadContext> _loadContexts = new();
    private readonly Version _hostVersion;

    public PluginLoader(ILogger<PluginLoader> logger, IServiceProvider services, string hostVersion = "1.0.0")
    {
        _logger = logger;
        _services = services;
        _hostVersion = Version.Parse(hostVersion);
    }

    /// <summary>
    /// 加载插件
    /// </summary>
    /// <param name="pluginDirectory">插件目录</param>
    /// <param name="manifest">插件清单</param>
    /// <returns>插件实例</returns>
    public async Task<ICleanerPlugin?> LoadPluginAsync(string pluginDirectory, PluginManifest manifest)
    {
        try
        {
            // 验证版本兼容性
            if (!ValidateCompatibility(manifest))
            {
                return null;
            }

            // 构建程序集路径
            var assemblyPath = Path.Combine(pluginDirectory, manifest.Assembly.Main);
            if (!File.Exists(assemblyPath))
            {
                _logger.LogError("插件程序集不存在: {Path}", assemblyPath);
                return null;
            }

            // 创建独立的加载上下文
            var loadContext = new PluginLoadContext(assemblyPath, _logger);
            _loadContexts[manifest.Id] = loadContext;

            // 加载程序集
            var assembly = loadContext.LoadFromAssemblyPath(assemblyPath);
            _logger.LogInformation("已加载插件程序集: {Assembly}", assembly.FullName);

            // 查找入口类
            var entryType = assembly.GetType(manifest.Assembly.EntryClass);
            if (entryType == null)
            {
                _logger.LogError("找不到入口类: {EntryClass}", manifest.Assembly.EntryClass);
                return null;
            }

            // 验证类型实现了 ICleanerPlugin 接口
            if (!typeof(ICleanerPlugin).IsAssignableFrom(entryType))
            {
                _logger.LogError("入口类未实现 ICleanerPlugin 接口: {EntryClass}", manifest.Assembly.EntryClass);
                return null;
            }

            // 使用依赖注入创建实例
            var plugin = ActivatorUtilities.CreateInstance(_services, entryType) as ICleanerPlugin;
            if (plugin == null)
            {
                _logger.LogError("无法创建插件实例: {EntryClass}", manifest.Assembly.EntryClass);
                return null;
            }

            _logger.LogInformation("成功加载插件: {Id} v{Version}", manifest.Id, manifest.Version);
            return plugin;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载插件失败: {Id}", manifest.Id);
            return null;
        }
    }

    /// <summary>
    /// 验证插件与宿主的版本兼容性
    /// </summary>
    private bool ValidateCompatibility(PluginManifest manifest)
    {
        try
        {
            var minVersion = Version.Parse(manifest.Compatibility.MinHostVersion);
            if (_hostVersion < minVersion)
            {
                _logger.LogWarning("插件 {Id} 要求最低宿主版本 {MinVersion}，当前版本 {HostVersion}",
                    manifest.Id, manifest.Compatibility.MinHostVersion, _hostVersion);
                return false;
            }

            if (!string.IsNullOrEmpty(manifest.Compatibility.MaxHostVersion))
            {
                var maxVersion = Version.Parse(manifest.Compatibility.MaxHostVersion);
                if (_hostVersion > maxVersion)
                {
                    _logger.LogWarning("插件 {Id} 最高支持宿主版本 {MaxVersion}，当前版本 {HostVersion}",
                        manifest.Id, manifest.Compatibility.MaxHostVersion, _hostVersion);
                    return false;
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "插件 {Id} 版本兼容性检查失败，将尝试加载", manifest.Id);
            return true; // 解析失败时允许加载
        }
    }

    /// <summary>
    /// 卸载插件
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    public void UnloadPlugin(string pluginId)
    {
        if (_loadContexts.TryGetValue(pluginId, out var context))
        {
            try
            {
                context.Unload();
                _loadContexts.Remove(pluginId);
                _logger.LogInformation("已卸载插件: {PluginId}", pluginId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "卸载插件失败: {PluginId}", pluginId);
            }
        }
    }

    /// <summary>
    /// 卸载所有插件
    /// </summary>
    public void UnloadAll()
    {
        var pluginIds = _loadContexts.Keys.ToList();
        foreach (var pluginId in pluginIds)
        {
            UnloadPlugin(pluginId);
        }
    }
}

/// <summary>
/// 插件加载上下文 - 隔离插件程序集
/// </summary>
internal class PluginLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;
    private readonly ILogger _logger;

    public PluginLoadContext(string pluginPath, ILogger logger) : base(isCollectible: true)
    {
        _resolver = new AssemblyDependencyResolver(pluginPath);
        _logger = logger;
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        // 优先从宿主加载共享程序集（SDK）
        if (IsSharedAssembly(assemblyName))
        {
            _logger.LogDebug("从宿主加载共享程序集: {Assembly}", assemblyName.Name);
            return null; // 返回 null 让运行时从默认上下文加载
        }

        // 解析插件自己的依赖
        var assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
        if (assemblyPath != null)
        {
            _logger.LogDebug("加载插件依赖: {Assembly} from {Path}", assemblyName.Name, assemblyPath);
            return LoadFromAssemblyPath(assemblyPath);
        }

        return null;
    }

    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        var libraryPath = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        if (libraryPath != null)
        {
            return LoadUnmanagedDllFromPath(libraryPath);
        }

        return IntPtr.Zero;
    }

    /// <summary>
    /// 判断是否为共享程序集（SDK）
    /// </summary>
    private static bool IsSharedAssembly(AssemblyName assemblyName)
    {
        var name = assemblyName.Name ?? string.Empty;

        // SDK 程序集应该从宿主加载
        if (name.StartsWith("CleanTools.SDK", StringComparison.OrdinalIgnoreCase))
            return true;

        // 系统程序集
        if (name.StartsWith("System.", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase) ||
            name == "netstandard" ||
            name == "mscorlib")
            return true;

        return false;
    }
}
