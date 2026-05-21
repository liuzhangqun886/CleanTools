# 依赖注入配置指南

> 版本: v1.0.0 | 最后更新: 2025-11-26

## 📋 概述

CleanTools 使用 Microsoft.Extensions.DependencyInjection 作为 DI 容器，所有服务都通过依赖注入进行管理。

---

## 🎯 服务注册

### 1. 核心服务注册

```csharp
using CleanTools.Core.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

// 创建服务集合
var services = new ServiceCollection();

// 加载配置
var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();

// 注册 CleanTools 核心服务
services.AddCleanToolsCore(configuration);

// 注册清理模块管理器
services.AddCleanerModuleManager();

// 构建服务提供者
var serviceProvider = services.BuildServiceProvider();
```

### 2. 使用 Host Builder（推荐）

```csharp
using Microsoft.Extensions.Hosting;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        // 注册 CleanTools 核心服务
        services.AddCleanToolsCore(context.Configuration);
        
        // 注册清理模块管理器
        services.AddCleanerModuleManager();
        
        // 注册 UI 服务（如果需要）
        // services.AddCleanToolsUI();
    })
    .Build();

await host.RunAsync();
```

---

## 📦 已注册的服务

### Everything 服务

| 服务 | 生命周期 | 说明 |
|------|---------|------|
| `IEverythingService` | Singleton | Everything 搜索服务 |
| `EverythingChecker` | Singleton | Everything 状态检查 |
| `EverythingGuideService` | Singleton | Everything 引导服务 |
| `IQueryBuilder` | Singleton | 查询构建器 |

### 文件服务

| 服务 | 生命周期 | 说明 |
|------|---------|------|
| `IFileService` | Singleton | 文件操作服务 |
| `PathWhitelistService` | Singleton | 路径白名单服务 |

### 扫描服务

| 服务 | 生命周期 | 说明 |
|------|---------|------|
| `ScanService` | Scoped | 扫描协调服务 |

### 清理服务

| 服务 | 生命周期 | 说明 |
|------|---------|------|
| `CleanService` | Scoped | 清理执行服务 |

### 删除服务

| 服务 | 生命周期 | 说明 |
|------|---------|------|
| `FastDeleteService` | Singleton | 快速并行删除 |
| `WindowsShellDeleteService` | Singleton | Windows Shell API 删除 |
| `HybridDeleteService` | Singleton | 混合策略删除 |

### 智能扫描服务

| 服务 | 生命周期 | 说明 |
|------|---------|------|
| `PathDetectionService` | Singleton | 路径检测服务 |
| `ConfigFileDetectionService` | Singleton | 配置文件检测 |
| `HeuristicAnalysisService` | Singleton | 启发式分析 |
| `SmartScanService` | Singleton | 智能扫描整合 |

### 规则引擎

| 服务 | 生命周期 | 说明 |
|------|---------|------|
| `RuleEngine` | Singleton | 规则执行引擎 |

### 清理模块

| 服务 | 生命周期 | 说明 |
|------|---------|------|
| `ICleanerModule` (多个实现) | Transient | 内置清理模块 |
| `CleanerModuleManager` | Singleton | 模块管理器 |

---

## ⚙️ 配置系统

### 配置文件 (appsettings.json)

```json
{
  "CleanTools": {
    "Everything": {
      "Enabled": true,
      "SearchTimeoutSeconds": 30,
      "MaxResults": 10000
    },
    "Scan": {
      "DefaultScanMode": "DeepScan",
      "EnableSmartScan": true,
      "TimeoutSeconds": 300,
      "MaxParallelism": 4
    },
    "Clean": {
      "MoveToRecycleBin": true,
      "SkipLockedFiles": true,
      "BackupBeforeClean": false,
      "MaxParallelism": 8
    },
    "Logging": {
      "LogLevel": "Information",
      "EnableFileLogging": true,
      "LogFilePath": "logs/cleantools.log",
      "MaxLogFileSizeMB": 10,
      "RetainedLogFileCount": 7
    },
    "UI": {
      "Theme": "Light",
      "Language": "zh-CN",
      "CheckEverythingOnStartup": true,
      "ShowStartupGuide": true,
      "WindowWidth": 1200,
      "WindowHeight": 800
    }
  }
}
```

### 使用配置

```csharp
using Microsoft.Extensions.Options;

public class MyService
{
    private readonly CleanToolsOptions _options;

    public MyService(IOptions<CleanToolsOptions> options)
    {
        _options = options.Value;
    }

    public void DoSomething()
    {
        var enabled = _options.Everything.Enabled;
        var theme = _options.UI.Theme;
        // ...
    }
}
```

---

## 🔧 服务使用示例

### 1. 使用清理模块管理器

```csharp
public class CleanupController
{
    private readonly CleanerModuleManager _moduleManager;
    private readonly ILogger<CleanupController> _logger;

    public CleanupController(
        CleanerModuleManager moduleManager,
        ILogger<CleanupController> logger)
    {
        _moduleManager = moduleManager;
        _logger = logger;
    }

    public async Task ScanAndCleanAsync()
    {
        // 获取所有启用的模块
        var modules = _moduleManager.GetEnabledModules();
        _logger.LogInformation("找到 {Count} 个启用的模块", modules.Count());

        // 扫描
        var scanOptions = new ScanOptions
        {
            ScanMode = ScanMode.DeepScan
        };

        var scanResults = await _moduleManager.ScanAllAsync(
            scanOptions,
            new Progress<ScanProgress>(p =>
            {
                _logger.LogInformation("扫描进度: {Percentage}%", p.Percentage);
            }));

        // 清理
        var cleanOptions = new CleanOptions
        {
            MoveToRecycleBin = true
        };

        var itemsByModule = scanResults.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.Items.AsEnumerable());

        var cleanResults = await _moduleManager.CleanAsync(
            itemsByModule,
            cleanOptions,
            new Progress<CleanProgress>(p =>
            {
                _logger.LogInformation("清理进度: {Percentage}%", p.Percentage);
            }));

        _logger.LogInformation("清理完成");
    }
}
```

