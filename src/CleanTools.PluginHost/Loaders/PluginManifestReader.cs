using System.Text.Json;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost.Loaders;

/// <summary>
/// 插件清单读取器
/// </summary>
public class PluginManifestReader
{
    private readonly ILogger<PluginManifestReader> _logger;

    public PluginManifestReader(ILogger<PluginManifestReader> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 从文件读取插件清单
    /// </summary>
    /// <param name="manifestPath">清单文件路径</param>
    /// <returns>插件清单对象</returns>
    public async Task<PluginManifest?> ReadManifestAsync(string manifestPath)
    {
        try
        {
            if (!File.Exists(manifestPath))
            {
                _logger.LogError("插件清单文件不存在: {Path}", manifestPath);
                return null;
            }

            var json = await File.ReadAllTextAsync(manifestPath);
            
            // 配置JSON选项以支持字符串到枚举的转换
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            };
            
            var manifest = JsonSerializer.Deserialize<PluginManifest>(json, options);

            if (manifest == null)
            {
                _logger.LogError("插件清单反序列化失败: {Path}", manifestPath);
                return null;
            }

            // 验证必填字段
            if (!ValidateManifest(manifest, manifestPath))
            {
                return null;
            }

            _logger.LogInformation("成功加载插件清单: {Id} v{Version}", manifest.Id, manifest.Version);
            return manifest;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "插件清单JSON格式错误: {Path}", manifestPath);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "读取插件清单失败: {Path}", manifestPath);
            return null;
        }
    }

    /// <summary>
    /// 从目录读取插件清单
    /// </summary>
    /// <param name="pluginDirectory">插件目录</param>
    /// <returns>插件清单对象</returns>
    public Task<PluginManifest?> ReadManifestFromDirectoryAsync(string pluginDirectory)
    {
        var manifestPath = Path.Combine(pluginDirectory, "plugin.json");
        return ReadManifestAsync(manifestPath);
    }

    /// <summary>
    /// 验证插件清单
    /// </summary>
    /// <param name="manifest">清单对象</param>
    /// <param name="manifestPath">清单路径</param>
    /// <returns>是否有效</returns>
    private bool ValidateManifest(PluginManifest manifest, string manifestPath)
    {
        var errors = new List<string>();

        // 验证 ID
        if (string.IsNullOrWhiteSpace(manifest.Id))
        {
            errors.Add("插件ID不能为空");
        }
        else if (!IsValidPluginId(manifest.Id))
        {
            errors.Add($"插件ID格式无效: {manifest.Id}（应为 com.author.pluginname）");
        }

        // 验证名称
        if (string.IsNullOrWhiteSpace(manifest.Name))
        {
            errors.Add("插件名称不能为空");
        }

        // 验证版本
        if (string.IsNullOrWhiteSpace(manifest.Version))
        {
            errors.Add("插件版本不能为空");
        }
        else if (!IsValidVersion(manifest.Version))
        {
            errors.Add($"插件版本格式无效: {manifest.Version}（应遵循 SemVer）");
        }

        // 验证作者
        if (string.IsNullOrWhiteSpace(manifest.Author))
        {
            errors.Add("插件作者不能为空");
        }

        // 验证程序集信息
        if (string.IsNullOrWhiteSpace(manifest.Assembly.Main))
        {
            errors.Add("主程序集不能为空");
        }

        if (string.IsNullOrWhiteSpace(manifest.Assembly.EntryClass))
        {
            errors.Add("入口类不能为空");
        }

        // 验证兼容性
        if (string.IsNullOrWhiteSpace(manifest.Compatibility.MinHostVersion))
        {
            errors.Add("最小宿主版本不能为空");
        }
        else if (!IsValidVersion(manifest.Compatibility.MinHostVersion))
        {
            errors.Add($"最小宿主版本格式无效: {manifest.Compatibility.MinHostVersion}");
        }

        if (errors.Any())
        {
            _logger.LogError("插件清单验证失败: {Path}\n错误:\n{Errors}", 
                manifestPath, 
                string.Join("\n", errors.Select(e => $"  - {e}")));
            return false;
        }

        return true;
    }

    /// <summary>
    /// 验证插件ID格式（com.author.pluginname）
    /// </summary>
    private static bool IsValidPluginId(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;

        var parts = id.Split('.');
        return parts.Length >= 3 && parts.All(p => !string.IsNullOrWhiteSpace(p));
    }

    /// <summary>
    /// 验证版本格式（SemVer）
    /// </summary>
    private static bool IsValidVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return false;

        // 简单的 SemVer 验证（主.次.补丁）
        var parts = version.Split('.');
        if (parts.Length < 2 || parts.Length > 3)
            return false;

        return parts.All(p => int.TryParse(p, out _));
    }

    /// <summary>
    /// 批量读取目录下的所有插件清单
    /// </summary>
    /// <param name="pluginsDirectory">插件根目录</param>
    /// <returns>插件清单列表</returns>
    public async Task<List<PluginManifest>> ReadAllManifestsAsync(string pluginsDirectory)
    {
        var manifests = new List<PluginManifest>();

        if (!Directory.Exists(pluginsDirectory))
        {
            _logger.LogWarning("插件目录不存在: {Path}", pluginsDirectory);
            return manifests;
        }

        var pluginDirs = Directory.GetDirectories(pluginsDirectory);
        foreach (var pluginDir in pluginDirs)
        {
            var manifest = await ReadManifestFromDirectoryAsync(pluginDir);
            if (manifest != null)
            {
                manifests.Add(manifest);
            }
        }

        _logger.LogInformation("发现 {Count} 个有效插件清单", manifests.Count);
        return manifests;
    }
}
