# 智能扫描算法 - 自定义路径检测

> 版本: v1.0.0 | 最后更新: 2025-11-26

## 🎯 问题场景

### 典型案例

```
微信缓存路径问题:
├── 默认路径: C:\Users\{User}\Documents\WeChat Files
├── 用户自定义: D:\MyData\WeChat
└── 问题: 用户忘记了自定义路径，软件只扫描默认路径会遗漏

类似问题:
├── QQ 自定义安装路径
├── 浏览器自定义缓存路径
├── IDE 自定义工作区路径
├── 数据库自定义数据目录
└── 开发工具自定义缓存路径
```

---

## 🔍 智能扫描策略

### 策略一: 多源路径检测

#### 1. 注册表检测

```csharp
public class PathDetectionService
{
    /// <summary>
    /// 从注册表检测软件路径
    /// </summary>
    public List<string> DetectFromRegistry(string softwareName)
    {
        var paths = new List<string>();

        // 常见的注册表位置
        var registryKeys = new[]
        {
            // 当前用户
            @"HKEY_CURRENT_USER\Software\{0}",
            @"HKEY_CURRENT_USER\Software\Wow6432Node\{0}",
            
            // 本地机器
            @"HKEY_LOCAL_MACHINE\SOFTWARE\{0}",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Wow6432Node\{0}",
            
            // 卸载信息
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{0}",
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\{0}"
        };

        foreach (var keyTemplate in registryKeys)
        {
            var keyPath = string.Format(keyTemplate, softwareName);
            var detectedPaths = ReadRegistryPaths(keyPath);
            paths.AddRange(detectedPaths);
        }

        return paths.Distinct().ToList();
    }

    private List<string> ReadRegistryPaths(string keyPath)
    {
        var paths = new List<string>();

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(keyPath) 
                ?? Registry.CurrentUser.OpenSubKey(keyPath);

            if (key == null)
                return paths;

            // 常见的路径值名称
            var valueNames = new[]
            {
                "InstallPath",
                "InstallLocation",
                "DataPath",
                "CachePath",
                "UserDataPath",
                "Path",
                "Location",
                "Directory"
            };

            foreach (var valueName in valueNames)
            {
                var value = key.GetValue(valueName) as string;
                if (!string.IsNullOrEmpty(value) && Directory.Exists(value))
                {
                    paths.Add(value);
                }
            }

            // 递归检查子键
            foreach (var subKeyName in key.GetSubKeyNames())
            {
                var subKeyPath = $"{keyPath}\\{subKeyName}";
                paths.AddRange(ReadRegistryPaths(subKeyPath));
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "读取注册表失败: {Key}", keyPath);
        }

        return paths;
    }
}
```

#### 2. 配置文件检测

