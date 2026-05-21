# CleanTools 插件编码规范

**版本**: 1.0  
**日期**: 2025-12-05  
**状态**: 标准文档  

---

## 核心原则

### 1. 单一职责原则（SRP）
- 每个类只做一件事
- 一个插件类对应一个plugin.json
- 业务逻辑与扫描逻辑分离

### 2. 依赖注入（DI）
- 通过构造函数注入依赖
- 不使用硬编码的服务实例
- 利用IPluginContext获取服务

### 3. 异步编程
- 所有I/O操作使用async/await
- 支持CancellationToken
- 不阻塞UI线程

### 4. 错误处理
- 完善的异常处理
- 详细的日志记录
- 优雅的降级处理

---

## 项目结构

### 标准目录结构

```
CleanTools.Plugin.{Name}/
├── CleanTools.Plugin.{Name}.csproj
├── {Name}Plugin.cs                 # 主插件类
├── Models/                         # 数据模型
│   ├── {Name}Config.cs
│   └── {Name}Item.cs
├── Services/                       # 业务服务
│   ├── I{Name}Service.cs
│   └── {Name}Service.cs
├── Helpers/                        # 辅助类
│   └── {Name}Helper.cs
├── plugin.json                     # 插件清单
├── README.md                       # 开发文档
└── bin/Debug/net8.0/
    ├── {Name}.dll
    └── plugin.json
```

### 文件命名规范
- 类文件：`{ClassName}.cs`
- 接口文件：`I{InterfaceName}.cs`
- 测试文件：`{ClassName}Tests.cs`
- 配置文件：`{Name}Config.cs`

---

## 代码规范

### 1. 方法长度

**规则**: 方法不超过50行

```csharp
// ❌ 错误：方法太长
public async Task<PluginScanResult> ScanAsync(...)
{
    // 100+ 行代码
}

// ✅ 正确：拆分成小方法
public async Task<PluginScanResult> ScanAsync(...)
{
    var items = await ScanItemsAsync();
    var groups = GroupItems(items);
    return CreateResult(groups);
}

private async Task<List<CleanItem>> ScanItemsAsync() { ... }
private List<ScanResultGroup> GroupItems(List<CleanItem> items) { ... }
private PluginScanResult CreateResult(List<ScanResultGroup> groups) { ... }
```

### 2. 参数数量

**规则**: 方法参数不超过3-4个

```csharp
// ❌ 错误：参数太多
public void ProcessFile(string path, string pattern, int maxSize, 
    bool recursive, string encoding, int timeout) { }

// ✅ 正确：使用对象包装
public class ScanOptions
{
    public string Path { get; set; }
    public string Pattern { get; set; }
    public int MaxSize { get; set; }
    public bool Recursive { get; set; }
    public string Encoding { get; set; }
    public int Timeout { get; set; }
}

public void ProcessFile(ScanOptions options) { }
```

### 3. 圈复杂度

**规则**: 圈复杂度不超过10

```csharp
// ❌ 错误：圈复杂度过高
public bool ValidateFile(string path)
{
    if (string.IsNullOrEmpty(path)) return false;
    if (!File.Exists(path)) return false;
    if (Path.GetExtension(path) != ".tmp") return false;
    if (new FileInfo(path).Length > 1000000) return false;
    if (DateTime.Now - File.GetLastWriteTime(path) < TimeSpan.FromDays(7)) return false;
    // ... 更多条件
    return true;
}

// ✅ 正确：拆分成多个方法
public bool ValidateFile(string path)
{
    return !string.IsNullOrEmpty(path)
        && File.Exists(path)
        && IsValidExtension(path)
        && IsValidSize(path)
        && IsOldEnough(path);
}

private bool IsValidExtension(string path) => Path.GetExtension(path) == ".tmp";
private bool IsValidSize(string path) => new FileInfo(path).Length <= 1000000;
private bool IsOldEnough(string path) => DateTime.Now - File.GetLastWriteTime(path) >= TimeSpan.FromDays(7);
```

### 4. 嵌套深度

**规则**: 嵌套不超过3层

```csharp
// ❌ 错误：嵌套太深
foreach (var item in items)
{
    if (item.IsValid)
    {
        foreach (var subItem in item.SubItems)
        {
            if (subItem.IsEnabled)
            {
                foreach (var file in subItem.Files)
                {
                    if (file.Size > 0)
                    {
                        // 处理逻辑
                    }
                }
            }
        }
    }
}

// ✅ 正确：提前返回，降低嵌套
foreach (var item in items)
{
    if (!item.IsValid) continue;
    
    foreach (var subItem in item.SubItems)
    {
        if (!subItem.IsEnabled) continue;
        
        ProcessFiles(subItem.Files);
    }
}

private void ProcessFiles(List<FileInfo> files)
{
    foreach (var file in files)
    {
        if (file.Size <= 0) continue;
        // 处理逻辑
    }
}
```

