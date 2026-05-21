using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using CleanTools.PluginHost.Loaders;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost.Discovery;

/// <summary>
/// 插件发现服务实现
/// </summary>
public class PluginDiscoveryService : IPluginDiscoveryService
{
    private readonly ILogger<PluginDiscoveryService> _logger;
    private readonly IPluginHost _host;
    private readonly PluginManifestReader _manifestReader;
    private readonly IPluginManifestValidator? _validator;

    public PluginDiscoveryService(
        ILogger<PluginDiscoveryService> logger,
        IPluginHost host,
        PluginManifestReader manifestReader,
        IPluginManifestValidator? validator = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _manifestReader = manifestReader ?? throw new ArgumentNullException(nameof(manifestReader));
        _validator = validator;
    }

    /// <summary>
    /// 发现所有可用插件
    /// </summary>
    public async Task<IReadOnlyList<DiscoveredPlugin>> DiscoverAllPluginsAsync()
    {
        var allPlugins = new List<DiscoveredPlugin>();

        _logger.LogInformation("开始发现所有插件...");

        // 1. 发现内置插件 (src/Plugins)
        var builtInPlugins = await DiscoverPluginsAsync(_host.PluginDirectory, ModuleSource.BuiltIn);
        allPlugins.AddRange(builtInPlugins);
        _logger.LogInformation("发现 {Count} 个内置插件", builtInPlugins.Count);

        // 2. 发现官方认证插件和社区插件 (plugins/Official, plugins/Community)
        // 开发环境：从源代码根目录查找
        // 生产环境：从应用程序目录查找
        var externalPluginsRoot = ResolveExternalPluginsRoot();
        _logger.LogDebug("外部插件根目录: {Dir}", externalPluginsRoot);

        // 2.1 发现官方认证插件
        var officialDir = Path.Combine(externalPluginsRoot, "plugins", PluginPathConstants.OfficialPluginFolder);
        if (Directory.Exists(officialDir))
        {
            var officialPlugins = await DiscoverPluginsAsync(officialDir, ModuleSource.Official);
            allPlugins.AddRange(officialPlugins);
            _logger.LogInformation("发现 {Count} 个官方认证插件", officialPlugins.Count);
        }
        else
        {
            _logger.LogDebug("官方插件目录不存在: {Dir}", officialDir);
        }

        // 2.2 发现社区插件
        var communityDir = Path.Combine(externalPluginsRoot, "plugins", PluginPathConstants.CommunityPluginFolder);
        if (Directory.Exists(communityDir))
        {
            var communityPlugins = await DiscoverPluginsAsync(communityDir, ModuleSource.Community);
            allPlugins.AddRange(communityPlugins);
            _logger.LogInformation("发现 {Count} 个社区插件", communityPlugins.Count);
        }
        else
        {
            _logger.LogDebug("社区插件目录不存在: {Dir}", communityDir);
        }

        _logger.LogInformation("插件发现完成，共发现 {Total} 个插件（有效: {Valid}, 无效: {Invalid}）",
            allPlugins.Count,
            allPlugins.Count(p => p.IsValid),
            allPlugins.Count(p => !p.IsValid));

        return allPlugins.AsReadOnly();
    }

    /// <summary>
    /// 解析外部插件（Official/Community）的根目录
    /// </summary>
    private string ResolveExternalPluginsRoot()
    {
#if DEBUG
        // 开发环境：从编译输出目录回退到项目根目录
        var projectRoot = Path.GetFullPath(Path.Combine(_host.RootDirectory, PluginPathConstants.DevProjectRootRelativePath));
        if (Directory.Exists(Path.Combine(projectRoot, "plugins")))
        {
            _logger.LogDebug("开发模式：使用项目根目录作为外部插件根目录: {Dir}", projectRoot);
            return projectRoot;
        }
#endif
        // 生产环境或回退：使用应用程序目录
        return _host.RootDirectory;
    }