```csharp
/// <summary>
/// 从软件配置文件检测路径
/// </summary>
public class ConfigFileDetectionService
{
    public List<string> DetectFromConfigFiles(SoftwareInfo software)
    {
        var paths = new List<string>();

        // 1. 检测常见配置文件位置
        var configLocations = new[]
        {
            software.InstallPath,
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        };

        // 2. 检测配置文件
        var configFilePatterns = new[]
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
            if (string.IsNullOrEmpty(location) || !Directory.Exists(location))
                continue;

            foreach (var pattern in configFilePatterns)
            {
                var configFiles = Directory.GetFiles(
                    location, 
                    pattern, 
                    SearchOption.AllDirectories);

                foreach (var configFile in configFiles)
                {
                    var detectedPaths = ParseConfigFile(configFile);
                    paths.AddRange(detectedPaths);
                }
            }
        }

        return paths.Distinct().ToList();
    }

    private List<string> ParseConfigFile(string configFile)
    {
        var paths = new List<string>();

        try
        {
            var content = File.ReadAllText(configFile);
            var extension = Path.GetExtension(configFile).ToLower();

            switch (extension)
            {
                case ".json":
                    paths.AddRange(ParseJsonConfig(content));
                    break;
                case ".xml":
                    paths.AddRange(ParseXmlConfig(content));
                    break;
                case ".ini":
                    paths.AddRange(ParseIniConfig(content));
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "解析配置文件失败: {File}", configFile);
        }

        return paths;
    }

    private List<string> ParseJsonConfig(string json)
    {
        var paths = new List<string>();

        try
        {
            var doc = JsonDocument.Parse(json);
            ExtractPathsFromJson(doc.RootElement, paths);
        }
        catch { }

        return paths;
    }

    private void ExtractPathsFromJson(JsonElement element, List<string> paths)
    {
        // 递归查找所有可能是路径的字符串值
        if (element.ValueKind == JsonValueKind.String)
        {
            var value = element.GetString();
            if (IsLikelyPath(value) && Directory.Exists(value))
            {
                paths.Add(value);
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

    private bool IsPathRelatedKey(string key)
    {
        var keywords = new[]
        {
            "path", "dir", "directory", "folder", "location",
            "cache", "data", "storage", "workspace", "root"
        };

        return keywords.Any(k => 
            key.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    private bool IsLikelyPath(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        // 检查是否像文件路径
        return (value.Contains(":\\") || value.StartsWith("\\\\")) &&
               value.Length > 3;
    }
}
```

#### 3. Everything 全盘搜索

```csharp
/// <summary>
/// 使用 Everything 搜索可能的缓存目录
/// </summary>
public class EverythingPathDetectionService
{
    private readonly IEverythingService _everything;

    public async Task<List<string>> DetectCacheDirectoriesAsync(
        string softwareName,
        CancellationToken cancellationToken = default)
    {
        var paths = new List<string>();

        // 1. 搜索包含软件名称的目录
        var query = $"folder: {softwareName}";
        var results = await _everything.SearchAsync(query, cancellationToken);

        foreach (var result in results)
        {
            // 检查是否是缓存相关目录
            if (IsCacheDirectory(result.FullPath))
            {
                paths.Add(result.FullPath);
            }
        }

        // 2. 搜索特定的缓存文件模式
        var cachePatterns = new[]
        {
            $"{softwareName} cache",
            $"{softwareName} temp",
            $"{softwareName}\\cache",
            $"{softwareName}\\data"
        };

        foreach (var pattern in cachePatterns)
        {
            var cacheResults = await _everything.SearchAsync(
                $"folder: \"{pattern}\"", 
                cancellationToken);
            
            paths.AddRange(cacheResults.Select(r => r.FullPath));
        }

        return paths.Distinct().ToList();
    }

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
```

---

### 策略二: 启发式分析

#### 文件特征分析

```csharp
/// <summary>
/// 通过文件特征判断是否是缓存目录
/// </summary>
public class HeuristicAnalysisService
{
    public async Task<CacheDirectoryScore> AnalyzeDirectoryAsync(string path)
    {
        var score = new CacheDirectoryScore { Path = path };

        // 1. 文件数量分析
        var fileCount = Directory.GetFiles(path, "*", SearchOption.AllDirectories).Length;
        if (fileCount > 100)
            score.AddScore(10, "包含大量文件");

        // 2. 文件类型分析
        var extensions = GetFileExtensions(path);
        if (extensions.Contains(".tmp") || extensions.Contains(".cache"))
            score.AddScore(20, "包含临时文件");

        // 3. 目录名称分析
        var dirName = Path.GetFileName(path).ToLower();
        if (dirName.Contains("cache") || dirName.Contains("temp"))
            score.AddScore(30, "目录名称包含缓存关键字");

        // 4. 文件修改时间分析
        var recentFiles = GetRecentlyModifiedFiles(path, TimeSpan.FromDays(30));
        if (recentFiles.Count > 50)
            score.AddScore(15, "有大量最近修改的文件");

        // 5. 文件大小分析
        var totalSize = await CalculateDirectorySizeAsync(path);
        if (totalSize > 100 * 1024 * 1024) // > 100MB
            score.AddScore(15, "目录占用空间较大");

        // 6. 特征文件检测
        if (HasCacheMarkerFiles(path))
            score.AddScore(20, "包含缓存标记文件");

        return score;
    }

    private bool HasCacheMarkerFiles(string path)
    {
        var markerFiles = new[]
        {
            "cache.db",
            "cache.manifest",
            ".cache",
            "index.dat",
            "cache.json"
        };

        return markerFiles.Any(marker => 
            File.Exists(Path.Combine(path, marker)));
    }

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
}

public class CacheDirectoryScore
{
    public string Path { get; set; } = string.Empty;
    public int TotalScore { get; private set; }
    public List<string> Reasons { get; } = new();

    public void AddScore(int points, string reason)
    {
        TotalScore += points;
        Reasons.Add($"+{points}: {reason}");
    }

    public bool IsLikelyCache => TotalScore >= 50;
}
```

