# CleanTools 开发规则

> 基于项目实际代码分析总结，非通用理论规范

## 命名约定

| 类型 | 约定 | 示例 |
|------|------|------|
| 私有字段 | `_camelCase` | `private readonly ILogger<T> _logger;` |
| 属性 | `PascalCase` | `public string Name { get; set; }` |
| 方法 | `PascalCase` | `public void Initialize()` |
| 异步方法 | 后缀 `Async` | `DeleteFileAsync`, `SearchAsync` |
| 布尔方法 | 前缀 `Is/Can/Has` | `IsRunning()`, `CanClean()`, `HasIpcError()` |
| 局部变量 | `camelCase` | `var successCount = 0;` |
| 常量 | `CONSTANT_CASE` | `private const uint WM_DROPFILES = 0x0233;` |

## 方法签名规范

### 异步方法标准签名

```csharp
public async Task<TResult> MethodNameAsync(
    RequiredParam1 param1,
    RequiredParam2 param2,
    IProgress<TProgress>? progress = null,        // 可选，倒数第二
    CancellationToken cancellationToken = default) // 最后一个参数
```

### 参数验证

```csharp
public async Task<bool> DeleteFileAsync(string path, bool moveToRecycleBin = true)
{
    ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));
    // ...
}
```

## 依赖注入

### 服务生命周期

| 类型 | Lifetime | 示例 |
|------|----------|------|
| 核心服务 | Singleton | `IEverythingService`, `IFileService`, `PathWhitelistService` |
| 业务服务 | Scoped | `IScanService`, `ICleanService` |
| ViewModel | Transient | `ScanViewModel`, `CleanViewModel` |

### 注册方式

```csharp
// CleanTools.Core/DependencyInjection/ServiceCollectionExtensions.cs
public static IServiceCollection AddCleanToolsCore(this IServiceCollection services)
{
    services.AddSingleton<IEverythingService, EverythingService>();
    services.AddScoped<IScanService, ScanService>();
    return services;
}

// App.xaml.cs 中 ViewModel
services.AddTransient<ScanViewModel>();
```

### 构造器注入

```csharp
public class FileService : IFileService
{
    private readonly ILogger<FileService> _logger;
    private readonly PathWhitelistService _whitelistService;

    public FileService(
        ILogger<FileService> logger,
        PathWhitelistService whitelistService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _whitelistService = whitelistService ?? throw new ArgumentNullException(nameof(whitelistService));
    }
}
```

## MVVM 实现（MVVM Toolkit）

### ViewModel 基本结构

```csharp
public partial class ScanViewModel : ObservableObject
{
    private CancellationTokenSource? _cancellationTokenSource;

    // 自动生成 OnPropertyChanged
    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private int _progress;

    [ObservableProperty]
    private string _statusText = "准备扫描...";

    // 集合属性
    public ObservableCollection<ScanResultGroupViewModel> ScanResultGroups { get; } = new();

    // 命令 - 自动生成 ICommand 和 CanExecute
    [RelayCommand(CanExecute = nameof(CanStartScan))]
    private async Task StartScanAsync()
    {
        IsScanning = true;
        try
        {
            _cancellationTokenSource = new CancellationTokenSource();
            // 业务逻辑...
        }
        finally
        {
            IsScanning = false;
            _cancellationTokenSource?.Dispose();
        }
    }

    private bool CanStartScan() => !IsScanning;

    [RelayCommand(CanExecute = nameof(CanStopScan))]
    private void StopScan() => _cancellationTokenSource?.Cancel();

    private bool CanStopScan() => IsScanning;
}
```

### 进度报告

```csharp
var progress = new Progress<ScanProgress>(p =>
{
    Progress = p.Percentage;
    StatusText = p.Status;
    CurrentPath = p.CurrentPath;
});

await service.ScanAsync(options, progress, _cancellationTokenSource.Token);
```

## Everything 集成

### 搜索 API 使用

```csharp
// 通过 DI 注入
private readonly IEverythingService _everythingService;

// 基本搜索
var results = await _everythingService.SearchAsync("*.tmp", cancellationToken);

// 路径搜索
var query = $"path:\"{expandedPath}\"";
var results = await _everythingService.SearchAsync(query, cancellationToken);

// 扩展名搜索
var results = await _everythingService.SearchByExtensionAsync("log", cancellationToken);
```

### 降级策略

```csharp
try
{
    if (_everythingService != null)
    {
        var results = await _everythingService.SearchAsync(query, cancellationToken);
        // 处理结果...
    }
}
catch (Exception ex)
{
    _logger.LogWarning(ex, "Everything 搜索失败，使用传统方式");
    // 降级到 Directory.GetFiles()
    var files = Directory.GetFiles(path, "*.*", SearchOption.AllDirectories);
}
```

### 线程安全

EverythingService 内部使用 `lock` 保证线程安全：

```csharp
lock (_lockObject)
{
    EverythingNative.Everything_SetSearchW(query);
    EverythingNative.Everything_QueryW(true);
    // ...
}
```

## 异步和取消

### CancellationToken 检查

```csharp
foreach (var item in itemList)
{
    if (cancellationToken.IsCancellationRequested)
    {
        result.Status = CleanStatus.Cancelled;
        break;
    }

    // 处理...
}
```