    /// <summary>
    /// 从指定目录发现插件
    /// </summary>
    public async Task<IReadOnlyList<DiscoveredPlugin>> DiscoverPluginsAsync(string directory, ModuleSource source)
    {
        var plugins = new List<DiscoveredPlugin>();

        if (!Directory.Exists(directory))
        {
            _logger.LogWarning("插件目录不存在: {Directory}", directory);
            return plugins.AsReadOnly();
        }

        var pluginDirs = Directory.GetDirectories(directory);
        _logger.LogDebug("扫描目录 {Directory}，发现 {Count} 个子目录", directory, pluginDirs.Length);

        foreach (var pluginDir in pluginDirs)
        {
            var discovered = await DiscoverSinglePluginAsync(pluginDir, source);
            if (discovered != null)
            {
                plugins.Add(discovered);
            }
        }

        return plugins.AsReadOnly();
    }

    /// <summary>
    /// 发现单个插件
    /// </summary>
    private async Task<DiscoveredPlugin?> DiscoverSinglePluginAsync(string pluginDir, ModuleSource source)
    {
        try
        {
            // 确定实际的插件目录（处理开发环境的 bin/Debug 路径）
            var actualPluginDir = ResolveActualPluginDirectory(pluginDir);

            // 检查 plugin.json 是否存在
            var manifestPath = Path.Combine(actualPluginDir, "plugin.json");
            if (!File.Exists(manifestPath))
            {
                _logger.LogDebug("跳过目录（无 plugin.json）: {Dir}", pluginDir);
                return null;
            }

            // 读取并解析清单
            var manifest = await _manifestReader.ReadManifestFromDirectoryAsync(actualPluginDir);
            
            if (manifest == null)
            {
                // 清单解析失败
                return DiscoveredPlugin.CreateInvalid(
                    actualPluginDir,
                    source,
                    new[] { "plugin.json 解析失败或格式无效" });
            }

            // 如果清单没有指定 source，使用默认值
            if (manifest.Source == default)
            {
                manifest.Source = source;
            }

            // 使用验证器验证清单（如果可用）
            var errors = new List<string>();
            if (_validator != null)
            {
                var validationResult = _validator.Validate(manifest, actualPluginDir);
                if (!validationResult.IsValid)
                {
                    errors.AddRange(validationResult.ErrorMessages);
                }

                // 记录警告
                foreach (var warning in validationResult.WarningMessages)
                {
                    _logger.LogWarning("插件验证警告 [{PluginId}]: {Warning}", manifest.Id, warning);
                }
            }
            else
            {
                // 回退到简单验证：检查程序集文件是否存在
                var assemblyPath = Path.Combine(actualPluginDir, manifest.Assembly.Main);
                if (!File.Exists(assemblyPath))
                {
                    errors.Add($"插件程序集不存在: {manifest.Assembly.Main}");
                }
            }

            if (errors.Count > 0)
            {
                return DiscoveredPlugin.CreateWithErrors(actualPluginDir, manifest, source, errors);
            }

            _logger.LogDebug("发现有效插件: {Id} v{Version} ({Source})", 
                manifest.Id, manifest.Version, source);

            return DiscoveredPlugin.CreateValid(actualPluginDir, manifest, source);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "发现插件时出错: {Dir}", pluginDir);
            return DiscoveredPlugin.CreateInvalid(
                pluginDir,
                source,
                new[] { $"发现插件时出错: {ex.Message}" });
        }
    }

    /// <summary>
    /// 解析实际的插件目录（处理开发环境）
    /// </summary>
    private string ResolveActualPluginDirectory(string pluginDir)
    {
#if DEBUG
        // 开发环境：检查 bin/Debug/net8.0 或 net8.0-windows 子目录
        var debugBinDirWindows = Path.Combine(pluginDir, "bin", "Debug", "net8.0-windows");
        var debugBinDir = Path.Combine(pluginDir, "bin", "Debug", "net8.0");

        if (Directory.Exists(debugBinDirWindows) && 
            File.Exists(Path.Combine(debugBinDirWindows, "plugin.json")))
        {
            _logger.LogDebug("使用开发编译输出目录 (Windows): {Dir}", debugBinDirWindows);
            return debugBinDirWindows;
        }

        if (Directory.Exists(debugBinDir) && 
            File.Exists(Path.Combine(debugBinDir, "plugin.json")))
        {
            _logger.LogDebug("使用开发编译输出目录: {Dir}", debugBinDir);
            return debugBinDir;
        }
#endif
        return pluginDir;
    }
}