### 2. 使用智能扫描服务

```csharp
public class SmartScanController
{
    private readonly SmartScanService _smartScan;
    private readonly ILogger<SmartScanController> _logger;

    public SmartScanController(
        SmartScanService smartScan,
        ILogger<SmartScanController> logger)
    {
        _smartScan = smartScan;
        _logger = logger;
    }

    public async Task SmartScanAsync(string softwareName)
    {
        var software = new SoftwareInfo
        {
            Name = softwareName,
            DefaultCachePath = @"C:\Users\User\AppData\Local\Software\Cache"
        };

        var result = await _smartScan.SmartScanAsync(
            software,
            new Progress<ScanProgress>(p =>
            {
                _logger.LogInformation("{Status}", p.Status);
            }));

        _logger.LogInformation(
            "智能扫描完成: 检测到 {Total} 个路径，确认 {Confirmed} 个",
            result.AllPaths.Count,
            result.ConfirmedPaths.Count);

        foreach (var path in result.ConfirmedPaths)
        {
            var score = result.AnalysisResults[path];
            _logger.LogInformation(
                "路径: {Path}, 评分: {Score}, 置信度: {Confidence}",
                path, score.TotalScore, score.Confidence);
        }
    }
}
```

### 3. 使用删除服务

```csharp
public class DeleteController
{
    private readonly HybridDeleteService _deleteService;
    private readonly ILogger<DeleteController> _logger;

    public DeleteController(
        HybridDeleteService deleteService,
        ILogger<DeleteController> logger)
    {
        _deleteService = deleteService;
        _logger = logger;
    }

    public async Task DeleteFilesAsync(IEnumerable<string> filePaths)
    {
        var options = new DeleteOptions
        {
            MoveToRecycleBin = true,
            SkipLockedFiles = true,
            MaxParallelism = 8
        };

        var result = await _deleteService.DeleteAsync(
            filePaths,
            options,
            new Progress<DeleteProgress>(p =>
            {
                _logger.LogInformation(
                    "删除进度: {Percentage}% ({Deleted}/{Total})",
                    p.Percentage, p.DeletedCount, p.TotalCount);
            }));

        _logger.LogInformation(
            "删除完成: 成功 {Success}, 失败 {Failed}, 跳过 {Skipped}",
            result.DeletedCount, result.FailedCount, result.SkippedCount);
    }
}
```

---

## 🎯 生命周期说明

### Singleton（单例）
- 整个应用程序生命周期内只创建一次
- 适用于无状态服务、配置服务
- 示例：`IEverythingService`, `HybridDeleteService`

### Scoped（作用域）
- 每个作用域（请求）创建一次
- 适用于有状态的业务逻辑服务
- 示例：`ScanService`, `CleanService`

### Transient（瞬时）
- 每次请求都创建新实例
- 适用于轻量级、无状态服务
- 示例：`ICleanerModule` 实现

---

## 📝 最佳实践

### 1. 构造函数注入

```csharp
// ✅ 推荐
public class MyService
{
    private readonly IDependency _dependency;

    public MyService(IDependency dependency)
    {
        _dependency = dependency;
    }
}

// ❌ 不推荐
public class MyService
{
    public void DoSomething(IServiceProvider serviceProvider)
    {
        var dependency = serviceProvider.GetService<IDependency>();
    }
}
```

### 2. 接口优先

```csharp
// ✅ 推荐 - 依赖接口
services.AddSingleton<IEverythingService, EverythingService>();

// ❌ 不推荐 - 依赖具体类
services.AddSingleton<EverythingService>();
```

### 3. 避免服务定位器模式

```csharp
// ❌ 不推荐 - 服务定位器
public class MyService
{
    public void DoSomething(IServiceProvider serviceProvider)
    {
        var service = serviceProvider.GetService<ISomeService>();
    }
}

// ✅ 推荐 - 构造函数注入
public class MyService
{
    private readonly ISomeService _service;

    public MyService(ISomeService service)
    {
        _service = service;
    }
}
```

---

## 🔍 调试技巧

### 查看已注册的服务

```csharp
var serviceProvider = services.BuildServiceProvider();

// 获取所有服务描述
var serviceDescriptors = services.ToList();

foreach (var descriptor in serviceDescriptors)
{
    Console.WriteLine($"{descriptor.ServiceType.Name} -> {descriptor.ImplementationType?.Name ?? "Factory"}");
    Console.WriteLine($"  Lifetime: {descriptor.Lifetime}");
}
```

### 验证服务配置

```csharp
// 验证所有服务都可以正确解析
var serviceProvider = services.BuildServiceProvider();

try
{
    var moduleManager = serviceProvider.GetRequiredService<CleanerModuleManager>();
    var smartScan = serviceProvider.GetRequiredService<SmartScanService>();
    var deleteService = serviceProvider.GetRequiredService<HybridDeleteService>();
    
    Console.WriteLine("所有服务配置正确！");
}
catch (Exception ex)
{
    Console.WriteLine($"服务配置错误: {ex.Message}");
}
```

---

**最后更新**: 2025-11-26
