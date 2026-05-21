# CleanTools 插件系统架构设计

## 概述

CleanTools 插件系统采用基于 AssemblyLoadContext 的动态加载机制，提供安全、可扩展的插件开发平台。

## 核心架构

```
┌─────────────────────────────────────────────────┐
│              CleanTools.UI (Host)               │
│  ┌───────────────────────────────────────────┐  │
│  │         Plugin Host Layer                 │  │
│  │  - PluginLoader                          │  │
│  │  - PluginManager                         │  │
│  │  - PluginLifecycleManager                │  │
│  │  - PermissionManager                     │  │
│  └───────────────────────────────────────────┘  │
│  ┌───────────────────────────────────────────┐  │
│  │         Plugin Context Layer              │  │
│  │  - PluginContext (IPluginContext)        │  │
│  │  - ServiceProvider                       │  │
│  │  - EventBus                              │  │
│  └───────────────────────────────────────────┘  │
└─────────────────────────────────────────────────┘
                       ↕ API
┌─────────────────────────────────────────────────┐
│           CleanTools.SDK (API Layer)            │
│  - ICleanerPlugin                               │
│  - IPluginContext                               │
│  - IPluginHost                                  │
│  - PluginMetadata                               │
└─────────────────────────────────────────────────┘
                       ↕
┌─────────────────────────────────────────────────┐
│          Plugin DLLs (Third-party)              │
│  - MyCustomCleaner.dll                          │
│  - AnotherPlugin.dll                            │
└─────────────────────────────────────────────────┘
```

## 1. 插件加载机制

### 1.1 加载流程

```
扫描插件目录
    ↓
读取 plugin.json
    ↓
验证插件清单
    ↓
检查版本兼容性
    ↓
创建 AssemblyLoadContext
    ↓
加载插件程序集
    ↓
解析依赖项
    ↓
实例化插件类
    ↓
调用 Initialize()
    ↓
注册到 PluginManager
```

### 1.2 关键类

```csharp
// CleanTools.PluginHost/PluginLoader.cs
public class PluginLoader
{
    private readonly Dictionary<string, PluginLoadContext> _loadContexts;
    
    public async Task<LoadedPlugin> LoadPluginAsync(string pluginPath);
    public Task UnloadPluginAsync(string pluginId);
    public bool ValidatePluginManifest(PluginManifest manifest);
    private AssemblyLoadContext CreateLoadContext(string pluginId);
}

// CleanTools.PluginHost/PluginLoadContext.cs
public class PluginLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;
    
    public PluginLoadContext(string pluginPath) 
        : base(isCollectible: true)
    {
        _resolver = new AssemblyDependencyResolver(pluginPath);
    }
}
```

## 2. 插件清单（plugin.json）

### 2.1 清单结构

```json
{
  "id": "com.example.mycleaner",
  "name": "My Custom Cleaner",
  "version": "1.0.0",
  "author": "Author Name",
  "description": "Plugin description",
  "website": "https://example.com",
  "license": "MIT",
  
  "compatibility": {
    "minHostVersion": "1.0.0",
    "maxHostVersion": "2.0.0"
  },
  
  "assembly": {
    "main": "MyCustomCleaner.dll",
    "entryClass": "MyCustomCleaner.Plugin"
  },
  
  "dependencies": [
    {
      "name": "Newtonsoft.Json",
      "version": "13.0.3"
    }
  ],
  
  "permissions": [
    "filesystem:read",
    "filesystem:write",
    "registry:read",
    "network:http"
  ],
  
  "category": "cleaner",
  "icon": "icon.png",
  "screenshots": ["screen1.png", "screen2.png"],
  
  "settings": {
    "configFile": "config.json",
    "settingsPage": "SettingsView.xaml"
  }
}
```

### 2.2 清单验证规则

- `id`: 必须唯一，格式：`com.author.pluginname`
- `version`: 遵循 SemVer 规范
- `compatibility`: 检查宿主版本兼容性
- `permissions`: 声明式权限模型

## 3. 插件生命周期

### 3.1 生命周期状态

