using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace CleanTools.Plugins.Browser.Detection;

/// <summary>
/// 浏览器检测器实现
/// 支持从多个来源检测浏览器及其数据目录
/// </summary>
public class BrowserDetector : IBrowserDetector
{
    private readonly ILogger<BrowserDetector>? _logger;
    private readonly IBrowserPathResolver _pathResolver;
    private readonly Dictionary<string, BrowserConfig> _browserConfigs;
    private Dictionary<string, BrowserInfo>? _cachedBrowsers;

    /// <summary>
    /// 浏览器配置定义
    /// </summary>
    private class BrowserConfig
    {
        public string Name { get; set; } = string.Empty;
        public string DataPathTemplate { get; set; } = string.Empty;
        public BrowserEngine Engine { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public string ProfilePattern { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
    }

    public BrowserDetector(ILogger<BrowserDetector>? logger = null)
        : this(new BrowserPathResolver(null), logger)
    {
    }

    public BrowserDetector(IBrowserPathResolver pathResolver, ILogger<BrowserDetector>? logger = null)
    {
        _pathResolver = pathResolver ?? throw new ArgumentNullException(nameof(pathResolver));
        _logger = logger;
        _browserConfigs = InitializeBrowserConfigs();
    }

    private Dictionary<string, BrowserConfig> InitializeBrowserConfigs()
    {
        return new Dictionary<string, BrowserConfig>
        {
            ["chrome"] = new BrowserConfig
            {
                Name = "Google Chrome",
                DataPathTemplate = @"%LocalAppData%\Google\Chrome\User Data",
                Engine = BrowserEngine.Chromium,
                ProcessName = "chrome",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "GoogleChrome"
            },
            ["edge"] = new BrowserConfig
            {
                Name = "Microsoft Edge",
                DataPathTemplate = @"%LocalAppData%\Microsoft\Edge\User Data",
                Engine = BrowserEngine.Chromium,
                ProcessName = "msedge",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "MicrosoftEdge"
            },
            ["firefox"] = new BrowserConfig
            {
                Name = "Mozilla Firefox",
                DataPathTemplate = @"%AppData%\Mozilla\Firefox\Profiles",
                Engine = BrowserEngine.Firefox,
                ProcessName = "firefox",
                ProfilePattern = @".*",
                Icon = "Firefox"
            },
            ["360chrome"] = new BrowserConfig
            {
                Name = "360安全浏览器",
                DataPathTemplate = @"%LocalAppData%\360Chrome\Chrome\User Data",
                Engine = BrowserEngine.Chromium,
                ProcessName = "360Chrome",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "360Browser"
            },
            ["qqbrowser"] = new BrowserConfig
            {
                Name = "QQ浏览器",
                DataPathTemplate = @"%LocalAppData%\Tencent\QQBrowser\User Data",
                Engine = BrowserEngine.Chromium,
                ProcessName = "QQBrowser",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "QQBrowser"
            },
            // 新增浏览器支持
            ["opera"] = new BrowserConfig
            {
                Name = "Opera",
                DataPathTemplate = @"%AppData%\Opera Software\Opera Stable",
                Engine = BrowserEngine.Chromium,
                ProcessName = "opera",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "Opera"
            },
            ["operagx"] = new BrowserConfig
            {
                Name = "Opera GX",
                DataPathTemplate = @"%AppData%\Opera Software\Opera GX Stable",
                Engine = BrowserEngine.Chromium,
                ProcessName = "opera",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "OperaGX"
            },
            ["brave"] = new BrowserConfig
            {
                Name = "Brave",
                DataPathTemplate = @"%LocalAppData%\BraveSoftware\Brave-Browser\User Data",
                Engine = BrowserEngine.Chromium,
                ProcessName = "brave",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "Brave"
            },
            ["vivaldi"] = new BrowserConfig
            {
                Name = "Vivaldi",
                DataPathTemplate = @"%LocalAppData%\Vivaldi\User Data",
                Engine = BrowserEngine.Chromium,
                ProcessName = "vivaldi",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "Vivaldi"
            },
            ["arc"] = new BrowserConfig
            {
                Name = "Arc",
                DataPathTemplate = @"%LocalAppData%\Arc\User Data",
                Engine = BrowserEngine.Chromium,
                ProcessName = "Arc",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "Arc"
            },
            ["yandex"] = new BrowserConfig
            {
                Name = "Yandex Browser",
                DataPathTemplate = @"%LocalAppData%\Yandex\YandexBrowser\User Data",
                Engine = BrowserEngine.Chromium,
                ProcessName = "browser",
                ProfilePattern = @"^(Default|Profile \d+)$",
                Icon = "Yandex"
            }
        };
    }

    public Dictionary<string, BrowserInfo> DetectInstalledBrowsers()
    {
        if (_cachedBrowsers != null)
            return _cachedBrowsers;

        _cachedBrowsers = new Dictionary<string, BrowserInfo>();

        foreach (var (browserId, config) in _browserConfigs)
        {
            // 使用 PathResolver 获取所有可能的数据路径
            var dataPaths = _pathResolver.ResolveDataPaths(browserId);
            var primaryPath = dataPaths.FirstOrDefault(p => p.Exists);
            var isInstalled = primaryPath != null;
            var dataPath = primaryPath?.Path ?? Environment.ExpandEnvironmentVariables(config.DataPathTemplate);

            var browserInfo = new BrowserInfo
            {
                Id = browserId,
                Name = config.Name,
                DataPath = dataPath,
                Engine = config.Engine,
                ProcessName = config.ProcessName,
                IsInstalled = isInstalled,
                Icon = config.Icon,
                Profiles = primaryPath?.Profiles ?? new List<string>(),
                // 存储所有发现的数据路径
                AllDataPaths = dataPaths.Where(p => p.Exists).Select(p => p.Path).ToList()
            };

            _cachedBrowsers[browserId] = browserInfo;

            if (isInstalled)
            {
                _logger?.LogInformation("浏览器检测: {Name} - 已安装 (路径来源: {Source})",
                    config.Name, primaryPath!.Source);

                if (browserInfo.AllDataPaths.Count > 1)
                {
                    _logger?.LogDebug("发现多个数据目录: {Paths}",
                        string.Join(", ", browserInfo.AllDataPaths));
                }
            }
            else
            {
                _logger?.LogInformation("浏览器检测: {Name} - 未安装", config.Name);
            }
        }

        return _cachedBrowsers;
    }

    private List<string> GetProfilesForBrowser(string browserId, string dataPath, BrowserConfig config)
    {
        var profiles = new List<string>();

        try
        {
            if (config.Engine == BrowserEngine.Firefox)
            {
                // Firefox: 直接枚举 Profiles 目录下的所有子目录
                profiles = Directory.GetDirectories(dataPath)
                    .Select(Path.GetFileName)
                    .Where(name => !string.IsNullOrEmpty(name))
                    .ToList()!;
            }
            else
            {
                // Chromium: 匹配 Default 和 Profile N 目录
                var regex = new Regex(config.ProfilePattern);
                profiles = Directory.GetDirectories(dataPath)
                    .Select(Path.GetFileName)
                    .Where(name => !string.IsNullOrEmpty(name) && regex.IsMatch(name))
                    .ToList()!;
            }

            _logger?.LogDebug("浏览器 {Name} 发现 {Count} 个配置文件", config.Name, profiles.Count);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "枚举浏览器配置文件失败: {Browser}", config.Name);
        }

        return profiles;
    }