---

## 命名规范

### 类名
- 使用PascalCase
- 插件类：`{Name}Plugin`
- 服务类：`{Name}Service`
- 配置类：`{Name}Config`

```csharp
public class BrowserPlugin : ICleanerPlugin { }
public class BrowserService : IBrowserService { }
public class BrowserConfig { }
```

### 方法名
- 使用PascalCase
- 异步方法：`{Action}Async`
- 检查方法：`Is{Condition}`、`Has{Property}`
- 获取方法：`Get{Property}`

```csharp
public async Task ScanAsync() { }
public bool IsValidPath(string path) { }
public bool HasPermission(string path) { }
public List<CleanItem> GetItems() { }
```

### 变量名
- 使用camelCase
- 私有字段：`_fieldName`
- 本地变量：`variableName`
- 常量：`CONSTANT_NAME`

```csharp
private ILogger<BrowserPlugin> _logger;
private List<CleanItem> _items;
private const int MAX_FILE_SIZE = 1000000;

var itemCount = items.Count;
var isValid = ValidatePath(path);
```

---

## 异常处理

### 规则
- 捕获具体异常，不捕获Exception
- 记录异常日志
- 提供有意义的错误信息

```csharp
// ❌ 错误：捕获太宽泛
try
{
    // 代码
}
catch (Exception ex)
{
    // 处理
}

// ✅ 正确：捕获具体异常
try
{
    var items = Directory.GetFiles(path);
}
catch (DirectoryNotFoundException ex)
{
    _logger.LogWarning(ex, "目录不存在: {Path}", path);
    return new List<CleanItem>();
}
catch (UnauthorizedAccessException ex)
{
    _logger.LogWarning(ex, "无权访问: {Path}", path);
    return new List<CleanItem>();
}
```

---

## 日志记录

### 规则
- 使用ILogger记录
- 记录关键操作
- 使用适当的日志级别

```csharp
// 初始化
_logger.LogInformation("插件初始化完成，加载了 {Count} 个清理项", items.Count);

// 扫描
_logger.LogInformation("开始扫描: {Path}", path);
_logger.LogInformation("找到 {Count} 个文件", results.Count);

// 警告
_logger.LogWarning("路径不存在: {Path}", path);

// 错误
_logger.LogError(ex, "扫描失败: {Path}", path);
```

---

## 插件类实现

### 标准模板