---

### 策略三: 智能路径推断

#### 路径模式学习

```csharp
/// <summary>
/// 基于已知路径推断可能的自定义路径
/// </summary>
public class PathInferenceService
{
    public List<string> InferPossiblePaths(string defaultPath, string softwareName)
    {
        var possiblePaths = new List<string>();

        // 1. 获取默认路径的模式
        var pattern = ExtractPathPattern(defaultPath);

        // 2. 应用到所有驱动器
        var drives = DriveInfo.GetDrives()
            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
            .Select(d => d.Name);

        foreach (var drive in drives)
        {
            // 替换驱动器字母
            var inferredPath = pattern.Replace("C:", drive.TrimEnd('\\'));
            if (Directory.Exists(inferredPath))
            {
                possiblePaths.Add(inferredPath);
            }

            // 常见的自定义路径模式
            var customPatterns = new[]
            {
                $"{drive}MyData\\{softwareName}",
                $"{drive}Data\\{softwareName}",
                $"{drive}Software\\{softwareName}",
                $"{drive}{softwareName}",
                $"{drive}Program Files\\{softwareName}\\Data",
                $"{drive}Users\\Public\\{softwareName}"
            };

            foreach (var customPath in customPatterns)
            {
                if (Directory.Exists(customPath))
                {
                    possiblePaths.Add(customPath);
                }
            }
        }

        return possiblePaths;
    }

    private string ExtractPathPattern(string path)
    {
        // 提取路径模式，例如:
        // C:\Users\{User}\Documents\WeChat Files
        // -> {Drive}\Users\{User}\Documents\WeChat Files
        
        var pattern = path;
        
        // 替换用户名
        var userName = Environment.UserName;
        pattern = pattern.Replace(userName, "{User}");
        
        // 标记驱动器
        if (pattern.Length >= 2 && pattern[1] == ':')
        {
            pattern = "{Drive}" + pattern.Substring(2);
        }
        
        return pattern;
    }
}
```

---

## 🎯 综合智能扫描算法

### 完整实现