    public bool IsBrowserInstalled(string browserId)
    {
        var browsers = DetectInstalledBrowsers();
        return browsers.TryGetValue(browserId, out var info) && info.IsInstalled;
    }

    public string? GetBrowserDataPath(string browserId)
    {
        var browsers = DetectInstalledBrowsers();
        if (browsers.TryGetValue(browserId, out var info) && info.IsInstalled)
            return info.DataPath;
        return null;
    }

    public List<string> GetProfileDirectories(string browserId)
    {
        var browsers = DetectInstalledBrowsers();
        if (browsers.TryGetValue(browserId, out var info) && info.IsInstalled)
        {
            var profileDirs = new List<string>();

            // 遍历所有数据路径
            foreach (var dataPath in info.AllDataPaths)
            {
                var dataPaths = _pathResolver.ResolveDataPaths(browserId);
                var pathInfo = dataPaths.FirstOrDefault(p => p.Path == dataPath);
                var profiles = pathInfo?.Profiles ?? info.Profiles;

                foreach (var profile in profiles)
                {
                    var profilePath = Path.Combine(dataPath, profile);
                    if (Directory.Exists(profilePath) && !profileDirs.Contains(profilePath))
                    {
                        profileDirs.Add(profilePath);
                    }
                }
            }

            // 如果没有找到任何配置文件目录，使用主路径
            if (profileDirs.Count == 0)
            {
                profileDirs = info.Profiles
                    .Select(p => Path.Combine(info.DataPath, p))
                    .Where(Directory.Exists)
                    .ToList();
            }

            return profileDirs;
        }
        return new List<string>();
    }

    /// <summary>
    /// 获取路径解析器（用于添加自定义路径等操作）
    /// </summary>
    public IBrowserPathResolver PathResolver => _pathResolver;

    /// <summary>
    /// 清除缓存，强制重新检测
    /// </summary>
    public void ClearCache()
    {
        _cachedBrowsers = null;
    }
}
