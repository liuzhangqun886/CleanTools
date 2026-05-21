using System.Text.Json;
using System.Text.Json.Serialization;
using CleanTools.Plugins.Browser.Detection;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Configuration;

/// <summary>
/// 浏览器配置管理
/// </summary>
public class BrowserConfiguration
{
    private readonly ILogger<BrowserConfiguration>? _logger;
    private readonly string _configPath;
    private BrowserConfigFile? _config;

    public BrowserConfiguration(string? configPath = null, ILogger<BrowserConfiguration>? logger = null)
    {
        _logger = logger;
        _configPath = configPath ?? GetDefaultConfigPath();
    }

    /// <summary>
    /// 加载配置
    /// </summary>
    public BrowserConfigFile Load()
    {
        if (_config != null)
            return _config;

        if (File.Exists(_configPath))
        {
            try
            {
                var json = File.ReadAllText(_configPath);
                _config = JsonSerializer.Deserialize<BrowserConfigFile>(json, JsonOptions) ?? GetDefaultConfig();
                _logger?.LogInformation("从 {Path} 加载浏览器配置，共 {Count} 个浏览器",
                    _configPath, _config.Browsers.Count);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "加载浏览器配置失败，使用默认配置");
                _config = GetDefaultConfig();
            }
        }
        else
        {
            _config = GetDefaultConfig();
            // 保存默认配置供用户参考
            Save(_config);
        }

        return _config;
    }

    /// <summary>
    /// 保存配置
    /// </summary>
    public void Save(BrowserConfigFile config)
    {
        try
        {
            var directory = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(config, JsonOptions);
            File.WriteAllText(_configPath, json);
            _logger?.LogInformation("浏览器配置已保存到 {Path}", _configPath);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "保存浏览器配置失败");
        }
    }

    /// <summary>
    /// 重新加载配置
    /// </summary>
    public BrowserConfigFile Reload()
    {
        _config = null;
        return Load();
    }

    /// <summary>
    /// 获取默认配置路径
    /// </summary>
    private static string GetDefaultConfigPath()
    {
        return Path.Combine(AppContext.BaseDirectory, "browsers.json");
    }

    /// <summary>
    /// 获取默认配置
    /// </summary>
    private static BrowserConfigFile GetDefaultConfig()
    {
        return new BrowserConfigFile
        {
            Version = "1.0",
            Browsers = new Dictionary<string, BrowserConfigEntry>
            {
                ["chrome"] = new()
                {
                    Name = "Google Chrome",
                    DataPathTemplate = @"%LocalAppData%\Google\Chrome\User Data",
                    Engine = "Chromium",
                    ProcessNames = ["chrome"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "GoogleChrome",
                    Enabled = true
                },
                ["edge"] = new()
                {
                    Name = "Microsoft Edge",
                    DataPathTemplate = @"%LocalAppData%\Microsoft\Edge\User Data",
                    Engine = "Chromium",
                    ProcessNames = ["msedge"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "MicrosoftEdge",
                    Enabled = true
                },
                ["firefox"] = new()
                {
                    Name = "Mozilla Firefox",
                    DataPathTemplate = @"%AppData%\Mozilla\Firefox\Profiles",
                    Engine = "Firefox",
                    ProcessNames = ["firefox"],
                    ProfilePattern = @".*",
                    Icon = "Firefox",
                    Enabled = true
                },
                ["360chrome"] = new()
                {
                    Name = "360安全浏览器",
                    DataPathTemplate = @"%LocalAppData%\360Chrome\Chrome\User Data",
                    Engine = "Chromium",
                    ProcessNames = ["360Chrome", "360SE"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "360Browser",
                    Enabled = true
                },
                ["qqbrowser"] = new()
                {
                    Name = "QQ浏览器",
                    DataPathTemplate = @"%LocalAppData%\Tencent\QQBrowser\User Data",
                    Engine = "Chromium",
                    ProcessNames = ["QQBrowser"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "QQBrowser",
                    Enabled = true
                },
                ["opera"] = new()
                {
                    Name = "Opera",
                    DataPathTemplate = @"%AppData%\Opera Software\Opera Stable",
                    Engine = "Chromium",
                    ProcessNames = ["opera"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "Opera",
                    Enabled = true
                },
                ["operagx"] = new()
                {
                    Name = "Opera GX",
                    DataPathTemplate = @"%AppData%\Opera Software\Opera GX Stable",
                    Engine = "Chromium",
                    ProcessNames = ["opera"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "OperaGX",
                    Enabled = true
                },
                ["brave"] = new()
                {
                    Name = "Brave",
                    DataPathTemplate = @"%LocalAppData%\BraveSoftware\Brave-Browser\User Data",
                    Engine = "Chromium",
                    ProcessNames = ["brave"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "Brave",
                    Enabled = true
                },
                ["vivaldi"] = new()
                {
                    Name = "Vivaldi",
                    DataPathTemplate = @"%LocalAppData%\Vivaldi\User Data",
                    Engine = "Chromium",
                    ProcessNames = ["vivaldi"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "Vivaldi",
                    Enabled = true
                },
                ["arc"] = new()
                {
                    Name = "Arc",
                    DataPathTemplate = @"%LocalAppData%\Arc\User Data",
                    Engine = "Chromium",
                    ProcessNames = ["Arc"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "Arc",
                    Enabled = true
                },
                ["yandex"] = new()
                {
                    Name = "Yandex Browser",
                    DataPathTemplate = @"%LocalAppData%\Yandex\YandexBrowser\User Data",
                    Engine = "Chromium",
                    ProcessNames = ["browser"],
                    ProfilePattern = @"^(Default|Profile \d+)$",
                    Icon = "Yandex",
                    Enabled = true
                }
            }
        };
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}

/// <summary>
/// 浏览器配置文件结构
/// </summary>
public class BrowserConfigFile
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    [JsonPropertyName("browsers")]
    public Dictionary<string, BrowserConfigEntry> Browsers { get; set; } = new();
}

/// <summary>
/// 单个浏览器配置
/// </summary>
public class BrowserConfigEntry
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("dataPathTemplate")]
    public string DataPathTemplate { get; set; } = string.Empty;

    [JsonPropertyName("engine")]
    public string Engine { get; set; } = "Chromium";

    [JsonPropertyName("processNames")]
    public List<string> ProcessNames { get; set; } = [];

    [JsonPropertyName("profilePattern")]
    public string ProfilePattern { get; set; } = @"^(Default|Profile \d+)$";

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 转换为 BrowserEngine 枚举
    /// </summary>
    public BrowserEngine GetBrowserEngine()
    {
        return Engine.ToLowerInvariant() switch
        {
            "chromium" => BrowserEngine.Chromium,
            "firefox" => BrowserEngine.Firefox,
            _ => BrowserEngine.Other
        };
    }
}
