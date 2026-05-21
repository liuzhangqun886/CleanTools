using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CleanTools.UI.Services;

/// <summary>
/// 回收站中的插件信息
/// </summary>
public class TrashedPluginInfo
{
    public string PluginId { get; set; } = string.Empty;
    public string PluginName { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string OriginalPath { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public DateTime DeletedAt { get; set; }
    public string TrashPath { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// 回收站元数据
/// </summary>
public class TrashMetadata
{
    public string PluginId { get; set; } = string.Empty;
    public string PluginName { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string OriginalPath { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public DateTime DeletedAt { get; set; }
    public string Author { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// 插件回收站服务接口
/// </summary>
public interface IPluginTrashService
{
    /// <summary>
    /// 将插件移动到回收站
    /// </summary>
    Task<bool> MoveToTrashAsync(string pluginId, string pluginPath, string pluginName, string version, string source, string author, string description);

    /// <summary>
    /// 从回收站恢复插件
    /// </summary>
    Task<bool> RestoreFromTrashAsync(string trashPath);

    /// <summary>
    /// 彻底删除回收站中的插件
    /// </summary>
    Task<bool> DeletePermanentlyAsync(string trashPath);

    /// <summary>
    /// 清空回收站
    /// </summary>
    Task<int> EmptyTrashAsync();

    /// <summary>
    /// 获取回收站中的所有插件
    /// </summary>
    Task<List<TrashedPluginInfo>> GetTrashedPluginsAsync();

    /// <summary>
    /// 获取回收站中的插件数量
    /// </summary>
    int GetTrashCount();

    /// <summary>
    /// 清理过期的插件（超过指定天数）
    /// </summary>
    Task<int> CleanExpiredAsync(int daysToKeep = 30);

    /// <summary>
    /// 获取回收站目录
    /// </summary>
    string GetTrashDirectory();
}

/// <summary>
/// 插件回收站服务实现
/// </summary>
public class PluginTrashService : IPluginTrashService
{
    private readonly ILogger<PluginTrashService> _logger;
    private readonly string _trashDir;
    private const string MetadataFileName = ".trash_meta.json";

    public PluginTrashService(ILogger<PluginTrashService> logger)
    {
        _logger = logger;
        _trashDir = GetTrashDirectory();
        
        // 确保回收站目录存在
        if (!Directory.Exists(_trashDir))
        {
            Directory.CreateDirectory(_trashDir);
        }
    }

    public string GetTrashDirectory()
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        
#if DEBUG
        // 开发模式：从 bin/Debug/net8.0-windows/ 回退到项目根目录
        var projectRoot = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\..\"));
        var devTrashDir = Path.Combine(projectRoot, "plugins", "Trash");
        if (Directory.Exists(Path.GetDirectoryName(devTrashDir)))
        {
            return devTrashDir;
        }
#endif
        return Path.Combine(baseDir, "plugins", "Trash");
    }


    public async Task<bool> MoveToTrashAsync(string pluginId, string pluginPath, string pluginName, string version, string source, string author, string description)
    {
        try
        {
            if (!Directory.Exists(pluginPath))
            {
                _logger.LogWarning("插件目录不存在: {Path}", pluginPath);
                return false;
            }

            // 生成回收站目录名：pluginId_timestamp
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var trashDirName = $"{pluginId.Replace(".", "_")}_{timestamp}";
            var trashPath = Path.Combine(_trashDir, trashDirName);

            // 创建元数据
            var metadata = new TrashMetadata
            {
                PluginId = pluginId,
                PluginName = pluginName,
                Version = version,
                OriginalPath = pluginPath,
                Source = source,
                DeletedAt = DateTime.Now,
                Author = author,
                Description = description
            };

            // 移动目录到回收站
            await Task.Run(() => Directory.Move(pluginPath, trashPath));

            // 写入元数据文件
            var metadataPath = Path.Combine(trashPath, MetadataFileName);
            var json = JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(metadataPath, json);

            _logger.LogInformation("插件已移动到回收站: {PluginId} -> {TrashPath}", pluginId, trashPath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "移动插件到回收站失败: {PluginId}", pluginId);
            return false;
        }
    }

    public async Task<bool> RestoreFromTrashAsync(string trashPath)
    {
        try
        {
            if (!Directory.Exists(trashPath))
            {
                _logger.LogWarning("回收站目录不存在: {Path}", trashPath);
                return false;
            }

            // 读取元数据
            var metadataPath = Path.Combine(trashPath, MetadataFileName);
            if (!File.Exists(metadataPath))
            {
                _logger.LogWarning("回收站元数据不存在: {Path}", metadataPath);
                return false;
            }

            var json = await File.ReadAllTextAsync(metadataPath);
            var metadata = JsonSerializer.Deserialize<TrashMetadata>(json);
            if (metadata == null)
            {
                _logger.LogWarning("回收站元数据无效: {Path}", metadataPath);
                return false;
            }

            // 检查原路径是否已被占用
            if (Directory.Exists(metadata.OriginalPath))
            {
                _logger.LogWarning("原路径已被占用: {Path}", metadata.OriginalPath);
                return false;
            }

            // 删除元数据文件（不需要恢复到原目录）
            File.Delete(metadataPath);

            // 移动回原目录
            await Task.Run(() => Directory.Move(trashPath, metadata.OriginalPath));

            _logger.LogInformation("插件已从回收站恢复: {PluginId} -> {OriginalPath}", metadata.PluginId, metadata.OriginalPath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "从回收站恢复插件失败: {TrashPath}", trashPath);
            return false;
        }
    }

    public async Task<bool> DeletePermanentlyAsync(string trashPath)
    {
        try
        {
            if (!Directory.Exists(trashPath))
            {
                _logger.LogWarning("回收站目录不存在: {Path}", trashPath);
                return false;
            }

            await Task.Run(() => Directory.Delete(trashPath, true));
            _logger.LogInformation("插件已彻底删除: {TrashPath}", trashPath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "彻底删除插件失败: {TrashPath}", trashPath);
            return false;
        }
    }

    public async Task<int> EmptyTrashAsync()
    {
        try
        {
            if (!Directory.Exists(_trashDir))
            {
                return 0;
            }

            var dirs = Directory.GetDirectories(_trashDir);
            var count = 0;

            foreach (var dir in dirs)
            {
                try
                {
                    await Task.Run(() => Directory.Delete(dir, true));
                    count++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "删除回收站目录失败: {Dir}", dir);
                }
            }

            _logger.LogInformation("已清空回收站，删除了 {Count} 个插件", count);
            return count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清空回收站失败");
            return 0;
        }
    }

    public async Task<List<TrashedPluginInfo>> GetTrashedPluginsAsync()
    {
        var result = new List<TrashedPluginInfo>();

        try
        {
            if (!Directory.Exists(_trashDir))
            {
                return result;
            }

            var dirs = Directory.GetDirectories(_trashDir);

            foreach (var dir in dirs)
            {
                var metadataPath = Path.Combine(dir, MetadataFileName);
                if (File.Exists(metadataPath))
                {
                    try
                    {
                        var json = await File.ReadAllTextAsync(metadataPath);
                        var metadata = JsonSerializer.Deserialize<TrashMetadata>(json);
                        if (metadata != null)
                        {
                            result.Add(new TrashedPluginInfo
                            {
                                PluginId = metadata.PluginId,
                                PluginName = metadata.PluginName,
                                Version = metadata.Version,
                                OriginalPath = metadata.OriginalPath,
                                Source = metadata.Source,
                                DeletedAt = metadata.DeletedAt,
                                TrashPath = dir,
                                Author = metadata.Author,
                                Description = metadata.Description
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "读取回收站元数据失败: {Path}", metadataPath);
                    }
                }
            }

            // 按删除时间倒序排列
            result = result.OrderByDescending(p => p.DeletedAt).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取回收站插件列表失败");
        }

        return result;
    }

    public int GetTrashCount()
    {
        try
        {
            if (!Directory.Exists(_trashDir))
            {
                return 0;
            }

            return Directory.GetDirectories(_trashDir)
                .Count(dir => File.Exists(Path.Combine(dir, MetadataFileName)));
        }
        catch
        {
            return 0;
        }
    }

    public async Task<int> CleanExpiredAsync(int daysToKeep = 30)
    {
        try
        {
            var trashedPlugins = await GetTrashedPluginsAsync();
            var expiredDate = DateTime.Now.AddDays(-daysToKeep);
            var count = 0;

            foreach (var plugin in trashedPlugins.Where(p => p.DeletedAt < expiredDate))
            {
                if (await DeletePermanentlyAsync(plugin.TrashPath))
                {
                    count++;
                }
            }

            if (count > 0)
            {
                _logger.LogInformation("已清理 {Count} 个过期插件（超过 {Days} 天）", count, daysToKeep);
            }

            return count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清理过期插件失败");
            return 0;
        }
    }
}
