using System.Text.Json;
using CleanTools.Plugins.CustomDirectory.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.CustomDirectory.Services;

/// <summary>
/// 自定义扫描配置服务
/// </summary>
public class CustomScanConfigService
{
    private readonly ILogger _logger;
    private readonly string _configPath;
    private CustomScanConfig? _currentConfig;

    public CustomScanConfigService(ILogger logger)
    {
        _logger = logger;
        
        // 配置文件保存在用户AppData目录
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var appFolder = Path.Combine(appDataPath, "CleanTools");
        Directory.CreateDirectory(appFolder);
        _configPath = Path.Combine(appFolder, "custom-scan-config.json");
        
        // 加载配置
        LoadConfig();
    }

    /// <summary>
    /// 获取当前配置
    /// </summary>
    public CustomScanConfig GetConfig()
    {
        return _currentConfig ?? new CustomScanConfig();
    }

    /// <summary>
    /// 保存配置
    /// </summary>
    public void SaveConfig(CustomScanConfig config)
    {
        try
        {
            _currentConfig = config;
            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions 
            { 
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
            File.WriteAllText(_configPath, json);
            _logger.LogInformation("自定义扫描配置已保存到: {Path}", _configPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存自定义扫描配置失败");
            throw;
        }
    }

    /// <summary>
    /// 加载配置
    /// </summary>
    private void LoadConfig()
    {
        try
        {
            if (File.Exists(_configPath))
            {
                var json = File.ReadAllText(_configPath);
                _currentConfig = JsonSerializer.Deserialize<CustomScanConfig>(json);
                _logger.LogInformation("已加载自定义扫描配置，包含 {Count} 个扫描路径", _currentConfig?.ScanPaths.Count ?? 0);
            }
            else
            {
                _logger.LogInformation("未找到自定义扫描配置文件，使用默认配置");
                _currentConfig = new CustomScanConfig();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载自定义扫描配置失败，使用默认配置");
            _currentConfig = new CustomScanConfig();
        }
    }
}
