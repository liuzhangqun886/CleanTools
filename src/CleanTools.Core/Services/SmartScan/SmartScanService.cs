using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using CleanTools.Core.Services.Everything;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.SmartScan;

/// <summary>
/// 智能扫描服务 - 整合多种检测策略
/// </summary>
public class SmartScanService
{
    private readonly PathDetectionService _pathDetection;
    private readonly ConfigFileDetectionService _configDetection;
    private readonly IEverythingService _everythingService;
    private readonly HeuristicAnalysisService _heuristicAnalysis;
    private readonly ILogger<SmartScanService> _logger;

    public SmartScanService(
        PathDetectionService pathDetection,
        ConfigFileDetectionService configDetection,
        IEverythingService everythingService,
        HeuristicAnalysisService heuristicAnalysis,
        ILogger<SmartScanService> logger)
    {
        _pathDetection = pathDetection;
        _configDetection = configDetection;
        _everythingService = everythingService;
        _heuristicAnalysis = heuristicAnalysis;
        _logger = logger;
    }

    /// <summary>
    /// 智能扫描：自动检测所有可能的缓存路径
    /// </summary>
    public async Task<SmartScanResult> SmartScanAsync(
        SoftwareInfo software,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = new SmartScanResult { SoftwareName = software.Name };

        _logger.LogInformation("开始智能扫描: {Software}", software.Name);

        try
        {
            // 阶段 1: 检测默认路径
            progress?.Report(new ScanProgress { Status = "检测默认路径..." });
            var defaultPaths = GetDefaultPaths(software);
            result.AddPaths(defaultPaths, "默认路径");
            _logger.LogInformation("默认路径: {Count} 个", defaultPaths.Count);

            // 阶段 2: 注册表检测
            progress?.Report(new ScanProgress { Status = "检测注册表..." });
            var registryPaths = _pathDetection.DetectFromRegistry(software.Name);
            result.AddPaths(registryPaths, "注册表");
            _logger.LogInformation("注册表路径: {Count} 个", registryPaths.Count);

            // 阶段 3: 配置文件检测
            progress?.Report(new ScanProgress { Status = "检测配置文件..." });
            var configPaths = _configDetection.DetectFromConfigFiles(software);
            result.AddPaths(configPaths, "配置文件");
            _logger.LogInformation("配置文件路径: {Count} 个", configPaths.Count);

            // 阶段 4: Everything 全盘搜索
            progress?.Report(new ScanProgress { Status = "全盘搜索..." });
            var everythingPaths = await DetectUsingEverythingAsync(software.Name, cancellationToken);
            result.AddPaths(everythingPaths, "全盘搜索");
            _logger.LogInformation("全盘搜索路径: {Count} 个", everythingPaths.Count);

            // 阶段 5: 路径推断
            progress?.Report(new ScanProgress { Status = "推断可能路径..." });
            var inferredPaths = InferPossiblePaths(software);
            result.AddPaths(inferredPaths, "路径推断");
            _logger.LogInformation("推断路径: {Count} 个", inferredPaths.Count);

            // 阶段 6: 启发式分析
            progress?.Report(new ScanProgress { Status = "分析目录特征..." });
            var analyzedPaths = await AnalyzePathsAsync(result.AllPaths, progress, cancellationToken);
            result.SetAnalysisResults(analyzedPaths);
            _logger.LogInformation("分析完成: 确认 {Count} 个缓存目录", result.ConfirmedPaths.Count);

            _logger.LogInformation(
                "智能扫描完成: 检测到 {Total} 个路径，确认 {Confirmed} 个，不确定 {Uncertain} 个",
                result.AllPaths.Count,
                result.ConfirmedPaths.Count,
                result.UncertainPaths.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "智能扫描失败: {Software}", software.Name);
        }

        return result;
    }

    /// <summary>
    /// 获取默认路径
    /// </summary>
    private List<string> GetDefaultPaths(SoftwareInfo software)
    {
        var paths = new List<string>();

        if (!string.IsNullOrEmpty(software.DefaultCachePath) && Directory.Exists(software.DefaultCachePath))
        {
            paths.Add(software.DefaultCachePath);
        }

        if (!string.IsNullOrEmpty(software.InstallPath) && Directory.Exists(software.InstallPath))
        {
            paths.Add(software.InstallPath);
        }

        return paths;
    }

