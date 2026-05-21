using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Xml.Linq;

namespace CleanTools.Core.Services.SmartScan;

/// <summary>
/// 配置文件检测服务 - 从软件配置文件检测路径
/// </summary>
public class ConfigFileDetectionService
{
    private readonly ILogger<ConfigFileDetectionService> _logger;

    public ConfigFileDetectionService(ILogger<ConfigFileDetectionService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 从配置文件检测路径
    /// </summary>
    public List<string> DetectFromConfigFiles(SoftwareInfo software)
    {
        var paths = new List<string>();

        _logger.LogInformation("从配置文件检测路径: {Software}", software.Name);

        // 1. 检测常见配置文件位置
        var configLocations = new List<string>();
        
        if (!string.IsNullOrEmpty(software.InstallPath) && Directory.Exists(software.InstallPath))
        {
            configLocations.Add(software.InstallPath);
        }

        configLocations.Add(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
        configLocations.Add(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        configLocations.Add(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

        // 2. 使用用户提供的配置文件模式
        if (software.ConfigFilePatterns.Count > 0)
        {
            foreach (var location in configLocations)
            {
                foreach (var pattern in software.ConfigFilePatterns)
                {
                    var detectedPaths = SearchConfigFiles(location, pattern);
                    paths.AddRange(detectedPaths);
                }
            }
        }
        else
        {
            // 3. 使用默认配置文件模式
            var defaultPatterns = new[]
            {
                "config.json",
                "settings.json",
                "config.xml",
                "settings.xml",
                "config.ini",
                "settings.ini",
                ".config",
                "preferences.json"
            };

            foreach (var location in configLocations)
            {
                foreach (var pattern in defaultPatterns)
                {
                    var detectedPaths = SearchConfigFiles(location, pattern);
                    paths.AddRange(detectedPaths);
                }
            }
        }

        var uniquePaths = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _logger.LogInformation("从配置文件检测到 {Count} 个路径", uniquePaths.Count);

        return uniquePaths;
    }

    /// <summary>
    /// 搜索配置文件
    /// </summary>
    private List<string> SearchConfigFiles(string location, string pattern)
    {
        var paths = new List<string>();

        try
        {
            if (!Directory.Exists(location))
                return paths;

            var configFiles = Directory.GetFiles(
                location,
                pattern,
                new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    MaxRecursionDepth = 3, // 限制递归深度
                    IgnoreInaccessible = true
                });

            foreach (var configFile in configFiles.Take(50)) // 限制文件数量
            {
                var detectedPaths = ParseConfigFile(configFile);
                paths.AddRange(detectedPaths);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "搜索配置文件失败: {Location}/{Pattern}", location, pattern);
        }

        return paths;
    }

    /// <summary>
    /// 解析配置文件
    /// </summary>
    private List<string> ParseConfigFile(string configFile)
    {
        var paths = new List<string>();

        try
        {
            var extension = Path.GetExtension(configFile).ToLower();

            switch (extension)
            {
                case ".json":
                    paths.AddRange(ParseJsonConfig(configFile));
                    break;
                case ".xml":
                    paths.AddRange(ParseXmlConfig(configFile));
                    break;
                case ".ini":
                case ".config":
                    paths.AddRange(ParseIniConfig(configFile));
                    break;
            }

            if (paths.Count > 0)
            {
                _logger.LogDebug("从配置文件解析到 {Count} 个路径: {File}",
                    paths.Count, configFile);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "解析配置文件失败: {File}", configFile);
        }

        return paths;
    }

    /// <summary>
    /// 解析 JSON 配置文件
    /// </summary>
    private List<string> ParseJsonConfig(string jsonFile)
    {
        var paths = new List<string>();

        try
        {
            var json = System.IO.File.ReadAllText(jsonFile);
            var doc = JsonDocument.Parse(json);
            ExtractPathsFromJson(doc.RootElement, paths);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "解析 JSON 配置失败: {File}", jsonFile);
        }

        return paths;
    }

    /// <summary>
    /// 从 JSON 元素中提取路径
    /// </summary>
    private void ExtractPathsFromJson(JsonElement element, List<string> paths)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            var value = element.GetString();
            if (IsLikelyPath(value) && Directory.Exists(value))
            {
                paths.Add(value!);
            }
        }
        else if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                // 检查属性名是否包含路径相关关键字
                if (IsPathRelatedKey(property.Name))
                {
                    ExtractPathsFromJson(property.Value, paths);
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                ExtractPathsFromJson(item, paths);
            }
        }
    }

    /// <summary>
    /// 解析 XML 配置文件
    /// </summary>
    private List<string> ParseXmlConfig(string xmlFile)
    {
        var paths = new List<string>();

        try
        {
            var doc = XDocument.Load(xmlFile);
            var elements = doc.Descendants()
                .Where(e => IsPathRelatedKey(e.Name.LocalName));

            foreach (var element in elements)
            {
                var value = element.Value;
                if (IsLikelyPath(value) && Directory.Exists(value))
                {
                    paths.Add(value);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "解析 XML 配置失败: {File}", xmlFile);
        }

        return paths;
    }

    /// <summary>
    /// 解析 INI 配置文件
    /// </summary>
    private List<string> ParseIniConfig(string iniFile)
    {
        var paths = new List<string>();

        try
        {
            var lines = System.IO.File.ReadAllLines(iniFile);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith(';') || line.TrimStart().StartsWith('#'))
                    continue;

                var parts = line.Split('=', 2);
                if (parts.Length == 2)
                {
                    var key = parts[0].Trim();
                    var value = parts[1].Trim().Trim('"');

                    if (IsPathRelatedKey(key) && IsLikelyPath(value) && Directory.Exists(value))
                    {
                        paths.Add(value);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "解析 INI 配置失败: {File}", iniFile);
        }

        return paths;
    }

    /// <summary>
    /// 检查键名是否与路径相关
    /// </summary>
    private bool IsPathRelatedKey(string key)
    {
        var keywords = new[]
        {
            "path", "dir", "directory", "folder", "location",
            "cache", "data", "storage", "workspace", "root",
            "install", "home", "base"
        };

        return keywords.Any(k =>
            key.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 检查字符串是否像文件路径
    /// </summary>
    private bool IsLikelyPath(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        // 检查是否像文件路径
        return (value.Contains(":\\") || value.StartsWith("\\\\")) &&
               value.Length > 3;
    }
}