```csharp
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.{Name};

/// <summary>
/// {Name}插件 - {功能描述}
/// </summary>
public class {Name}Plugin : ICleanerPlugin
{
    private readonly ILogger<{Name}Plugin> _logger;
    private IEverythingService? _everythingService;
    private List<CleanItemDefinition> _cleanItems = new();

    public {Name}Plugin(ILogger<{Name}Plugin> logger)
    {
        _logger = logger;
    }

    public PluginInfo Info { get; private set; } = new();

    /// <summary>
    /// 初始化插件
    /// </summary>
    public async Task InitializeAsync(IPluginContext context)
    {
        Info = new PluginInfo
        {
            Id = context.Manifest.Id,
            Name = context.Manifest.Name,
            Version = Version.Parse(context.Manifest.Version),
            Author = context.Manifest.Author,
            Description = context.Manifest.Description,
            Category = context.Manifest.Category ?? "其他",
            IsEnabled = true
        };

        _everythingService = context.GetService<IEverythingService>();
        _cleanItems = context.Manifest.CleanItems ?? new();

        _logger.LogInformation("{Name}插件初始化完成，加载了 {Count} 个清理项", 
            Info.Name, _cleanItems.Count);

        await Task.CompletedTask;
    }

    /// <summary>
    /// 检查插件是否支持当前环境
    /// </summary>
    public Task<bool> IsSupportedAsync() => Task.FromResult(true);

    /// <summary>
    /// 获取配置UI（如果有）
    /// </summary>
    public object? GetConfigurationUI() => null;

    /// <summary>
    /// 获取清理项定义
    /// </summary>
    public List<CleanItemDefinition> GetCleanItems() => _cleanItems;

    /// <summary>
    /// 获取插件参数
    /// </summary>
    public PluginParameters? GetParameters() => null;

    /// <summary>
    /// 扫描清理项
    /// </summary>
    public async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("开始扫描 {Name}", Info.Name);
        var groups = new List<ScanResultGroup>();

        if (_everythingService == null)
        {
            _logger.LogWarning("Everything服务未初始化");
            return CreateResult(groups);
        }

        // 扫描逻辑
        foreach (var item in _cleanItems.Where(i => i.Enabled))
        {
            var itemGroups = await ScanItemAsync(item, cancellationToken);
            groups.AddRange(itemGroups);
        }

        _logger.LogInformation("扫描完成，找到 {Count} 个分组", groups.Count);
        return CreateResult(groups);
    }

    /// <summary>
    /// 清理项目
    /// </summary>
    public async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var itemList = items.ToList();
        var deleted = 0;
        var totalSize = 0L;

        for (int i = 0; i < itemList.Count; i++)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var item = itemList[i];
            try
            {
                if (File.Exists(item.Path))
                {
                    File.Delete(item.Path);
                    deleted++;
                    totalSize += item.Size;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "删除文件失败: {Path}", item.Path);
            }

            progress?.Report(new CleanProgress
            {
                ProcessedItems = i + 1,
                TotalItems = itemList.Count
            });
        }

        return CleanResult.CreateSuccess(deleted, totalSize);
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    // 私有方法

    private async Task<List<ScanResultGroup>> ScanItemAsync(
        CleanItemDefinition item,
        CancellationToken cancellationToken)
    {
        var groups = new List<ScanResultGroup>();
        // 实现扫描逻辑
        return groups;
    }

    private PluginScanResult CreateResult(List<ScanResultGroup> groups)
    {
        return new PluginScanResult
        {
            PluginId = Info.Id,
            DisplayName = Info.Name,
            Success = true,
            Groups = groups
        };
    }
}
```

---

## 测试规范

### 单元测试模板

```csharp
using Xunit;
using Moq;
using CleanTools.SDK.Abstractions;

namespace CleanTools.Plugins.{Name}.Tests;

public class {Name}PluginTests
{
    private readonly Mock<ILogger<{Name}Plugin>> _mockLogger;
    private readonly {Name}Plugin _plugin;

    public {Name}PluginTests()
    {
        _mockLogger = new Mock<ILogger<{Name}Plugin>>();
        _plugin = new {Name}Plugin(_mockLogger.Object);
    }

    [Fact]
    public async Task InitializeAsync_ShouldSetPluginInfo()
    {
        // Arrange
        var context = new Mock<IPluginContext>();
        // ... 配置mock

        // Act
        await _plugin.InitializeAsync(context.Object);

        // Assert
        Assert.NotNull(_plugin.Info);
        Assert.Equal("插件ID", _plugin.Info.Id);
    }

    [Fact]
    public async Task ScanAsync_ShouldReturnValidResult()
    {
        // Arrange
        var options = new ScanOptions();

        // Act
        var result = await _plugin.ScanAsync(options);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
    }
}
```

---

## 检查清单

提交代码前，请检查：

- [ ] 方法长度 ≤ 50行
- [ ] 参数数量 ≤ 3-4个
- [ ] 圈复杂度 ≤ 10
- [ ] 嵌套深度 ≤ 3层
- [ ] 命名规范正确
- [ ] 异常处理完善
- [ ] 日志记录充分
- [ ] 没有硬编码
- [ ] 使用依赖注入
- [ ] 支持CancellationToken

---

## 常见错误

### ❌ 错误1：直接使用硬编码路径
```csharp
var path = "C:\\Windows\\Temp";  // 错误
var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");  // 正确
```

### ❌ 错误2：捕获Exception
```csharp
catch (Exception ex) { }  // 错误
catch (DirectoryNotFoundException ex) { }  // 正确
```

### ❌ 错误3：没有日志记录
```csharp
// 错误：无法追踪问题
_everythingService.SearchAsync(query);

// 正确：记录关键操作
_logger.LogInformation("执行搜索: {Query}", query);
var results = await _everythingService.SearchAsync(query);
_logger.LogInformation("搜索完成，找到 {Count} 项", results.Count);
```

---

## 参考资源

- [CleanTools SDK文档](../Architecture/PLUGIN_SYSTEM_ARCHITECTURE.md)
- [plugin.json规范](./PLUGIN_JSON_STANDARD.md)
- [C#编码规范](../Development/Coding-Standards.md)

---

**维护者**: CleanTools Team  
**最后更新**: 2025-12-05
