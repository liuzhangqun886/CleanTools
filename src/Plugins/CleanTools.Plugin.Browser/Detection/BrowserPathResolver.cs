using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CleanTools.Plugins.Browser.Detection;

/// <summary>
/// 浏览器路径解析器实现
/// 支持从注册表、配置文件、默认路径等多个来源发现浏览器数据目录
/// </summary>
public partial class BrowserPathResolver : IBrowserPathResolver
{
    private readonly ILogger<BrowserPathResolver>? _logger;
    private readonly string _customPathsFile;
    private readonly Dictionary<string, List<BrowserDataPath>> _customPaths = new();
    private readonly Dictionary<string, BrowserPathConfig> _browserPathConfigs;

    /// <summary>
    /// 浏览器路径配置
    /// </summary>
    private class BrowserPathConfig
    {
        /// <summary>
        /// 默认数据路径模板（支持环境变量）
        /// </summary>
        public List<string> DefaultPaths { get; set; } = new();

        /// <summary>
        /// 注册表路径（用于读取安装目录）
        /// </summary>
        public List<RegistryPathInfo> RegistryPaths { get; set; } = new();

        /// <summary>
        /// 浏览器配置文件路径（用于读取自定义数据目录）
        /// </summary>
        public string? LocalStateFile { get; set; }

        /// <summary>
        /// 便携版可能的安装路径模式
        /// </summary>
        public List<string> PortablePatterns { get; set; } = new();

        /// <summary>
        /// 引擎类型
        /// </summary>
        public BrowserEngine Engine { get; set; }
    }

    private class RegistryPathInfo
    {
        public string Key { get; set; } = string.Empty;
        public string ValueName { get; set; } = string.Empty;
        public bool IsUserDataPath { get; set; }
    }

    public BrowserPathResolver(ILogger<BrowserPathResolver>? logger = null, string? configDirectory = null)
    {
        _logger = logger;
        var configDir = configDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CleanTools", "BrowserPlugin");
        Directory.CreateDirectory(configDir);
        _customPathsFile = Path.Combine(configDir, "custom_paths.json");
        _browserPathConfigs = InitializeBrowserPathConfigs();
    }

