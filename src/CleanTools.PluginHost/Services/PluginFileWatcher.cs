using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost.Services;

/// <summary>
/// 插件文件监视服务（仅 DEBUG 模式）
/// </summary>
public class PluginFileWatcher : IDisposable
{
    private readonly ILogger<PluginFileWatcher> _logger;
    private readonly PluginManager _pluginManager;
    private readonly List<FileSystemWatcher> _watchers = new();
    private readonly Dictionary<string, DateTime> _lastChangeTime = new();
    private readonly TimeSpan _debounceTime = TimeSpan.FromSeconds(2);
    private bool _disposed;

    public PluginFileWatcher(ILogger<PluginFileWatcher> logger, PluginManager pluginManager)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _pluginManager = pluginManager ?? throw new ArgumentNullException(nameof(pluginManager));
    }

    /// <summary>
    /// 开始监视插件目录
    /// </summary>
    /// <param name="directories">要监视的目录列表</param>
    public void StartWatching(IEnumerable<string> directories)
    {
#if !DEBUG
        _logger.LogDebug("文件监视仅在 DEBUG 模式下启用");
        return;
#else
        foreach (var directory in directories)
        {
            if (!Directory.Exists(directory))
            {
                _logger.LogWarning("监视目录不存在: {Directory}", directory);
                continue;
            }

            try
            {
                var watcher = new FileSystemWatcher(directory)
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                    Filter = "*.dll",
                    IncludeSubdirectories = true,
                    EnableRaisingEvents = true
                };

                watcher.Changed += OnFileChanged;
                watcher.Created += OnFileChanged;

                _watchers.Add(watcher);
                _logger.LogInformation("开始监视插件目录: {Directory}", directory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "创建文件监视器失败: {Directory}", directory);
            }
        }
#endif
    }

    /// <summary>
    /// 停止监视
    /// </summary>
    public void StopWatching()
    {
        foreach (var watcher in _watchers)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        }
        _watchers.Clear();
        _logger.LogInformation("已停止所有文件监视");
    }

    /// <summary>
    /// 文件变更处理
    /// </summary>
    private async void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        // 防抖：忽略短时间内的重复事件
        var now = DateTime.Now;
        if (_lastChangeTime.TryGetValue(e.FullPath, out var lastTime))
        {
            if (now - lastTime < _debounceTime)
            {
                return;
            }
        }
        _lastChangeTime[e.FullPath] = now;

        _logger.LogDebug("检测到文件变更: {Path}", e.FullPath);

        // 查找对应的插件
        var pluginId = FindPluginIdByPath(e.FullPath);
        if (string.IsNullOrEmpty(pluginId))
        {
            _logger.LogDebug("无法确定变更文件对应的插件: {Path}", e.FullPath);
            return;
        }

        _logger.LogInformation("触发插件热重载: {PluginId}", pluginId);

        try
        {
            await _pluginManager.ReloadPluginAsync(pluginId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "热重载插件失败: {PluginId}", pluginId);
        }
    }

    /// <summary>
    /// 根据文件路径查找插件ID
    /// </summary>
    private string? FindPluginIdByPath(string filePath)
    {
        foreach (var plugin in _pluginManager.GetAllPlugins())
        {
            var manifest = _pluginManager.GetPluginManifest(plugin.Info.Id);
            if (manifest != null)
            {
                // 检查文件是否在插件目录下
                var pluginDir = Path.GetDirectoryName(filePath);
                while (!string.IsNullOrEmpty(pluginDir))
                {
                    var manifestPath = Path.Combine(pluginDir, "plugin.json");
                    if (File.Exists(manifestPath))
                    {
                        return manifest.Id;
                    }
                    pluginDir = Path.GetDirectoryName(pluginDir);
                }
            }
        }
        return null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        StopWatching();
        GC.SuppressFinalize(this);
    }
}
