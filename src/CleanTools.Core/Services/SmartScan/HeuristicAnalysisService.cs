using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.SmartScan;

/// <summary>
/// 启发式分析服务 - 通过文件特征判断是否是缓存目录
/// </summary>
public class HeuristicAnalysisService
{
    private readonly ILogger<HeuristicAnalysisService> _logger;

    public HeuristicAnalysisService(ILogger<HeuristicAnalysisService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 分析目录是否是缓存目录
    /// </summary>
    public async Task<CacheDirectoryScore> AnalyzeDirectoryAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        var score = new CacheDirectoryScore { Path = path };

        _logger.LogDebug("分析目录: {Path}", path);

        try
        {
            if (!Directory.Exists(path))
            {
                _logger.LogDebug("目录不存在: {Path}", path);
                return score;
            }

            // 1. 文件数量分析
            await AnalyzeFileCountAsync(path, score, cancellationToken);

            // 2. 文件类型分析
            AnalyzeFileTypes(path, score);

            // 3. 目录名称分析
            AnalyzeDirectoryName(path, score);

            // 4. 文件修改时间分析
            AnalyzeFileModificationTime(path, score);

            // 5. 文件大小分析
            await AnalyzeDirectorySizeAsync(path, score, cancellationToken);

            // 6. 特征文件检测
            AnalyzeCacheMarkerFiles(path, score);

            _logger.LogDebug("目录分析完成: {Path}, 得分: {Score}, 置信度: {Confidence}",
                path, score.TotalScore, score.Confidence);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "分析目录失败: {Path}", path);
        }

