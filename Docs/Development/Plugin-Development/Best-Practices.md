# 插件开发最佳实践

本文档提供 CleanTools 插件开发的最佳实践和建议。

## 错误处理

### 使用 try-catch 包装所有操作

```csharp
public override async Task<PluginScanResult> ScanAsync(
    ScanOptions options,
    IProgress<ScanProgress>? progress = null,
    CancellationToken cancellationToken = default)
{
    var items = new List<CleanItem>();
    var errors = new List<string>();

    try
    {
        foreach (var path in GetTargetPaths())
        {
            try
            {
                await ScanPathAsync(path, items, cancellationToken);
            }
            catch (UnauthorizedAccessException ex)
            {
                Context?.Logger.LogWarning("无权访问: {Path}", path);
                errors.Add($"无权访问: {path}");
            }
            catch (IOException ex)
            {
                Context?.Logger.LogWarning(ex, "IO错误: {Path}", path);
                errors.Add($"IO错误: {path}");
            }
        }
    }
    catch (Exception ex)
    {
        Context?.Logger.LogError(ex, "扫描过程发生严重错误");
        return new PluginScanResult
        {
            PluginId = Info.Id,
            Success = false,
            ErrorMessage = ex.Message
        };
    }

    return new PluginScanResult
    {
        PluginId = Info.Id,
        Success = true,
        Items = items,
        Warnings = errors
    };
}
```

### 不要吞掉异常

```csharp
// ❌ 错误做法
try
{
    File.Delete(path);
}
catch { }

// ✅ 正确做法
try
{
    File.Delete(path);
}
catch (Exception ex)
{
    Context?.Logger.LogWarning(ex, "删除文件失败: {Path}", path);
    // 根据情况决定是否继续或抛出
}
```

## 日志记录

### 使用适当的日志级别

```csharp
// 调试信息
Context?.Logger.LogDebug("开始扫描目录: {Path}", path);

// 一般信息
Context?.Logger.LogInformation("扫描完成，发现 {Count} 个文件", items.Count);

// 警告（可恢复的问题）
Context?.Logger.LogWarning("跳过无法访问的目录: {Path}", path);

// 错误（严重问题）
Context?.Logger.LogError(ex, "扫描失败: {Path}", path);
```

### 使用结构化日志

```csharp
// ❌ 字符串拼接
Context?.Logger.LogInformation("扫描 " + path + " 发现 " + count + " 个文件");

// ✅ 结构化参数
Context?.Logger.LogInformation("扫描 {Path} 发现 {Count} 个文件", path, count);
```

## 性能优化

### 使用异步操作

```csharp
// ❌ 同步阻塞
var content = File.ReadAllText(path);

// ✅ 异步非阻塞
var content = await File.ReadAllTextAsync(path, cancellationToken);
```

### 支持取消操作

```csharp
public override async Task<PluginScanResult> ScanAsync(
    ScanOptions options,
    IProgress<ScanProgress>? progress = null,
    CancellationToken cancellationToken = default)
{
    var items = new List<CleanItem>();
    var files = Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories);

    foreach (var file in files)
    {
        // 检查取消请求
        cancellationToken.ThrowIfCancellationRequested();
        
        // 或者优雅退出
        if (cancellationToken.IsCancellationRequested)
        {
            break;
        }

        items.Add(CreateCleanItem(file));
    }

    return new PluginScanResult { Items = items };
}
```

### 报告进度

```csharp
var total = files.Count;
var processed = 0;

foreach (var file in files)
{
    processed++;
    
    // 每处理 100 个文件报告一次进度
    if (processed % 100 == 0)
    {
        progress?.Report(new ScanProgress
        {
            CurrentItem = file,
            ProcessedCount = processed,
            TotalCount = total,
            Percentage = (double)processed / total * 100
        });
    }
}
```

### 使用并行处理（谨慎）

```csharp
// 对于 CPU 密集型操作
var results = await Parallel.ForEachAsync(
    files,
    new ParallelOptions 
    { 
        MaxDegreeOfParallelism = Environment.ProcessorCount,
        CancellationToken = cancellationToken 
    },
    async (file, ct) =>
    {
        // 处理文件
    });

// 注意：对于 IO 密集型操作，过多并行可能降低性能
```

## 资源管理

### 正确实现 IAsyncDisposable