```
Unknown → Loading → Loaded → Initializing → Ready → Enabled/Disabled
                                                  ↓
                                              Unloading → Unloaded
                                                  ↓
                                                Error
```

### 3.2 生命周期接口

```csharp
// CleanTools.SDK/Abstractions/ICleanerPlugin.cs
public interface ICleanerPlugin : IAsyncDisposable
{
    // 插件信息
    PluginInfo Info { get; }

    // 生命周期
    Task InitializeAsync(IPluginContext context);
    Task<bool> IsSupportedAsync();

    // 清理项定义
    List<CleanItemDefinition> GetCleanItems();
    PluginParameters? GetParameters();

    // 扫描和清理
    Task<PluginScanResult> ScanAsync(ScanOptions options, IProgress<ScanProgress>? progress, CancellationToken ct);
    Task<CleanResult> CleanAsync(IEnumerable<CleanItem> items, CleanOptions options, IProgress<CleanProgress>? progress, CancellationToken ct);

    // 配置界面
    object? GetConfigurationUI();
}
```

### 3.3 生命周期管理器

```csharp
// CleanTools.PluginHost/PluginLifecycleManager.cs
public class PluginLifecycleManager
{
    public async Task<bool> InitializePluginAsync(ICleanerPlugin plugin);
    public async Task EnablePluginAsync(string pluginId);
    public async Task DisablePluginAsync(string pluginId);
    public async Task UnloadPluginAsync(string pluginId);
    
    public event EventHandler<PluginStateChangedEventArgs> StateChanged;
}
```

## 4. 权限系统

### 4.1 权限模型

```csharp
// CleanTools.SDK/Security/PluginPermission.cs
public enum PluginPermissionType
{
    FileSystemRead,
    FileSystemWrite,
    FileSystemDelete,
    RegistryRead,
    RegistryWrite,
    NetworkHttp,
    NetworkHttps,
    ProcessExecution,
    SystemInformation
}

// CleanTools.PluginHost/Security/PermissionManager.cs
public class PermissionManager
{
    public bool CheckPermission(string pluginId, PluginPermissionType permission);
    public void GrantPermission(string pluginId, PluginPermissionType permission);
    public void RevokePermission(string pluginId, PluginPermissionType permission);
    
    // 文件路径白名单
    public bool IsPathAllowed(string pluginId, string path);
}
```

### 4.2 权限检查拦截器

```csharp
// CleanTools.PluginHost/Security/PermissionInterceptor.cs
public class PermissionInterceptor
{
    public void InterceptFileAccess(string pluginId, string path, FileAccessMode mode)
    {
        if (!_permissionManager.CheckPermission(pluginId, ToPermissionType(mode)))
            throw new UnauthorizedAccessException($"Plugin {pluginId} lacks permission");
            
        if (!_permissionManager.IsPathAllowed(pluginId, path))
            throw new UnauthorizedAccessException($"Access to {path} is denied");
    }
}
```

## 5. 插件上下文（IPluginContext）

### 5.1 上下文接口

```csharp
// CleanTools.SDK/Abstractions/IPluginContext.cs
public interface IPluginContext
{
    // 插件信息
    string PluginId { get; }
    string PluginDirectory { get; }
    PluginManifest Manifest { get; }
    
    // 服务访问
    IServiceProvider Services { get; }
    IPluginLogger Logger { get; }
    IPluginConfiguration Configuration { get; }
    
    // 主机服务
    IPluginHost Host { get; }
    
    // 事件总线
    IEventBus EventBus { get; }
    
    // 资源管理
    void RegisterResource(string key, IDisposable resource);
    void ReleaseResources();
}
```

### 5.2 服务提供

```csharp
// 插件可访问的服务
context.Services.GetService<IFileService>();
context.Services.GetService<IEverythingService>();
context.Services.GetService<IWhitelistService>();
context.Services.GetService<IFileTypeService>();
```

## 6. 插件通信

### 6.1 事件总线

```csharp
// CleanTools.SDK/Events/IEventBus.cs
public interface IEventBus
{
    void Publish<TEvent>(TEvent eventData) where TEvent : class;
    IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class;
}

// 使用示例
context.EventBus.Subscribe<FileScanCompletedEvent>(e => 
{
    // 处理事件
});
```

