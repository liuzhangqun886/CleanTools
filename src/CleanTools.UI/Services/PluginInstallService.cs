using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.UI.Services;

/// <summary>
/// 插件安装结果
/// </summary>
public class PluginInstallResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? PluginId { get; set; }
    public string? PluginName { get; set; }
    public string? InstalledPath { get; set; }
    public Exception? Error { get; set; }
}

/// <summary>
/// 插件安装进度
/// </summary>
public class PluginInstallProgress
{
    public string Stage { get; set; } = string.Empty;
    public int Percentage { get; set; }
    public string? Message { get; set; }
}

/// <summary>
/// 插件卸载结果
/// </summary>
public class PluginUninstallResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public bool RequiresRestart { get; set; } = true;
    public Exception? Error { get; set; }
}

/// <summary>
/// 插件安装服务接口
/// </summary>
public interface IPluginInstallService
{
    /// <summary>
    /// 从URL下载并安装插件
    /// </summary>
    Task<PluginInstallResult> InstallFromUrlAsync(
        string url, 
        IProgress<PluginInstallProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 从本地文件安装插件
    /// </summary>
    Task<PluginInstallResult> InstallFromFileAsync(
        string filePath,
        IProgress<PluginInstallProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 卸载插件
    /// </summary>
    Task<PluginUninstallResult> UninstallPluginAsync(string pluginId, string pluginPath);

    /// <summary>
    /// 获取插件安装路径
    /// </summary>
    string? GetPluginInstallPath(string pluginId);

    /// <summary>
    /// 验证插件包
    /// </summary>
    Task<(bool IsValid, string? ErrorMessage, PluginManifest? Manifest)> ValidatePluginPackageAsync(string extractedPath);

    /// <summary>
    /// 获取社区插件安装目录
    /// </summary>
    string GetCommunityPluginsDirectory();
}

/// <summary>
/// 插件安装服务实现
/// </summary>
public class PluginInstallService : IPluginInstallService
{
    private readonly ILogger<PluginInstallService> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _communityPluginsDir;

    public PluginInstallService(ILogger<PluginInstallService> logger, HttpClient httpClient)
    {
        _logger = logger;
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromMinutes(5);

        // 确定社区插件目录
        _communityPluginsDir = GetCommunityPluginsDirectory();
    }

    public string GetCommunityPluginsDirectory()
    {
        // 开发环境：项目根目录/plugins/Community
        // 生产环境：应用程序目录/plugins/Community
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        
#if DEBUG
        // 开发模式：从 bin/Debug/net8.0-windows/ 回退到项目根目录
        var projectRoot = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\..\"));
        var devPluginsDir = Path.Combine(projectRoot, "plugins", "Community");
        if (Directory.Exists(Path.GetDirectoryName(devPluginsDir)))
        {
            return devPluginsDir;
        }
#endif
        return Path.Combine(baseDir, "plugins", "Community");
    }

    /// <summary>
    /// 获取官方插件安装目录
    /// </summary>
    private string GetOfficialPluginsDirectory()
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        
#if DEBUG
        var projectRoot = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\..\"));
        var devPluginsDir = Path.Combine(projectRoot, "plugins", "Official");
        if (Directory.Exists(Path.GetDirectoryName(devPluginsDir)))
        {
            return devPluginsDir;
        }
#endif
        return Path.Combine(baseDir, "plugins", "Official");
    }

    public async Task<PluginInstallResult> InstallFromUrlAsync(
        string url,
        IProgress<PluginInstallProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            _logger.LogInformation("开始从URL下载插件: {Url}", url);
            progress?.Report(new PluginInstallProgress { Stage = "下载", Percentage = 0, Message = "正在连接服务器..." });

            // 验证URL
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || 
                (uri.Scheme != "http" && uri.Scheme != "https"))
            {
                return new PluginInstallResult
                {
                    Success = false,
                    Message = "无效的URL地址，请输入有效的HTTP/HTTPS链接"
                };
            }

            // 下载文件
            using var response = await _httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1;
            var downloadedBytes = 0L;

            await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var fileStream = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);