    /// <summary>
    /// 使用 Everything 检测路径
    /// </summary>
    private async Task<List<string>> DetectUsingEverythingAsync(
        string softwareName,
        CancellationToken cancellationToken)
    {
        var paths = new List<string>();

        try
        {
            // 检查 Everything 是否可用
            if (!_everythingService.IsRunning())
            {
                _logger.LogWarning("Everything 未运行，跳过全盘搜索");
                return paths;
            }

            // 搜索包含软件名称的目录
            var query = $"folder: {softwareName}";
            var results = await _everythingService.SearchAsync(query, cancellationToken);

            foreach (var result in results.Take(50)) // 限制结果数量
            {
                if (IsCacheDirectory(result.FullPath))
                {
                    paths.Add(result.FullPath);
                }
            }

            // 搜索特定的缓存文件模式
            var cachePatterns = new[]
            {
                $"{softwareName} cache",
                $"{softwareName} temp",
                $"{softwareName}\\cache",
                $"{softwareName}\\data"
            };

            foreach (var pattern in cachePatterns)
            {
                var cacheResults = await _everythingService.SearchAsync(
                    $"folder: \"{pattern}\"",
                    cancellationToken);

                paths.AddRange(cacheResults.Take(20).Select(r => r.FullPath));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Everything 搜索失败");
        }

        return paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// 推断可能的路径
    /// </summary>
    private List<string> InferPossiblePaths(SoftwareInfo software)
    {
        var paths = new List<string>();

        if (string.IsNullOrEmpty(software.DefaultCachePath))
            return paths;

        try
        {
            // 获取所有固定驱动器
            var drives = DriveInfo.GetDrives()
                .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
                .Select(d => d.Name.TrimEnd('\\'))
                .ToList();

            // 提取路径模式
            var pattern = ExtractPathPattern(software.DefaultCachePath);

            // 应用到所有驱动器
            foreach (var drive in drives)
            {
                var inferredPath = pattern.Replace("{Drive}", drive);
                if (Directory.Exists(inferredPath))
                {
                    paths.Add(inferredPath);
                }

                // 常见的自定义路径模式
                var customPatterns = new[]
                {
                    $"{drive}\\MyData\\{software.Name}",
                    $"{drive}\\Data\\{software.Name}",
                    $"{drive}\\Software\\{software.Name}",
                    $"{drive}\\{software.Name}"
                };

                foreach (var customPath in customPatterns)
                {
                    if (Directory.Exists(customPath))
                    {
                        paths.Add(customPath);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "路径推断失败");
        }

        return paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// 提取路径模式
    /// </summary>
    private string ExtractPathPattern(string path)
    {
        var pattern = path;

        // 替换用户名
        var userName = Environment.UserName;
        pattern = pattern.Replace(userName, "{User}", StringComparison.OrdinalIgnoreCase);

        // 标记驱动器
        if (pattern.Length >= 2 && pattern[1] == ':')
        {
            pattern = "{Drive}" + pattern.Substring(2);
        }

        return pattern;
    }

    /// <summary>
    /// 分析路径列表
    /// </summary>
    private async Task<Dictionary<string, CacheDirectoryScore>> AnalyzePathsAsync(
        List<string> paths,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var results = new Dictionary<string, CacheDirectoryScore>();
        var totalPaths = paths.Count;
        var processedPaths = 0;

        await Parallel.ForEachAsync(
            paths,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken
            },
            async (path, ct) =>
            {
                var score = await _heuristicAnalysis.AnalyzeDirectoryAsync(path, ct);
                
                lock (results)
                {
                    results[path] = score;
                    processedPaths++;

                    progress?.Report(new ScanProgress
                    {
                        Status = $"分析目录特征... ({processedPaths}/{totalPaths})",
                        CurrentPath = path,
                        Percentage = processedPaths * 100 / totalPaths
                    });
                }
            });

        return results;
    }

    /// <summary>
    /// 检查是否是缓存目录
    /// </summary>
    private bool IsCacheDirectory(string path)
    {
        var cacheKeywords = new[]
        {
            "cache", "temp", "tmp", "data", "storage",
            "files", "downloads", "backup"
        };

        var pathLower = path.ToLower();
        return cacheKeywords.Any(k => pathLower.Contains(k));
    }
}