```csharp
public class SmartScanService
{
    private readonly PathDetectionService _pathDetection;
    private readonly ConfigFileDetectionService _configDetection;
    private readonly EverythingPathDetectionService _everythingDetection;
    private readonly HeuristicAnalysisService _heuristicAnalysis;
    private readonly PathInferenceService _pathInference;
    private readonly ILogger<SmartScanService> _logger;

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

        // 阶段 1: 检测默认路径
        progress?.Report(new ScanProgress { Status = "检测默认路径..." });
        var defaultPaths = GetDefaultPaths(software);
        result.AddPaths(defaultPaths, "默认路径");

        // 阶段 2: 注册表检测
        progress?.Report(new ScanProgress { Status = "检测注册表..." });
        var registryPaths = _pathDetection.DetectFromRegistry(software.Name);
        result.AddPaths(registryPaths, "注册表");

        // 阶段 3: 配置文件检测
        progress?.Report(new ScanProgress { Status = "检测配置文件..." });
        var configPaths = _configDetection.DetectFromConfigFiles(software);
        result.AddPaths(configPaths, "配置文件");

        // 阶段 4: Everything 全盘搜索
        progress?.Report(new ScanProgress { Status = "全盘搜索..." });
        var everythingPaths = await _everythingDetection.DetectCacheDirectoriesAsync(
            software.Name, 
            cancellationToken);
        result.AddPaths(everythingPaths, "全盘搜索");

        // 阶段 5: 路径推断
        progress?.Report(new ScanProgress { Status = "推断可能路径..." });
        var inferredPaths = _pathInference.InferPossiblePaths(
            software.DefaultCachePath, 
            software.Name);
        result.AddPaths(inferredPaths, "路径推断");

        // 阶段 6: 启发式分析
        progress?.Report(new ScanProgress { Status = "分析目录特征..." });
        var analyzedPaths = await AnalyzePathsAsync(result.AllPaths, cancellationToken);
        result.SetAnalysisResults(analyzedPaths);

        // 阶段 7: 扫描确认的路径
        progress?.Report(new ScanProgress { Status = "扫描缓存文件..." });
        var scanResults = await ScanConfirmedPathsAsync(
            result.ConfirmedPaths, 
            software,
            progress,
            cancellationToken);
        result.SetScanResults(scanResults);

        _logger.LogInformation(
            "智能扫描完成: 检测到 {Count} 个路径，确认 {Confirmed} 个",
            result.AllPaths.Count,
            result.ConfirmedPaths.Count);

        return result;
    }

    private async Task<Dictionary<string, CacheDirectoryScore>> AnalyzePathsAsync(
        List<string> paths,
        CancellationToken cancellationToken)
    {
        var results = new Dictionary<string, CacheDirectoryScore>();

        await Parallel.ForEachAsync(
            paths,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken
            },
            async (path, ct) =>
            {
                var score = await _heuristicAnalysis.AnalyzeDirectoryAsync(path);
                lock (results)
                {
                    results[path] = score;
                }
            });

        return results;
    }

    private async Task<List<CleanItem>> ScanConfirmedPathsAsync(
        List<string> paths,
        SoftwareInfo software,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();

        foreach (var path in paths)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            progress?.Report(new ScanProgress
            {
                Status = $"扫描: {path}",
                CurrentPath = path
            });

            var pathItems = await ScanDirectoryAsync(path, software, cancellationToken);
            items.AddRange(pathItems);
        }

        return items;
    }
}

public class SmartScanResult
{
    public string SoftwareName { get; set; } = string.Empty;
    public List<string> AllPaths { get; } = new();
    public Dictionary<string, string> PathSources { get; } = new();
    public Dictionary<string, CacheDirectoryScore> AnalysisResults { get; } = new();
    public List<CleanItem> ScanResults { get; } = new();

    public List<string> ConfirmedPaths => AnalysisResults
        .Where(kvp => kvp.Value.IsLikelyCache)
        .Select(kvp => kvp.Key)
        .ToList();

    public void AddPaths(IEnumerable<string> paths, string source)
    {
        foreach (var path in paths)
        {
            if (!AllPaths.Contains(path))
            {
                AllPaths.Add(path);
                PathSources[path] = source;
            }
        }
    }

    public void SetAnalysisResults(Dictionary<string, CacheDirectoryScore> results)
    {
        foreach (var kvp in results)
        {
            AnalysisResults[kvp.Key] = kvp.Value;
        }
    }

    public void SetScanResults(List<CleanItem> items)
    {
        ScanResults.AddRange(items);
    }
}
```

---

## 📊 扫描流程图