    private Dictionary<string, BrowserPathConfig> InitializeBrowserPathConfigs()
    {
        return new Dictionary<string, BrowserPathConfig>
        {
            ["chrome"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%LocalAppData%\Google\Chrome\User Data",
                    @"%ProgramFiles%\Google\Chrome\User Data",
                    @"%ProgramFiles(x86)%\Google\Chrome\User Data"
                },
                RegistryPaths = new List<RegistryPathInfo>
                {
                    new() { Key = @"SOFTWARE\Google\Chrome\BLBeacon", ValueName = "path", IsUserDataPath = false },
                    new() { Key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe", ValueName = "", IsUserDataPath = false }
                },
                LocalStateFile = "Local State",
                PortablePatterns = new List<string> { @"*\GoogleChromePortable\Data\profile" },
                Engine = BrowserEngine.Chromium
            },
            ["edge"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%LocalAppData%\Microsoft\Edge\User Data"
                },
                RegistryPaths = new List<RegistryPathInfo>
                {
                    new() { Key = @"SOFTWARE\Microsoft\Edge\BLBeacon", ValueName = "path", IsUserDataPath = false }
                },
                LocalStateFile = "Local State",
                Engine = BrowserEngine.Chromium
            },
            ["firefox"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%AppData%\Mozilla\Firefox\Profiles"
                },
                RegistryPaths = new List<RegistryPathInfo>
                {
                    new() { Key = @"SOFTWARE\Mozilla\Mozilla Firefox", ValueName = "CurrentVersion", IsUserDataPath = false }
                },
                PortablePatterns = new List<string> { @"*\FirefoxPortable\Data\profile" },
                Engine = BrowserEngine.Firefox
            },
            ["360chrome"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%LocalAppData%\360Chrome\Chrome\User Data",
                    @"%LocalAppData%\360se6\User Data"
                },
                RegistryPaths = new List<RegistryPathInfo>
                {
                    new() { Key = @"SOFTWARE\360\360se6", ValueName = "DefaultPath", IsUserDataPath = true }
                },
                Engine = BrowserEngine.Chromium
            },
            ["qqbrowser"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%LocalAppData%\Tencent\QQBrowser\User Data"
                },
                RegistryPaths = new List<RegistryPathInfo>
                {
                    new() { Key = @"SOFTWARE\Tencent\QQBrowser", ValueName = "InstallDir", IsUserDataPath = false }
                },
                Engine = BrowserEngine.Chromium
            },
            ["opera"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%AppData%\Opera Software\Opera Stable"
                },
                RegistryPaths = new List<RegistryPathInfo>
                {
                    new() { Key = @"SOFTWARE\Opera Software", ValueName = "Last Install Path", IsUserDataPath = false }
                },
                Engine = BrowserEngine.Chromium
            },
            ["operagx"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%AppData%\Opera Software\Opera GX Stable"
                },
                Engine = BrowserEngine.Chromium
            },
            ["brave"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%LocalAppData%\BraveSoftware\Brave-Browser\User Data"
                },
                RegistryPaths = new List<RegistryPathInfo>
                {
                    new() { Key = @"SOFTWARE\BraveSoftware\Brave-Browser", ValueName = "", IsUserDataPath = false }
                },
                Engine = BrowserEngine.Chromium
            },
            ["vivaldi"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%LocalAppData%\Vivaldi\User Data"
                },
                RegistryPaths = new List<RegistryPathInfo>
                {
                    new() { Key = @"SOFTWARE\Vivaldi", ValueName = "", IsUserDataPath = false }
                },
                Engine = BrowserEngine.Chromium
            },
            ["arc"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%LocalAppData%\Arc\User Data"
                },
                Engine = BrowserEngine.Chromium
            },
            ["yandex"] = new BrowserPathConfig
            {
                DefaultPaths = new List<string>
                {
                    @"%LocalAppData%\Yandex\YandexBrowser\User Data"
                },
                RegistryPaths = new List<RegistryPathInfo>
                {
                    new() { Key = @"SOFTWARE\Yandex\YandexBrowser", ValueName = "", IsUserDataPath = false }
                },
                Engine = BrowserEngine.Chromium
            }
        };
    }

    public List<BrowserDataPath> ResolveDataPaths(string browserId)
    {
        var results = new List<BrowserDataPath>();

        if (!_browserPathConfigs.TryGetValue(browserId, out var config))
        {
            _logger?.LogWarning("未知的浏览器ID: {BrowserId}", browserId);
            return results;
        }

        // 1. 用户自定义路径（最高优先级）
        if (_customPaths.TryGetValue(browserId, out var customPaths))
        {
            foreach (var customPath in customPaths)
            {
                customPath.Exists = Directory.Exists(customPath.Path);
                customPath.Priority = 0;
                if (customPath.Exists)
                {
                    customPath.Profiles = GetProfiles(customPath.Path, config.Engine);
                }
                results.Add(customPath);
            }
        }

        // 2. 从注册表读取（仅 Windows）
        if (OperatingSystem.IsWindows())
        {
            var registryPaths = ResolveFromRegistry(browserId, config);
            foreach (var path in registryPaths)
            {
                path.Priority = 1;
                results.Add(path);
            }
        }

        // 3. 从浏览器配置文件读取（如 Local State）
        var configPaths = ResolveFromBrowserConfig(browserId, config);
        foreach (var path in configPaths)
        {
            path.Priority = 2;
            results.Add(path);
        }

        // 4. 默认路径
        foreach (var template in config.DefaultPaths)
        {
            var expandedPath = Environment.ExpandEnvironmentVariables(template);
            var exists = Directory.Exists(expandedPath);
            results.Add(new BrowserDataPath
            {
                Path = expandedPath,
                Source = PathSource.Default,
                Exists = exists,
                Priority = 3,
                Profiles = exists ? GetProfiles(expandedPath, config.Engine) : new List<string>()
            });
        }

        // 5. 便携版检测
        var portablePaths = ResolvePortablePaths(browserId, config);
        foreach (var path in portablePaths)
        {
            path.Priority = 4;
            results.Add(path);
        }

        // 去重并按优先级排序
        return results
            .GroupBy(p => p.Path.ToLowerInvariant())
            .Select(g => g.OrderBy(p => p.Priority).First())
            .OrderBy(p => p.Priority)
            .ThenByDescending(p => p.Exists)
            .ToList();
    }

    public string? GetPrimaryDataPath(string browserId)
    {
        var paths = ResolveDataPaths(browserId);
        return paths.FirstOrDefault(p => p.Exists)?.Path;
    }

    [SupportedOSPlatform("windows")]
    private List<BrowserDataPath> ResolveFromRegistry(string browserId, BrowserPathConfig config)
    {
        var results = new List<BrowserDataPath>();

        foreach (var regInfo in config.RegistryPaths)
        {
            try
            {
                // 尝试 HKCU 和 HKLM
                foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
                {
                    using var key = hive.OpenSubKey(regInfo.Key);
                    if (key == null) continue;

                    var value = key.GetValue(regInfo.ValueName) as string;
                    if (string.IsNullOrEmpty(value)) continue;

                    string dataPath;
                    if (regInfo.IsUserDataPath)
                    {
                        dataPath = value;
                    }
                    else
                    {
                        // 从安装路径推断用户数据路径
                        dataPath = InferUserDataPath(browserId, value, config);
                    }

                    if (!string.IsNullOrEmpty(dataPath))
                    {
                        var exists = Directory.Exists(dataPath);
                        results.Add(new BrowserDataPath
                        {
                            Path = dataPath,
                            Source = PathSource.Registry,
                            Exists = exists,
                            Profiles = exists ? GetProfiles(dataPath, config.Engine) : new List<string>()
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "读取注册表失败: {Key}", regInfo.Key);
            }
        }

        return results;
    }

    private string InferUserDataPath(string browserId, string installPath, BrowserPathConfig config)
    {
        // 从安装路径推断用户数据路径
        // 例如: C:\Program Files\Google\Chrome\Application\chrome.exe -> 需要找 User Data

        // 检查安装目录下是否有 User Data
        var installDir = Path.GetDirectoryName(installPath) ?? installPath;
        var possiblePaths = new[]
        {
            Path.Combine(installDir, "User Data"),
            Path.Combine(Directory.GetParent(installDir)?.FullName ?? installDir, "User Data")
        };

        foreach (var path in possiblePaths)
        {
            if (Directory.Exists(path))
                return path;
        }

        // 如果找不到，返回第一个默认路径
        return config.DefaultPaths.FirstOrDefault() ?? string.Empty;
    }

    private List<BrowserDataPath> ResolveFromBrowserConfig(string browserId, BrowserPathConfig config)
    {
        var results = new List<BrowserDataPath>();

        if (string.IsNullOrEmpty(config.LocalStateFile))
            return results;

        // 先找到默认的 User Data 目录
        foreach (var template in config.DefaultPaths)
        {
            var userDataPath = Environment.ExpandEnvironmentVariables(template);
            var localStatePath = Path.Combine(userDataPath, config.LocalStateFile);

            if (!File.Exists(localStatePath))
                continue;

            try
            {
                var json = File.ReadAllText(localStatePath);
                using var doc = JsonDocument.Parse(json);

                // Chromium 浏览器的 Local State 可能包含其他配置文件路径
                if (doc.RootElement.TryGetProperty("profile", out var profile) &&
                    profile.TryGetProperty("info_cache", out var infoCache))
                {
                    foreach (var prop in infoCache.EnumerateObject())
                    {
                        // 配置文件名就是子目录名
                        var profilePath = Path.Combine(userDataPath, prop.Name);
                        if (Directory.Exists(profilePath))
                        {
                            _logger?.LogDebug("从 Local State 发现配置文件: {Profile}", prop.Name);
                        }
                    }
                }

                // 检查是否有自定义用户数据目录的配置
                // 这通常通过命令行参数 --user-data-dir 设置
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "解析 Local State 文件失败: {Path}", localStatePath);
            }
        }

        return results;
    }

    private List<BrowserDataPath> ResolvePortablePaths(string browserId, BrowserPathConfig config)
    {
        var results = new List<BrowserDataPath>();

        foreach (var pattern in config.PortablePatterns)
        {
            // 检查常见的便携版安装位置
            var searchDirs = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\"
            };

            foreach (var searchDir in searchDirs)
            {
                try
                {
                    // 简单的通配符匹配
                    var regex = PatternToRegex(pattern);
                    var dirs = Directory.GetDirectories(searchDir, "*", SearchOption.TopDirectoryOnly);

                    foreach (var dir in dirs)
                    {
                        var testPath = Path.Combine(dir, pattern.Replace("*\\", ""));
                        if (Directory.Exists(testPath))
                        {
                            results.Add(new BrowserDataPath
                            {
                                Path = testPath,
                                Source = PathSource.Portable,
                                Exists = true,
                                Label = "便携版",
                                Profiles = GetProfiles(testPath, config.Engine)
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogDebug(ex, "搜索便携版路径失败: {Dir}", searchDir);
                }
            }
        }

        return results;
    }

    private List<string> GetProfiles(string dataPath, BrowserEngine engine)
    {
        var profiles = new List<string>();

        try
        {
            if (engine == BrowserEngine.Firefox)
            {
                // Firefox: 直接枚举所有子目录
                profiles = Directory.GetDirectories(dataPath)
                    .Select(Path.GetFileName)
                    .Where(name => !string.IsNullOrEmpty(name))
                    .ToList()!;
            }
            else
            {
                // Chromium: 匹配 Default 和 Profile N
                var regex = ProfileRegex();
                profiles = Directory.GetDirectories(dataPath)
                    .Select(Path.GetFileName)
                    .Where(name => !string.IsNullOrEmpty(name) && regex.IsMatch(name))
                    .ToList()!;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "获取配置文件列表失败: {Path}", dataPath);
        }

        return profiles;
    }

    [GeneratedRegex(@"^(Default|Profile \d+)$")]
    private static partial Regex ProfileRegex();

    private static Regex PatternToRegex(string pattern)
    {
        var escaped = Regex.Escape(pattern)
            .Replace("\\*", ".*")
            .Replace("\\?", ".");
        return new Regex($"^{escaped}$", RegexOptions.IgnoreCase);
    }

    #region 自定义路径管理

    public void AddCustomPath(string browserId, string path, string? label = null)
    {
        if (!_customPaths.ContainsKey(browserId))
            _customPaths[browserId] = new List<BrowserDataPath>();

        // 检查是否已存在
        if (_customPaths[browserId].Any(p => p.Path.Equals(path, StringComparison.OrdinalIgnoreCase)))
            return;

        var exists = Directory.Exists(path);
        var engine = _browserPathConfigs.TryGetValue(browserId, out var config)
            ? config.Engine
            : BrowserEngine.Chromium;

        _customPaths[browserId].Add(new BrowserDataPath
        {
            Path = path,
            Source = PathSource.Custom,
            Label = label,
            Exists = exists,
            Priority = 0,
            Profiles = exists ? GetProfiles(path, engine) : new List<string>()
        });

        _logger?.LogInformation("添加自定义路径: {Browser} -> {Path}", browserId, path);
    }

    public void RemoveCustomPath(string browserId, string path)
    {
        if (_customPaths.TryGetValue(browserId, out var paths))
        {
            paths.RemoveAll(p => p.Path.Equals(path, StringComparison.OrdinalIgnoreCase));
            _logger?.LogInformation("移除自定义路径: {Browser} -> {Path}", browserId, path);
        }
    }

    public List<BrowserDataPath> GetCustomPaths(string browserId)
    {
        return _customPaths.TryGetValue(browserId, out var paths)
            ? paths.ToList()
            : new List<BrowserDataPath>();
    }

    public async Task SaveCustomPathsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var data = _customPaths.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.Select(p => new { p.Path, p.Label }).ToList()
            );

            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_customPathsFile, json, cancellationToken);
            _logger?.LogInformation("自定义路径配置已保存");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "保存自定义路径配置失败");
            throw;
        }
    }

    public async Task LoadCustomPathsAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_customPathsFile))
            return;

        try
        {
            var json = await File.ReadAllTextAsync(_customPathsFile, cancellationToken);
            var data = JsonSerializer.Deserialize<Dictionary<string, List<CustomPathEntry>>>(json);

            if (data != null)
            {
                _customPaths.Clear();
                foreach (var (browserId, entries) in data)
                {
                    foreach (var entry in entries)
                    {
                        AddCustomPath(browserId, entry.Path, entry.Label);
                    }
                }
            }

            _logger?.LogInformation("自定义路径配置已加载，共 {Count} 个浏览器", _customPaths.Count);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "加载自定义路径配置失败");
        }
    }

    private class CustomPathEntry
    {
        public string Path { get; set; } = string.Empty;
        public string? Label { get; set; }
    }

    #endregion
}