            var buffer = new byte[8192];
            int bytesRead;
            while ((bytesRead = await contentStream.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                downloadedBytes += bytesRead;

                if (totalBytes > 0)
                {
                    var percentage = (int)(downloadedBytes * 50 / totalBytes); // 下载占50%
                    progress?.Report(new PluginInstallProgress
                    {
                        Stage = "下载",
                        Percentage = percentage,
                        Message = $"已下载 {FormatBytes(downloadedBytes)} / {FormatBytes(totalBytes)}"
                    });
                }
            }

            _logger.LogInformation("下载完成，文件大小: {Size}", FormatBytes(downloadedBytes));
            progress?.Report(new PluginInstallProgress { Stage = "下载", Percentage = 50, Message = "下载完成" });

            // 安装下载的文件
            return await InstallFromFileAsync(tempFile, progress, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "下载插件失败");
            return new PluginInstallResult
            {
                Success = false,
                Message = $"下载失败: {ex.Message}",
                Error = ex
            };
        }
        catch (OperationCanceledException)
        {
            return new PluginInstallResult
            {
                Success = false,
                Message = "安装已取消"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "安装插件时发生错误");
            return new PluginInstallResult
            {
                Success = false,
                Message = $"安装失败: {ex.Message}",
                Error = ex
            };
        }
        finally
        {
            // 清理临时文件
            try { File.Delete(tempFile); } catch (Exception ex) { _logger.LogDebug(ex, "清理临时文件失败: {Path}", tempFile); }
        }
    }

    public async Task<PluginInstallResult> InstallFromFileAsync(
        string filePath,
        IProgress<PluginInstallProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var tempExtractDir = Path.Combine(Path.GetTempPath(), $"plugin_install_{Guid.NewGuid():N}");
        try
        {
            _logger.LogInformation("开始从本地文件安装插件: {Path}", filePath);

            // 验证文件存在
            if (!File.Exists(filePath))
            {
                return new PluginInstallResult
                {
                    Success = false,
                    Message = "文件不存在"
                };
            }

            // 验证文件扩展名
            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext != ".zip")
            {
                return new PluginInstallResult
                {
                    Success = false,
                    Message = "不支持的文件格式，请选择 .zip 文件"
                };
            }

            progress?.Report(new PluginInstallProgress { Stage = "解压", Percentage = 55, Message = "正在解压插件包..." });

            // 解压文件
            Directory.CreateDirectory(tempExtractDir);
            await Task.Run(() => ZipFile.ExtractToDirectory(filePath, tempExtractDir), cancellationToken);

            progress?.Report(new PluginInstallProgress { Stage = "验证", Percentage = 70, Message = "正在验证插件..." });

            // 查找实际的插件目录（可能在子目录中）
            var pluginDir = FindPluginDirectory(tempExtractDir);
            if (pluginDir == null)
            {
                return new PluginInstallResult
                {
                    Success = false,
                    Message = "无效的插件包：未找到 plugin.json 文件"
                };
            }

            // 验证插件
            var (isValid, errorMessage, manifest) = await ValidatePluginPackageAsync(pluginDir);
            if (!isValid || manifest == null)
            {
                return new PluginInstallResult
                {
                    Success = false,
                    Message = errorMessage ?? "插件验证失败"
                };
            }

            progress?.Report(new PluginInstallProgress { Stage = "安装", Percentage = 85, Message = $"正在安装 {manifest.Name}..." });

            // 确定目标目录（使用安全的插件ID）
            var sanitizedId = SanitizePluginId(manifest.Id);
            var targetDir = Path.Combine(_communityPluginsDir, sanitizedId);

            // 验证目标路径在允许的目录内
            if (!ValidateTargetPath(targetDir, _communityPluginsDir))
            {
                _logger.LogWarning("检测到路径遍历攻击: {PluginId} -> {TargetDir}", manifest.Id, targetDir);
                return new PluginInstallResult
                {
                    Success = false,
                    Message = "插件ID包含非法字符，安装已阻止"
                };
            }

            // 检查是否已存在
            if (Directory.Exists(targetDir))
            {
                // 备份旧版本
                var backupDir = targetDir + $"_backup_{DateTime.Now:yyyyMMddHHmmss}";
                Directory.Move(targetDir, backupDir);
                _logger.LogInformation("已备份旧版本到: {Path}", backupDir);
            }

            // 确保父目录存在
            Directory.CreateDirectory(Path.GetDirectoryName(targetDir)!);

            // 复制插件文件
            await CopyDirectoryAsync(pluginDir, targetDir, cancellationToken);

            progress?.Report(new PluginInstallProgress { Stage = "完成", Percentage = 100, Message = "安装完成！" });

            _logger.LogInformation("插件安装成功: {Name} -> {Path}", manifest.Name, targetDir);

            return new PluginInstallResult
            {
                Success = true,
                Message = $"插件 {manifest.Name} 安装成功！\n\n请重启应用以加载新插件。",
                PluginId = manifest.Id,
                PluginName = manifest.Name,
                InstalledPath = targetDir
            };
        }
        catch (InvalidDataException ex)
        {
            _logger.LogError(ex, "解压插件包失败");
            return new PluginInstallResult
            {
                Success = false,
                Message = "无效的ZIP文件，请确保文件未损坏",
                Error = ex
            };
        }
        catch (OperationCanceledException)
        {
            return new PluginInstallResult
            {
                Success = false,
                Message = "安装已取消"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "安装插件时发生错误");
            return new PluginInstallResult
            {
                Success = false,
                Message = $"安装失败: {ex.Message}",
                Error = ex
            };
        }
        finally
        {
            // 清理临时目录
            try
            {
                if (Directory.Exists(tempExtractDir))
                {
                    Directory.Delete(tempExtractDir, true);
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "清理临时目录失败: {Path}", tempExtractDir);
            }
        }
    }


    public async Task<(bool IsValid, string? ErrorMessage, PluginManifest? Manifest)> ValidatePluginPackageAsync(string extractedPath)
    {
        try
        {
            var manifestPath = Path.Combine(extractedPath, "plugin.json");
            if (!File.Exists(manifestPath))
            {
                return (false, "缺少 plugin.json 清单文件", null);
            }

            var json = await File.ReadAllTextAsync(manifestPath);
            var manifest = JsonSerializer.Deserialize<PluginManifest>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (manifest == null)
            {
                return (false, "plugin.json 格式无效", null);
            }

            // 验证必要字段
            if (string.IsNullOrWhiteSpace(manifest.Id))
            {
                return (false, "plugin.json 缺少 id 字段", null);
            }

            if (string.IsNullOrWhiteSpace(manifest.Name))
            {
                return (false, "plugin.json 缺少 name 字段", null);
            }

            if (string.IsNullOrWhiteSpace(manifest.Version))
            {
                return (false, "plugin.json 缺少 version 字段", null);
            }

            // 验证程序集文件存在
            if (manifest.Assembly != null && !string.IsNullOrWhiteSpace(manifest.Assembly.Main))
            {
                var assemblyPath = Path.Combine(extractedPath, manifest.Assembly.Main);
                if (!File.Exists(assemblyPath))
                {
                    return (false, $"缺少主程序集文件: {manifest.Assembly.Main}", null);
                }
            }

            // 强制设置为社区插件
            manifest.Source = ModuleSource.Community;

            _logger.LogInformation("插件验证通过: {Id} v{Version}", manifest.Id, manifest.Version);
            return (true, null, manifest);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "解析 plugin.json 失败");
            return (false, $"plugin.json 格式错误: {ex.Message}", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "验证插件包失败");
            return (false, $"验证失败: {ex.Message}", null);
        }
    }

    /// <summary>
    /// 查找包含 plugin.json 的目录
    /// </summary>
    private string? FindPluginDirectory(string rootDir)
    {
        // 首先检查根目录
        if (File.Exists(Path.Combine(rootDir, "plugin.json")))
        {
            return rootDir;
        }

        // 检查一级子目录
        foreach (var subDir in Directory.GetDirectories(rootDir))
        {
            if (File.Exists(Path.Combine(subDir, "plugin.json")))
            {
                return subDir;
            }
        }

        // 递归搜索（最多两层）
        foreach (var subDir in Directory.GetDirectories(rootDir))
        {
            foreach (var subSubDir in Directory.GetDirectories(subDir))
            {
                if (File.Exists(Path.Combine(subSubDir, "plugin.json")))
                {
                    return subSubDir;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 异步复制目录
    /// </summary>
    private async Task CopyDirectoryAsync(string sourceDir, string targetDir, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(targetDir);

        foreach (var file in Directory.GetFiles(sourceDir))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var targetFile = Path.Combine(targetDir, Path.GetFileName(file));
            await Task.Run(() => File.Copy(file, targetFile, true), cancellationToken);
        }

        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var targetSubDir = Path.Combine(targetDir, Path.GetFileName(dir));
            await CopyDirectoryAsync(dir, targetSubDir, cancellationToken);
        }
    }

    /// <summary>
    /// 格式化字节大小
    /// </summary>
    private static string FormatBytes(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB" };
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }

    /// <summary>
    /// 清理插件ID，移除不安全字符
    /// </summary>
    private static string SanitizePluginId(string pluginId)
    {
        if (string.IsNullOrWhiteSpace(pluginId))
            return "unknown_plugin";

        // 只允许字母、数字、下划线、连字符和点号
        var sanitized = Regex.Replace(pluginId, @"[^\w\-\.]", "_");

        // 移除连续的点号（防止 .. 路径遍历）
        sanitized = Regex.Replace(sanitized, @"\.{2,}", ".");

        // 移除开头和结尾的点号
        sanitized = sanitized.Trim('.');

        // 确保不为空
        if (string.IsNullOrWhiteSpace(sanitized))
            return "unknown_plugin";

        return sanitized;
    }

    /// <summary>
    /// 验证目标路径是否在允许的基础目录内
    /// </summary>
    private static bool ValidateTargetPath(string targetDir, string baseDir)
    {
        try
        {
            var fullTargetPath = Path.GetFullPath(targetDir);
            var fullBasePath = Path.GetFullPath(baseDir);

            // 确保基础路径以目录分隔符结尾
            if (!fullBasePath.EndsWith(Path.DirectorySeparatorChar.ToString()))
                fullBasePath += Path.DirectorySeparatorChar;

            return fullTargetPath.StartsWith(fullBasePath, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 卸载插件
    /// </summary>
    public async Task<PluginUninstallResult> UninstallPluginAsync(string pluginId, string pluginPath)
    {
        try
        {
            _logger.LogInformation("开始卸载插件: {PluginId}, 路径: {Path}", pluginId, pluginPath);

            // 验证路径
            if (string.IsNullOrWhiteSpace(pluginPath))
            {
                // 尝试根据 pluginId 查找路径
                pluginPath = GetPluginInstallPath(pluginId) ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(pluginPath) || !Directory.Exists(pluginPath))
            {
                return new PluginUninstallResult
                {
                    Success = false,
                    Message = "插件目录不存在或已被删除"
                };
            }

            // 安全检查：确保只能卸载 Community 或 Official 目录下的插件
            var normalizedPath = Path.GetFullPath(pluginPath).ToLowerInvariant();
            var normalizedCommunityDir = Path.GetFullPath(_communityPluginsDir).ToLowerInvariant();
            var normalizedOfficialDir = Path.GetFullPath(GetOfficialPluginsDirectory()).ToLowerInvariant();
            
            if (!normalizedPath.StartsWith(normalizedCommunityDir) && 
                !normalizedPath.StartsWith(normalizedOfficialDir))
            {
                return new PluginUninstallResult
                {
                    Success = false,
                    Message = "只能卸载第三方插件，内置插件无法卸载"
                };
            }

            // 创建备份目录（以防用户后悔）
            var backupDir = pluginPath + $"_uninstalled_{DateTime.Now:yyyyMMddHHmmss}";
            
            try
            {
                // 移动到备份目录而不是直接删除
                await Task.Run(() => Directory.Move(pluginPath, backupDir));
                _logger.LogInformation("插件已移动到备份目录: {BackupDir}", backupDir);

                // 5分钟后删除备份
                _ = Task.Run(async () =>
                {
                    await Task.Delay(TimeSpan.FromMinutes(5));
                    try
                    {
                        if (Directory.Exists(backupDir))
                        {
                            Directory.Delete(backupDir, true);
                            _logger.LogInformation("已删除插件备份: {BackupDir}", backupDir);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "删除插件备份失败: {BackupDir}", backupDir);
                    }
                });

                return new PluginUninstallResult
                {
                    Success = true,
                    Message = "插件卸载成功！\n\n备份已保存5分钟，如需恢复请联系技术支持。\n\n请重启应用以完全移除插件。",
                    RequiresRestart = true
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "卸载插件时权限不足");
                return new PluginUninstallResult
                {
                    Success = false,
                    Message = "权限不足，无法删除插件文件。请以管理员身份运行应用程序。",
                    Error = ex
                };
            }
            catch (IOException ex) when (ex.Message.Contains("正在使用") || ex.Message.Contains("in use") || ex.Message.Contains("being used"))
            {
                _logger.LogError(ex, "插件文件正在使用中");
                return new PluginUninstallResult
                {
                    Success = false,
                    Message = "插件文件正在使用中，请先禁用插件并重启应用程序后再尝试卸载。",
                    Error = ex
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "卸载插件时发生错误");
            return new PluginUninstallResult
            {
                Success = false,
                Message = $"卸载失败: {ex.Message}",
                Error = ex
            };
        }
    }

    /// <summary>
    /// 获取插件安装路径
    /// </summary>
    public string? GetPluginInstallPath(string pluginId)
    {
        if (string.IsNullOrWhiteSpace(pluginId))
            return null;

        // 尝试多种可能的目录名格式
        var possibleNames = new[]
        {
            pluginId,
            pluginId.Replace(".", "_"),
            pluginId.Replace(".", "-")
        };

        // 搜索 Community 和 Official 目录
        var searchDirs = new[] { _communityPluginsDir, GetOfficialPluginsDirectory() };

        foreach (var searchDir in searchDirs)
        {
            foreach (var name in possibleNames)
            {
                var path = Path.Combine(searchDir, name);
                if (Directory.Exists(path))
                {
                    return path;
                }
            }
        }

        // 搜索包含 plugin.json 且 id 匹配的目录
        foreach (var searchDir in searchDirs)
        {
            if (Directory.Exists(searchDir))
            {
                foreach (var dir in Directory.GetDirectories(searchDir))
                {
                    var manifestPath = Path.Combine(dir, "plugin.json");
                    if (File.Exists(manifestPath))
                    {
                        try
                        {
                            var json = File.ReadAllText(manifestPath);
                            var manifest = JsonSerializer.Deserialize<PluginManifest>(json, new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            });
                            if (manifest?.Id == pluginId)
                            {
                                return dir;
                            }
                        }
                        catch
                        {
                            // 忽略解析错误
                        }
                    }
                }
            }
        }

        return null;
    }
}