```
用户启动扫描
    ↓
┌─────────────────────────────────────┐
│ 阶段 1: 检测默认路径                │
│ - 软件预定义的默认路径              │
└─────────────────────────────────────┘
    ↓
┌─────────────────────────────────────┐
│ 阶段 2: 注册表检测                  │
│ - HKCU\Software\{软件名}            │
│ - HKLM\SOFTWARE\{软件名}            │
│ - 卸载信息                          │
└─────────────────────────────────────┘
    ↓
┌─────────────────────────────────────┐
│ 阶段 3: 配置文件检测                │
│ - config.json                       │
│ - settings.xml                      │
│ - *.ini                             │
└─────────────────────────────────────┘
    ↓
┌─────────────────────────────────────┐
│ 阶段 4: Everything 全盘搜索         │
│ - 搜索包含软件名的目录              │
│ - 搜索缓存相关目录                  │
└─────────────────────────────────────┘
    ↓
┌─────────────────────────────────────┐
│ 阶段 5: 路径推断                    │
│ - 基于默认路径推断其他驱动器        │
│ - 常见自定义路径模式                │
└─────────────────────────────────────┘
    ↓
┌─────────────────────────────────────┐
│ 阶段 6: 启发式分析                  │
│ - 文件数量分析                      │
│ - 文件类型分析                      │
│ - 目录名称分析                      │
│ - 文件修改时间分析                  │
│ - 目录大小分析                      │
│ - 特征文件检测                      │
│   ↓                                 │
│ 评分 >= 50 → 确认为缓存目录         │
└─────────────────────────────────────┘
    ↓
┌─────────────────────────────────────┐
│ 阶段 7: 扫描确认的路径              │
│ - 扫描所有确认的缓存目录            │
│ - 生成清理项列表                    │
└─────────────────────────────────────┘
    ↓
返回扫描结果
```

---

## 🎨 UI 展示

### 智能扫描结果展示

```
┌─────────────────────────────────────────┐
│  微信缓存扫描结果                        │
├─────────────────────────────────────────┤
│                                         │
│  ✅ 检测到 3 个缓存路径                 │
│                                         │
│  📁 C:\Users\User\Documents\WeChat Files│
│     来源: 默认路径                      │
│     大小: 5.2 GB                        │
│     置信度: ⭐⭐⭐⭐⭐ (100%)          │
│     [查看详情]                          │
│                                         │
│  📁 D:\MyData\WeChat                    │
│     来源: 注册表 + 全盘搜索             │
│     大小: 12.8 GB                       │
│     置信度: ⭐⭐⭐⭐⭐ (95%)           │
│     分析: +30 目录名包含缓存关键字      │
│           +20 包含临时文件              │
│           +15 有大量最近修改的文件      │
│           +15 目录占用空间较大          │
│           +20 包含缓存标记文件          │
│     [查看详情]                          │
│                                         │
│  📁 E:\Backup\WeChat_Old                │
│     来源: 全盘搜索                      │
│     大小: 3.1 GB                        │
│     置信度: ⭐⭐⭐ (60%)               │
│     分析: +30 目录名包含缓存关键字      │
│           +15 目录占用空间较大          │
│     ⚠️  可能是备份目录，建议确认       │
│     [查看详情] [排除]                   │
│                                         │
│  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━  │
│  总计可清理: 21.1 GB                    │
│  [全部清理] [自定义选择]                │
│                                         │
└─────────────────────────────────────────┘
```

---

## 🔑 关键优势

```
传统扫描:
❌ 只扫描默认路径
❌ 遗漏用户自定义路径
❌ 用户需要手动指定

智能扫描:
✅ 多源检测（注册表、配置文件、全盘搜索）
✅ 自动发现自定义路径
✅ 启发式分析确认缓存目录
✅ 路径推断覆盖所有驱动器
✅ 智能评分避免误判
✅ 用户无需手动操作
```

---

**最后更新**: 2025-11-26