### 6.2 插件间消息

```csharp
// CleanTools.SDK/Messaging/IPluginMessaging.cs
public interface IPluginMessaging
{
    Task SendMessageAsync(string targetPluginId, object message);
    IDisposable Subscribe<TMessage>(Func<TMessage, Task> handler);
}
```

## 7. 插件配置

### 7.1 配置接口

```csharp
// CleanTools.SDK/Configuration/IPluginConfiguration.cs
public interface IPluginConfiguration
{
    T Get<T>(string key, T defaultValue = default);
    void Set<T>(string key, T value);
    Task SaveAsync();
    Task LoadAsync();
}
```

### 7.2 配置文件位置

```
%AppData%/CleanTools/Plugins/{PluginId}/config.json
```

## 8. 插件发现和注册

### 8.1 插件目录结构

```
CleanTools/
└── plugins/
    ├── com.example.plugin1/
    │   ├── plugin.json
    │   ├── Plugin1.dll
    │   ├── icon.png
    │   └── dependencies/
    └── com.example.plugin2/
        ├── plugin.json
        └── Plugin2.dll
```

### 8.2 自动发现

```csharp
// CleanTools.PluginHost/PluginDiscovery.cs
public class PluginDiscovery
{
    public async Task<List<PluginManifest>> DiscoverPluginsAsync(string pluginDirectory)
    {
        var manifests = new List<PluginManifest>();
        
        foreach (var dir in Directory.GetDirectories(pluginDirectory))
        {
            var manifestPath = Path.Combine(dir, "plugin.json");
            if (File.Exists(manifestPath))
            {
                var manifest = await LoadManifestAsync(manifestPath);
                if (ValidateManifest(manifest))
                    manifests.Add(manifest);
            }
        }
        
        return manifests;
    }
}
```

## 9. 错误处理和隔离

### 9.1 插件隔离

- 每个插件在独立的 AssemblyLoadContext 中运行
- 插件异常不影响主程序
- 支持热重载和卸载

### 9.2 异常处理

```csharp
try
{
    await plugin.ScanAsync(...);
}
catch (Exception ex)
{
    _logger.LogError(ex, "Plugin {PluginId} scan failed", plugin.Id);
    await _lifecycleManager.DisablePluginAsync(plugin.Id);
    
    // 通知用户
    await _dialogService.ShowErrorAsync($"插件 {plugin.Name} 执行失败");
}
```

## 10. 性能优化

### 10.1 延迟加载

- 插件在首次使用时才加载
- 支持按需卸载释放内存

### 10.2 并行扫描

```csharp
var tasks = _plugins
    .Where(p => p.IsEnabled)
    .Select(p => p.ScanAsync(options, progress, cancellationToken));
    
var results = await Task.WhenAll(tasks);
```

## 实施状态

### 已完成功能

#### 核心架构
- [x] ICleanerPlugin 接口定义（含完整方法签名）
- [x] PluginLoader 实现（AssemblyLoadContext 动态加载）
- [x] PluginManifest 解析（JSON 格式）
- [x] PluginContext 实现（Services、Logger、Configuration）

#### 生命周期管理
- [x] PluginLifecycleManager（状态机）
- [x] PluginStateRepository（SQLite 持久化）
- [x] 热重载支持（含回滚机制）
- [x] 插件启用/禁用状态持久化

#### 配置系统
- [x] IPluginConfiguration 接口和实现
- [x] 用户配置持久化
- [x] 开发环境自动路径识别

#### 已实现插件
- [x] Plugin.RecycleBin - 回收站清理
- [x] Plugin.Windows - Windows 系统垃圾
- [x] Plugin.Browser - 浏览器缓存
- [x] Plugin.LargeFiles - 大文件检测
- [x] Plugin.CustomDirectory - 自定义目录
- [x] Plugin.RogueSoftware - 流氓软件检测

### 后续可扩展
- [ ] 权限沙箱细化
- [ ] 插件市场集成
- [ ] 开发者工具/调试面板

---

**设计原则**: 安全、可扩展、易用
**最后更新**: 2026-01-29
