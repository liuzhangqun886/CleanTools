# CleanTools 架构设计规范

> 版本: v1.0.0 | 最后更新: 2025-11-25

## 📋 目录

- [设计原则](#设计原则)
- [架构模式](#架构模式)
- [分层架构](#分层架构)
- [核心组件](#核心组件)
- [插件系统](#插件系统)
- [数据流设计](#数据流设计)
- [安全设计](#安全设计)
- [性能优化](#性能优化)

---

## 🎯 设计原则

### 1. SOLID 原则

#### 单一职责原则 (SRP)
- 每个类只负责一个功能领域
- 每个方法只做一件事
- 插件只处理特定软件的清理逻辑

**示例**:
```csharp
// ❌ 错误 - 职责混乱
public class CleanService
{
    public void ScanFiles() { }
    public void DeleteFiles() { }
    public void ShowUI() { }
    public void WriteLog() { }
}

// ✅ 正确 - 职责分离
public class ScanService { public void Scan() { } }
public class CleanService { public void Clean() { } }
public class LogService { public void Log() { } }
```

#### 开闭原则 (OCP)
- 对扩展开放，对修改封闭
- 通过插件系统扩展功能，不修改核心代码
- 使用接口和抽象类定义契约

**示例**:
```csharp
// 核心引擎不需要修改，通过插件扩展
public interface ICleanerPlugin
{
    Task<ScanResult> ScanAsync();
}

// 新增功能只需添加新插件
public class WeChatPlugin : ICleanerPlugin { }
public class QQPlugin : ICleanerPlugin { }
```

#### 里氏替换原则 (LSP)
- 子类可以替换父类
- 插件基类的所有实现都可互换使用

#### 接口隔离原则 (ISP)
- 接口职责单一，不强迫实现不需要的方法
- 插件可选择实现需要的接口

**示例**:
```csharp
// ❌ 错误 - 臃肿接口
public interface IPlugin
{
    Task Scan();
    Task Clean();
    UserControl GetUI();
    void ExportReport();
    void ImportConfig();
}

// ✅ 正确 - 接口隔离
public interface IScannablePlugin { Task Scan(); }
public interface ICleanablePlugin { Task Clean(); }
public interface IConfigurablePlugin { void ImportConfig(); }
```

#### 依赖倒置原则 (DIP)
- 依赖抽象而非具体实现
- 使用依赖注入容器管理依赖

---

### 2. 设计模式应用

#### 必须使用的模式

| 模式 | 应用场景 | 位置 |
|------|---------|------|
| **插件模式** | 插件系统 | CleanTools.PluginHost |
| **工厂模式** | 创建插件实例 | PluginFactory |
| **策略模式** | 不同清理策略 | CleanStrategy |
| **观察者模式** | 进度通知、事件 | IProgress, Events |
| **单例模式** | 全局服务 | PluginManager, ConfigService |
| **命令模式** | 可撤销操作 | CleanCommand |
| **模板方法** | 插件基类 | BaseCleanerPlugin |
| **依赖注入** | 服务管理 | Microsoft.Extensions.DI |

#### 禁止使用的反模式

- ❌ **上帝对象** - 一个类做所有事情
- ❌ **硬编码** - 配置写死在代码中
- ❌ **魔法数字** - 使用常量或配置
- ❌ **循环依赖** - 严格禁止
- ❌ **全局状态** - 除非必要，使用依赖注入

---

## 🏗️ 架构模式

### 整体架构：分层 + 插件化

```
┌─────────────────────────────────────────────────────────┐
│                    Presentation Layer                    │
│                    (CleanTools.UI)                       │
│              WPF + MVVM + Material Design                │
└─────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────┐
│                   Application Layer                      │
│                  (CleanTools.Core)                       │
│         Services, Use Cases, Business Logic              │
└─────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────┐
│                    Plugin Layer                          │
│              (CleanTools.PluginHost)                     │
│        Plugin Manager, Loader, Sandbox                   │
└─────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────┐
│                  Infrastructure Layer                    │
│                (CleanTools.SDK)                          │
│    Everything SDK, File System, Registry, Logging        │
└─────────────────────────────────────────────────────────┘
```

---

## 📚 分层架构

### Layer 1: Presentation Layer (表示层)

**职责**: UI 展示和用户交互

**技术栈**:
- WPF + .NET 8
- MVVM 模式
- MaterialDesignInXaml 或 HandyControl
- CommunityToolkit.Mvvm

**规范**:
```csharp
// ViewModel 规范
public class MainViewModel : ObservableObject
{
    private readonly ICleanService _cleanService;
    
    // 使用 [ObservableProperty] 自动生成属性
    [ObservableProperty]
    private string _statusMessage;
    
    // 使用 [RelayCommand] 自动生成命令
    [RelayCommand]
    private async Task ScanAsync()
    {
        // 业务逻辑委托给 Service
        await _cleanService.ScanAsync();
    }
}
```

**禁止事项**:
- ❌ ViewModel 中不允许直接操作文件系统
- ❌ ViewModel 中不允许包含业务逻辑
- ❌ View 的 Code-Behind 只允许 UI 相关代码
- ❌ 不允许在 View 中直接引用 Model

---

### Layer 2: Application Layer (应用层)

**职责**: 业务逻辑和用例编排

**核心服务**:
```csharp
namespace CleanTools.Core.Services
{
    // 扫描服务
    public interface IScanService
    {
        Task<ScanResult> ScanAsync(ScanOptions options);
        Task<ScanResult> QuickScanAsync();
        Task<ScanResult> DeepScanAsync();
    }
    
    // 清理服务
    public interface ICleanService
    {
        Task<CleanResult> CleanAsync(IEnumerable<CleanItem> items);
        Task<bool> CanCleanAsync(CleanItem item);
        Task<bool> UndoLastCleanAsync();
    }
    
    // 分析服务
    public interface IAnalysisService
    {
        Task<DiskAnalysisResult> AnalyzeDiskAsync(string driveLetter);
        Task<FileTypeStatistics> AnalyzeFileTypesAsync(string path);
    }
}
```

**规范**:
- 所有服务必须定义接口
- 使用依赖注入注册服务
- 服务必须是无状态的（Stateless）
- 异步方法必须使用 `Async` 后缀
- 使用 `CancellationToken` 支持取消

---

### Layer 3: Plugin Layer (插件层)

**职责**: 插件管理和隔离

**核心组件**:
```csharp
// 插件管理器
public interface IPluginManager
{
    Task<bool> LoadPluginAsync(string path);
    Task<bool> UnloadPluginAsync(string pluginId);
    IEnumerable<ICleanerPlugin> GetAllPlugins();
    ICleanerPlugin GetPlugin(string pluginId);
}

// 插件加载器
public interface IPluginLoader
{
    Task<ICleanerPlugin> LoadAsync(string assemblyPath);
    Task UnloadAsync(ICleanerPlugin plugin);
}

// 插件沙箱
public interface IPluginSandbox
{
    bool CheckPermission(ICleanerPlugin plugin, PluginPermission permission);
    void EnforcePermission(ICleanerPlugin plugin, PluginPermission permission);
}
```

---

### Layer 4: Infrastructure Layer (基础设施层)

**职责**: 底层技术实现

**核心组件**:
```csharp
// Everything 服务
public interface IEverythingService
{
    Task<IEnumerable<SearchResult>> SearchAsync(string query);
    IQueryBuilder CreateQuery();
}

// 文件服务
public interface IFileService
{
    Task<bool> DeleteFileAsync(string path, bool recycleBin = true);
    Task<long> GetFolderSizeAsync(string path);
    bool IsSafePath(string path);
}

// 注册表服务
public interface IRegistryService
{
    Task<RegistryValue> ReadValueAsync(string keyPath, string valueName);
    Task<bool> KeyExistsAsync(string keyPath);
}
```

---

## 🔌 插件系统设计

### 插件生命周期

```
┌──────────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐
│  发现     │ -> │  加载     │ -> │  初始化   │ -> │  运行     │
│ Discover │    │  Load    │    │   Init   │    │   Run    │
└──────────┘    └──────────┘    └──────────┘    └──────────┘
                                                      │
                                                      ↓
┌──────────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐
│  销毁     │ <- │  停止     │ <- │  暂停     │ <- │  激活     │
│ Dispose  │    │  Stop    │    │  Pause   │    │  Active  │
└──────────┘    └──────────┘    └──────────┘    └──────────┘
```

### 插件隔离机制

1. **程序集隔离**: 使用 `AssemblyLoadContext`
2. **权限隔离**: 基于 Attribute 的权限系统
3. **异常隔离**: 插件异常不影响主程序
4. **资源隔离**: 独立的数据目录和配置

### 插件通信机制

```csharp
// 插件间通信通过事件总线
public interface IEventBus
{
    void Publish<TEvent>(TEvent eventData) where TEvent : class;
    void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class;
    void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : class;
}

// 示例
public class PluginA : BaseCleanerPlugin
{
    public override async Task InitializeAsync(IPluginContext context)
    {
        // 订阅事件
        context.EventBus.Subscribe<ScanCompletedEvent>(OnScanCompleted);
    }
    
    private void OnScanCompleted(ScanCompletedEvent e)
    {
        // 处理事件
    }
}
```

---

## 🔄 数据流设计

### 扫描流程

```
用户触发扫描
    ↓
UI Layer (ViewModel)
    ↓
Application Layer (ScanService)
    ↓
Plugin Layer (PluginManager)
    ↓
各个插件并行扫描
    ↓
汇总结果
    ↓
返回 UI 展示
```

### 清理流程

```
用户选择清理项
    ↓
UI Layer (确认对话框)
    ↓
Application Layer (CleanService)
    ↓
创建备份/还原点
    ↓
Plugin Layer (执行清理)
    ↓
记录日志
    ↓
生成报告
    ↓
UI 展示结果
```

---

## 🔒 安全设计

### 1. 路径白名单

```csharp
public class PathWhitelistService
{
    private static readonly string[] ProtectedPaths = 
    {
        @"C:\Windows\System32",
        @"C:\Windows\SysWOW64",
        @"C:\Program Files\Windows Defender",
        @"C:\ProgramData\Microsoft\Windows\Start Menu"
    };
    
    public bool IsSafePath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        
        // 检查是否在保护路径中
        foreach (var protectedPath in ProtectedPaths)
        {
            if (fullPath.StartsWith(protectedPath, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        
        return true;
    }
}
```

### 2. 权限验证

```csharp
// 插件声明权限
[PluginPermission(PluginPermission.FileSystemDelete)]
public class MyPlugin : BaseCleanerPlugin
{
    public override async Task<CleanResult> CleanAsync(...)
    {
        // 自动验证权限
    }
}

// 权限拦截器
public class PermissionInterceptor
{
    public void BeforeMethodExecution(ICleanerPlugin plugin, string methodName)
    {
        var requiredPermission = GetRequiredPermission(methodName);
        if (!plugin.HasPermission(requiredPermission))
        {
            throw new UnauthorizedAccessException();
        }
    }
}
```

### 3. 操作审计

```csharp
public interface IAuditService
{
    Task LogOperationAsync(AuditLog log);
}

public class AuditLog
{
    public DateTime Timestamp { get; set; }
    public string PluginId { get; set; }
    public string Operation { get; set; }
    public string TargetPath { get; set; }
    public long AffectedSize { get; set; }
    public bool Success { get; set; }
}
```

---

## ⚡ 性能优化

### 1. 异步优先

```csharp
// ✅ 正确 - 使用异步
public async Task<ScanResult> ScanAsync()
{
    var tasks = plugins.Select(p => p.ScanAsync());
    var results = await Task.WhenAll(tasks);
    return Merge(results);
}

// ❌ 错误 - 同步阻塞
public ScanResult Scan()
{
    foreach (var plugin in plugins)
    {
        plugin.Scan(); // 阻塞
    }
}
```

### 2. 并行处理

```csharp
// 使用 Parallel.ForEachAsync (C# 11)
await Parallel.ForEachAsync(
    files,
    new ParallelOptions { MaxDegreeOfParallelism = 4 },
    async (file, ct) =>
    {
        await ProcessFileAsync(file, ct);
    }
);
```

### 3. 缓存策略

```csharp
public interface ICacheService
{
    Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan expiration);
}

// 使用示例
var result = await _cache.GetOrCreateAsync(
    "scan_result_temp",
    async () => await ScanTempFilesAsync(),
    TimeSpan.FromMinutes(5)
);
```

### 4. 内存管理

```csharp
// 大数据集使用流式处理
public async IAsyncEnumerable<CleanItem> ScanLargeDatasetAsync()
{
    await foreach (var item in _everything.SearchStreamAsync("*.tmp"))
    {
        yield return item;
    }
}
```

---

## 📊 监控和诊断

### 1. 日志规范

```csharp
public interface ILogger
{
    void Debug(string message, params object[] args);
    void Info(string message, params object[] args);
    void Warning(string message, params object[] args);
    void Error(string message, Exception ex = null, params object[] args);
}

// 使用示例
_logger.Info("开始扫描插件: {PluginName}", plugin.Info.Name);
_logger.Error("扫描失败: {Path}", path, exception);
```

### 2. 性能监控

```csharp
public class PerformanceMonitor
{
    public async Task<T> MeasureAsync<T>(string operationName, Func<Task<T>> operation)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var result = await operation();
            sw.Stop();
            _logger.Info("{Operation} 耗时: {ElapsedMs}ms", operationName, sw.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.Error("{Operation} 失败，耗时: {ElapsedMs}ms", operationName, sw.ElapsedMilliseconds, ex);
            throw;
        }
    }
}
```

---

## 🧪 测试策略

### 测试金字塔

```
        ┌─────────┐
        │   E2E   │  10%
        └─────────┘
      ┌─────────────┐
      │ Integration │  20%
      └─────────────┘
    ┌─────────────────┐
    │   Unit Tests    │  70%
    └─────────────────┘
```

### 单元测试规范

```csharp
[TestClass]
public class ScanServiceTests
{
    private Mock<IEverythingService> _everythingMock;
    private ScanService _sut; // System Under Test
    
    [TestInitialize]
    public void Setup()
    {
        _everythingMock = new Mock<IEverythingService>();
        _sut = new ScanService(_everythingMock.Object);
    }
    
    [TestMethod]
    public async Task ScanAsync_WhenCalled_ShouldReturnResults()
    {
        // Arrange
        var expectedResults = new List<SearchResult> { /* ... */ };
        _everythingMock
            .Setup(x => x.SearchAsync(It.IsAny<string>()))
            .ReturnsAsync(expectedResults);
        
        // Act
        var result = await _sut.ScanAsync();
        
        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(expectedResults.Count, result.Items.Count);
    }
}
```

---

## 📝 文档规范

### 代码注释

```csharp
/// <summary>
/// 扫描指定路径下的可清理文件
/// </summary>
/// <param name="path">要扫描的路径</param>
/// <param name="options">扫描选项</param>
/// <param name="progress">进度报告器</param>
/// <param name="cancellationToken">取消令牌</param>
/// <returns>扫描结果，包含所有可清理项</returns>
/// <exception cref="ArgumentNullException">当 path 为 null 时抛出</exception>
/// <exception cref="UnauthorizedAccessException">当没有访问权限时抛出</exception>
public async Task<ScanResult> ScanAsync(
    string path,
    ScanOptions options,
    IProgress<ScanProgress> progress,
    CancellationToken cancellationToken)
{
    // 实现
}
```

---

## 🚀 部署架构

### 发布配置

```xml
<!-- .csproj -->
<PropertyGroup>
    <PublishSingleFile>true</PublishSingleFile>
    <SelfContained>true</SelfContained>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <PublishReadyToRun>true</PublishReadyToRun>
    <PublishTrimmed>false</PublishTrimmed>
</PropertyGroup>
```

### 目录结构

```
CleanTools/
├── CleanTools.exe          # 主程序
├── Plugins/                # 插件目录
│   ├── Official/
│   └── Community/
├── Config/                 # 配置文件
│   ├── settings.json
│   └── whitelist.json
├── Data/                   # 数据目录
│   ├── logs/
│   └── cache/
└── Libs/                   # 第三方库
    └── Everything64.dll
```

---

## ✅ 架构检查清单

在开发过程中，定期检查：

- [ ] 是否遵循 SOLID 原则
- [ ] 是否正确使用设计模式
- [ ] 是否有循环依赖
- [ ] 接口是否职责单一
- [ ] 是否有硬编码配置
- [ ] 异步方法是否正确使用
- [ ] 是否有内存泄漏风险
- [ ] 异常处理是否完善
- [ ] 日志记录是否充分
- [ ] 单元测试覆盖率是否达标

---

## 📚 参考资料

- [Clean Architecture - Robert C. Martin](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Microsoft .NET Architecture Guides](https://dotnet.microsoft.com/learn/dotnet/architecture-guides)
- [Domain-Driven Design](https://martinfowler.com/bliki/DomainDrivenDesign.html)

---

**最后更新**: 2025-11-25  
**维护者**: CleanTools Team  
**版本**: v1.0.0