        return score;
    }

    /// <summary>
    /// 分析文件数量
    /// </summary>
    private async Task AnalyzeFileCountAsync(
        string path,
        CacheDirectoryScore score,
        CancellationToken cancellationToken)
    {
        try
        {
            var fileCount = await Task.Run(() =>
            {
                return Directory.GetFiles(path, "*", SearchOption.AllDirectories).Length;
            }, cancellationToken);

            if (fileCount > 1000)
            {
                score.AddScore(15, $"包含大量文件 ({fileCount} 个)");
            }
            else if (fileCount > 100)
            {
                score.AddScore(10, $"包含较多文件 ({fileCount} 个)");
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "分析文件数量失败: {Path}", path);
        }
    }

    /// <summary>
    /// 分析文件类型
    /// </summary>
    private void AnalyzeFileTypes(string path, CacheDirectoryScore score)
    {
        try
        {
            var extensions = GetFileExtensions(path);

            // 临时文件扩展名
            var tempExtensions = new[] { ".tmp", ".temp", ".cache", ".bak", ".old" };
            if (extensions.Any(ext => tempExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase)))
            {
                score.AddScore(20, "包含临时文件类型");
            }

            // 日志文件
            var logExtensions = new[] { ".log", ".txt" };
            if (extensions.Any(ext => logExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase)))
            {
                score.AddScore(5, "包含日志文件");
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "分析文件类型失败: {Path}", path);
        }
    }

    /// <summary>
    /// 分析目录名称
    /// </summary>
    private void AnalyzeDirectoryName(string path, CacheDirectoryScore score)
    {
        try
        {
            var dirName = Path.GetFileName(path).ToLower();

            // 缓存相关关键字
            var cacheKeywords = new[] { "cache", "temp", "tmp", "temporary" };
            if (cacheKeywords.Any(k => dirName.Contains(k)))
            {
                score.AddScore(30, $"目录名称包含缓存关键字: {dirName}");
                return;
            }

            // 数据相关关键字
            var dataKeywords = new[] { "data", "storage", "files" };
            if (dataKeywords.Any(k => dirName.Contains(k)))
            {
                score.AddScore(10, $"目录名称包含数据关键字: {dirName}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "分析目录名称失败: {Path}", path);
        }
    }

    /// <summary>
    /// 分析文件修改时间
    /// </summary>
    private void AnalyzeFileModificationTime(string path, CacheDirectoryScore score)
    {
        try
        {
            var recentFiles = GetRecentlyModifiedFiles(path, TimeSpan.FromDays(30));
            
            if (recentFiles.Count > 100)
            {
                score.AddScore(15, $"有大量最近修改的文件 ({recentFiles.Count} 个)");
            }
            else if (recentFiles.Count > 50)
            {
                score.AddScore(10, $"有较多最近修改的文件 ({recentFiles.Count} 个)");
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "分析文件修改时间失败: {Path}", path);
        }
    }

    /// <summary>
    /// 分析目录大小
    /// </summary>
    private async Task AnalyzeDirectorySizeAsync(
        string path,
        CacheDirectoryScore score,
        CancellationToken cancellationToken)
    {
        try
        {
            var totalSize = await CalculateDirectorySizeAsync(path, cancellationToken);
            
            if (totalSize > 1024L * 1024 * 1024) // > 1GB
            {
                score.AddScore(15, $"目录占用空间较大 ({FormatSize(totalSize)})");
            }
            else if (totalSize > 100L * 1024 * 1024) // > 100MB
            {
                score.AddScore(10, $"目录占用一定空间 ({FormatSize(totalSize)})");
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "分析目录大小失败: {Path}", path);
        }
    }

    /// <summary>
    /// 分析缓存标记文件
    /// </summary>
    private void AnalyzeCacheMarkerFiles(string path, CacheDirectoryScore score)
    {
        try
        {
            var markerFiles = new[]
            {
                "cache.db",
                "cache.manifest",
                ".cache",
                "index.dat",
                "cache.json",
                "CACHEDIR.TAG"
            };

            var foundMarkers = markerFiles
                .Where(marker => System.IO.File.Exists(Path.Combine(path, marker)))
                .ToList();

            if (foundMarkers.Count > 0)
            {
                score.AddScore(20, $"包含缓存标记文件: {string.Join(", ", foundMarkers)}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "分析缓存标记文件失败: {Path}", path);
        }
    }

    /// <summary>
    /// 获取文件扩展名列表
    /// </summary>
    private HashSet<string> GetFileExtensions(string path)
    {
        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var files = Directory.GetFiles(path, "*", SearchOption.TopDirectoryOnly);
            foreach (var file in files.Take(1000)) // 只检查前 1000 个文件
            {
                var ext = Path.GetExtension(file);
                if (!string.IsNullOrEmpty(ext))
                {
                    extensions.Add(ext);
                }
            }
        }
        catch { }

        return extensions;
    }

    /// <summary>
    /// 获取最近修改的文件
    /// </summary>
    private List<string> GetRecentlyModifiedFiles(string path, TimeSpan timeSpan)
    {
        var recentFiles = new List<string>();

        try
        {
            var cutoffTime = DateTime.Now - timeSpan;
            var files = Directory.GetFiles(path, "*", SearchOption.AllDirectories);

            foreach (var file in files.Take(1000)) // 限制检查数量
            {
                try
                {
                    var lastWriteTime = System.IO.File.GetLastWriteTime(file);
                    if (lastWriteTime > cutoffTime)
                    {
                        recentFiles.Add(file);
                    }
                }
                catch { }
            }
        }
        catch { }

        return recentFiles;
    }

    /// <summary>
    /// 计算目录大小
    /// </summary>
    private async Task<long> CalculateDirectorySizeAsync(
        string path,
        CancellationToken cancellationToken)
    {
        return await Task.Run(() =>
        {
            try
            {
                var files = Directory.GetFiles(path, "*", SearchOption.AllDirectories);
                long totalSize = 0;

                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        totalSize += new FileInfo(file).Length;
                    }
                    catch { }
                }

                return totalSize;
            }
            catch
            {
                return 0;
            }
        }, cancellationToken);
    }

    /// <summary>
    /// 格式化文件大小
    /// </summary>
    private string FormatSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}