### 同步代码包装

```csharp
return await Task.Run(() =>
{
    lock (_lockObject)
    {
        // 同步操作...
    }
}, cancellationToken);
```

## 错误处理

### 三层异常处理模式

```csharp
public async Task<CleanResult> CleanAsync(...)
{
    var result = new CleanResult { Status = CleanStatus.Cleaning };

    try
    {
        foreach (var item in itemList)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                result.Status = CleanStatus.Cancelled;
                break;
            }

            try
            {
                // 单项操作
                var deleted = await _fileService.DeleteFileAsync(item.Path);
                if (deleted)
                    freedSpace += item.Size;
                else
                    result.FailedItems.Add(item);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理文件失败: {Path}", item.Path);
                result.FailedItems.Add(item);
                // 继续处理下一项
            }
        }

        result.Status = CleanStatus.Completed;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "清理操作失败");
        result.Status = CleanStatus.Failed;
        result.ErrorMessage = ex.Message;
    }
    finally
    {
        result.EndTime = DateTime.Now;
    }

    return result;
}
```

### 日志级别

| 级别 | 使用场景 | 示例 |
|------|---------|------|
| Debug | 调试信息 | `LogDebug("搜索结果数量: {Count}", count)` |
| Information | 主要流程 | `LogInformation("开始清理，共 {Count} 项", count)` |
| Warning | 降级/非致命错误 | `LogWarning("Everything 不可用，使用传统方式")` |
| Error | 异常 | `LogError(ex, "删除文件失败: {Path}", path)` |

### 结构化日志

```csharp
// 使用模板参数，不用字符串插值
_logger.LogInformation("开始扫描插件: {PluginId}, 模式: {Mode}", pluginId, mode);
_logger.LogError(ex, "文件操作失败: {Path}, 操作: {Operation}", path, operation);
```

## 插件开发

### 插件基本结构

```csharp
public class MyCleanPlugin : BaseCleanerPlugin
{
    private readonly ILogger<MyCleanPlugin> _logger;
    private IEverythingService? _everythingService;

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.myplugin",
        Name = "我的清理插件",
        Category = "自定义",
        Description = "插件描述",
        Icon = "IconName"
    };

    public override async Task InitializeAsync(IPluginContext context)
    {
        await base.InitializeAsync(context);
        _everythingService = context.GetService<IEverythingService>();
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();
        // 实现扫描逻辑...
    }

    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        // 实现清理逻辑...
    }
}
```

### 删除操作

```csharp
var deleteResult = await DeleteFilesAsync(
    fileItems,
    new UnifiedDeleteOptions
    {
        MoveToRecycleBin = options.MoveToRecycleBin,
        MaxParallelism = 4  // 最多 4 并行线程
    },
    deleteProgress,
    cancellationToken);
```

## 文件大小参考

项目中的实际文件大小：

| 文件 | 行数 | 说明 |
|------|------|------|
| ScanViewModel.cs | ~880 行 | 复杂 ViewModel，包含状态管理 |
| WhitelistService.cs | ~347 行 | CRUD 服务 |
| EverythingService.cs | ~308 行 | P/Invoke 包装 |
| FileService.cs | ~279 行 | 文件操作服务 |
| CleanService.cs | ~152 行 | 清理服务 |

方法长度通常在 20-80 行，复杂方法（如 CleanAsync）可达 90+ 行。

## 路径安全

### 删除前检查

```csharp
if (!IsSafePath(path))
{
    _logger.LogWarning("路径在白名单保护范围内，拒绝删除: {Path}", path);
    return false;
}
```

### 环境变量展开

```csharp
var path = Environment.ExpandEnvironmentVariables(pathTemplate);
// 例如: %LOCALAPPDATA%\Temp -> C:\Users\xxx\AppData\Local\Temp
```

## 数据管理规范

### 规则数据存储

**禁止硬编码规则数据到代码中**。所有规则类数据（如流氓软件特征、签名黑名单、白名单等）必须存储在 SQLite 数据库中。

```
❌ 错误方式：在代码中硬编码规则列表
var folderRules = new List<string> { @"\360\", @"\2345\", ... };

✅ 正确方式：从数据库读取，通过 MCP 或 UI 维护
SELECT FolderName FROM RogueFolderPatterns WHERE IsEnabled = 1;
```

### 规则维护方式

1. **开发时**：使用 MCP SQLite 工具直接操作数据库
   ```sql
   INSERT INTO RogueFolderPatterns (FolderName, DisplayName, Description, Category, Source)
   VALUES ('\新流氓\', '显示名', '描述', 'Rogue', 'user');
   ```

2. **运行时**：通过 UI 界面或规则更新服务维护

3. **不需要"首次运行初始化规则"**：数据库随程序分发，已包含完整规则

### 数据库表

流氓软件规则相关表（位于 `data/FileTypes.db`）：

| 表名 | 用途 |
|------|------|
| `RogueFolderPatterns` | 目录特征规则 |
| `RogueSignatures` | 签名黑名单 |
| `RogueWhitelist` | 白名单 |
| `RogueExcludePaths` | 排除路径 |
| `RogueMetadata` | 元数据（版本等）|