```csharp
public class MyPlugin : BaseCleanerPlugin
{
    private FileSystemWatcher? _watcher;
    private bool _disposed;

    public override async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;

        // 释放托管资源
        _watcher?.Dispose();
        _watcher = null;

        // 调用基类
        await base.DisposeAsync();
    }
}
```

### 使用 using 语句

```csharp
// ✅ 自动释放资源
await using var stream = File.OpenRead(path);
using var reader = new StreamReader(stream);
var content = await reader.ReadToEndAsync();
```

## 配置管理

### 使用类型安全的配置

```csharp
// 定义配置类
public class MyPluginConfig
{
    public bool IncludeHidden { get; set; } = false;
    public int MaxFileSize { get; set; } = 100 * 1024 * 1024; // 100MB
    public List<string> ExcludePaths { get; set; } = new();
}

// 使用配置
var config = Context?.Configuration.Get<MyPluginConfig>("settings", new MyPluginConfig());
```

### 提供合理的默认值

```csharp
public class MyPluginConfig
{
    // 所有属性都有默认值
    public bool Enabled { get; set; } = true;
    public int Timeout { get; set; } = 30000;
    public string Pattern { get; set; } = "*.tmp";
}
```

## 安全性

### 验证路径

```csharp
private bool IsValidPath(string path)
{
    // 检查路径是否在允许的范围内
    var allowedPaths = new[]
    {
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Path.GetTempPath()
    };

    var fullPath = Path.GetFullPath(path);
    return allowedPaths.Any(allowed => 
        fullPath.StartsWith(allowed, StringComparison.OrdinalIgnoreCase));
}
```

### 使用白名单服务

```csharp
// 检查路径是否安全
if (!IsPathSafe(path))
{
    Context?.Logger.LogWarning("路径在白名单中，跳过: {Path}", path);
    continue;
}
```

### 不要硬编码敏感信息

```csharp
// ❌ 硬编码
var apiKey = "sk-1234567890";

// ✅ 使用配置
var apiKey = Context?.Configuration.Get<string>("apiKey", "");
```

## 用户体验

### 提供清晰的描述

```csharp
public override PluginInfo Info => new()
{
    Id = "com.example.tempcleaner",
    Name = "临时文件清理",
    Description = "清理系统临时文件夹中的过期文件，释放磁盘空间",
    // ...
};
```

### 设置合理的风险级别

```csharp
items.Add(new CleanItem
{
    Path = file,
    Name = info.Name,
    Size = info.Length,
    RiskLevel = DetermineRiskLevel(file)
});

private RiskLevel DetermineRiskLevel(string path)
{
    if (path.Contains("Cache")) return RiskLevel.Safe;
    if (path.Contains("Temp")) return RiskLevel.Low;
    if (path.Contains("AppData")) return RiskLevel.Medium;
    return RiskLevel.High;
}
```

## 测试建议

### 单元测试

```csharp
[Fact]
public async Task ScanAsync_ShouldReturnFiles_WhenTempFilesExist()
{
    // Arrange
    var plugin = new MyPlugin();
    var tempFile = Path.GetTempFileName();
    
    try
    {
        // Act
        var result = await plugin.ScanAsync(new ScanOptions());
        
        // Assert
        Assert.True(result.Success);
        Assert.Contains(result.Items, i => i.Path == tempFile);
    }
    finally
    {
        File.Delete(tempFile);
    }
}
```

### 集成测试

在真实环境中测试插件的完整流程：扫描 → 清理 → 验证。

## 常见问题

### Q: 如何处理文件被占用？

```csharp
try
{
    File.Delete(path);
}
catch (IOException ex) when (ex.HResult == -2147024864) // 文件被占用
{
    Context?.Logger.LogWarning("文件被占用，跳过: {Path}", path);
    // 可以选择稍后重试或跳过
}
```

### Q: 如何处理路径过长？

```csharp
// 使用长路径前缀
var longPath = path.Length > 260 ? @"\\?\" + path : path;
```

### Q: 如何获取管理员权限？

插件不应直接请求管理员权限。使用 `IAdminDeleteService` 来删除需要提权的文件：

```csharp
var adminService = Context?.GetService<IAdminDeleteService>();
if (adminService != null)
{
    await adminService.DeleteFilesAsync(adminFiles);
}
```
