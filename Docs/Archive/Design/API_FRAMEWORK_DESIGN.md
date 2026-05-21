# CleanTools API 框架设计

## 概述

为插件开发者提供完整、安全、易用的 API 接口，涵盖文件操作、扫描清理、UI扩展、数据访问等核心功能。

## API 架构层次

```
┌─────────────────────────────────────────┐
│      Plugin Developer Code             │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│    CleanTools.SDK (Public API)          │
│  - Core APIs                            │
│  - File APIs                            │
│  - UI APIs                              │
│  - Data APIs                            │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│    API Implementation Layer             │
│  - Permission Checks                    │
│  - Validation                           │
│  - Logging                              │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│    Core Services                        │
│  - FileService                          │
│  - EverythingService                    │
│  - WhitelistService                     │
└─────────────────────────────────────────┘
```

## 1. 核心 API (Core APIs)

### 1.1 插件基础接口

```csharp
// CleanTools.SDK/Abstractions/ICleanerPlugin.cs
public interface ICleanerPlugin
{
    // 元数据
    string Id { get; }
    string Name { get; }
    string Version { get; }
    string Description { get; }
    string Author { get; }
    
    // 生命周期
    Task InitializeAsync(IPluginContext context);
    Task OnEnabledAsync();
    Task OnDisabledAsync();
    Task ShutdownAsync();
    
    // 功能
    Task<ScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
        
    Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
```

### 1.2 插件上下文接口

```csharp
// CleanTools.SDK/Abstractions/IPluginContext.cs
public interface IPluginContext
{
    // 基本信息
    string PluginId { get; }
    string PluginDirectory { get; }
    PluginManifest Manifest { get; }
    
    // 核心服务
    IPluginLogger Logger { get; }
    IPluginConfiguration Configuration { get; }
    IPluginHost Host { get; }
    
    // 服务访问器
    IServiceProvider Services { get; }
    
    // 事件通信
    IEventBus EventBus { get; }
    
    // 资源管理
    void RegisterDisposable(IDisposable resource);
    Task<T> ExecuteWithPermissionAsync<T>(
        PluginPermissionType permission, 
        Func<Task<T>> action);
}
```

### 1.3 宿主服务接口

```csharp
// CleanTools.SDK/Abstractions/IPluginHost.cs
public interface IPluginHost
{
    // 宿主信息
    string Version { get; }
    string DataDirectory { get; }
    
    // 插件管理
    IEnumerable<PluginInfo> GetLoadedPlugins();
    Task<bool> IsPluginLoadedAsync(string pluginId);
    
    // UI 服务
    Task<bool> ShowDialogAsync(string title, string message);
    Task<string?> ShowOpenFileDialogAsync(FileDialogOptions options);
    Task<string?> ShowSaveFileDialogAsync(FileDialogOptions options);
    Task ShowNotificationAsync(string message, NotificationType type);
    
    // 导航
    Task NavigateToPageAsync(string pageId);
}
```

## 2. 文件操作 API (File APIs)

### 2.1 安全文件服务

```csharp
// CleanTools.SDK/Services/IPluginFileService.cs
public interface IPluginFileService
{
    // 文件检查
    Task<bool> FileExistsAsync(string path);
    Task<bool> DirectoryExistsAsync(string path);
    Task<FileInfo> GetFileInfoAsync(string path);
    Task<DirectoryInfo> GetDirectoryInfoAsync(string path);
    
    // 文件操作（需要权限）
    Task<byte[]> ReadFileBytesAsync(string path);
    Task<string> ReadFileTextAsync(string path);
    Task WriteFileBytesAsync(string path, byte[] content);
    Task WriteFileTextAsync(string path, string content);
    
    // 删除操作（需要权限）
    Task<bool> DeleteFileAsync(string path, bool permanent = false);
    Task<bool> DeleteDirectoryAsync(string path, bool recursive = false);
    
    // 批量操作
    Task<int> DeleteFilesAsync(
        IEnumerable<string> paths,
        IProgress<int>? progress = null);
}
```

### 2.2 Everything 搜索 API

```csharp
// CleanTools.SDK/Services/IPluginSearchService.cs
public interface IPluginSearchService
{
    // 快速搜索
    Task<IEnumerable<SearchResult>> SearchAsync(string query);
    
    // 高级搜索
    Task<IEnumerable<SearchResult>> SearchAsync(SearchQuery query);
    
    // 路径搜索
    Task<IEnumerable<SearchResult>> SearchInPathAsync(
        string path, 
        string pattern,
        bool includeSubdirectories = true);
    
    // 大小过滤
    Task<IEnumerable<SearchResult>> SearchByS izeAsync(
        long minSize, 
        long? maxSize = null);
}

// CleanTools.SDK/Models/SearchQuery.cs
public class SearchQuery
{
    public string? Pattern { get; set; }
    public string? Extension { get; set; }
    public string? Path { get; set; }
    public long? MinSize { get; set; }
    public long? MaxSize { get; set; }
    public DateTime? ModifiedAfter { get; set; }
    public DateTime? ModifiedBefore { get; set; }
    public int? Limit { get; set; }
}
```

### 2.3 文件类型识别 API

```csharp
// CleanTools.SDK/Services/IPluginFileTypeService.cs
public interface IPluginFileTypeService
{
    // 类型识别
    Task<FileTypeInfo?> GetFileTypeAsync(string extension);
    Task<string?> GetDescriptionAsync(string extension);
    Task<CategoryInfo?> GetCategoryAsync(string extension);
    
    // 类型注册（插件自定义）
    Task RegisterFileTypeAsync(FileTypeInfo fileType);
    
    // 批量查询
    Task<Dictionary<string, FileTypeInfo>> GetFileTypesAsync(
        IEnumerable<string> extensions);
}
```

### 2.4 白名单检查 API

```csharp
// CleanTools.SDK/Services/IPluginWhitelistService.cs
public interface IPluginWhitelistService
{
    // 检查保护
    Task<bool> IsProtectedAsync(string path);
    Task<WhitelistRule?> GetMatchedRuleAsync(string path);
    
    // 批量检查
    Task<Dictionary<string, bool>> CheckMultipleAsync(
        IEnumerable<string> paths);
    
    // 规则查询（只读）
    Task<IEnumerable<WhitelistRule>> GetActiveRulesAsync();
    
    // 插件可以建议规则，但不能直接添加
    Task SuggestRuleAsync(WhitelistRule rule);
}
```

## 3. UI 扩展 API (UI APIs)

### 3.1 菜单扩展

```csharp
// CleanTools.SDK/UI/IMenuExtension.cs
public interface IMenuExtension
{
    Task RegisterMenuItemAsync(MenuItemDefinition menuItem);
    Task UnregisterMenuItemAsync(string menuItemId);
}

public class MenuItemDefinition
{
    public string Id { get; set; }
    public string Text { get; set; }
    public string? Icon { get; set; }
    public string? ParentMenuId { get; set; }
    public int Order { get; set; }
    public ICommand Command { get; set; }
}
```

### 3.2 设置页面扩展

```csharp
// CleanTools.SDK/UI/ISettingsExtension.cs
public interface ISettingsExtension
{
    Task RegisterSettingsPageAsync(SettingsPageDefinition page);
}

public class SettingsPageDefinition
{
    public string Id { get; set; }
    public string Title { get; set; }
    public string? Icon { get; set; }
    public Type ViewModelType { get; set; }
    public Type? ViewType { get; set; }
}
```

### 3.3 对话框和通知 API

```csharp
// CleanTools.SDK/UI/IPluginDialogService.cs
public interface IPluginDialogService
{
    // 消息框
    Task ShowMessageAsync(string title, string message);
    Task<bool> ShowConfirmAsync(string title, string message);
    Task ShowErrorAsync(string title, string error);
    
    // 输入框
    Task<string?> ShowInputAsync(string title, string prompt);
    
    // 进度对话框
    Task ShowProgressAsync(
        string title, 
        Func<IProgress<int>, CancellationToken, Task> work);
    
    // 自定义对话框
    Task<TResult?> ShowCustomDialogAsync<TViewModel, TResult>(
        Action<TViewModel>? configure = null);
}

// CleanTools.SDK/UI/IPluginNotificationService.cs
public interface IPluginNotificationService
{
    Task ShowInfoAsync(string message, int? duration = null);
    Task ShowSuccessAsync(string message);
    Task ShowWarningAsync(string message);
    Task ShowErrorAsync(string message);
}
```

## 4. 数据访问 API (Data APIs)

### 4.1 配置存储 API

```csharp
// CleanTools.SDK/Data/IPluginConfiguration.cs
public interface IPluginConfiguration
{
    // 基本访问
    T Get<T>(string key, T defaultValue = default);
    void Set<T>(string key, T value);
    bool Contains(string key);
    void Remove(string key);
    
    // 持久化
    Task SaveAsync();
    Task LoadAsync();
    Task ResetAsync();
    
    // 分组配置
    IPluginConfiguration GetSection(string sectionName);
    
    // 配置变更通知
    event EventHandler<ConfigurationChangedEventArgs> Changed;
}
```

### 4.2 缓存 API

```csharp
// CleanTools.SDK/Data/IPluginCache.cs
public interface IPluginCache
{
    // 基本缓存
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
    Task RemoveAsync(string key);
    Task<bool> ExistsAsync(string key);
    
    // 批量操作
    Task<Dictionary<string, T>> GetManyAsync<T>(IEnumerable<string> keys);
    Task SetManyAsync<T>(Dictionary<string, T> items, TimeSpan? expiration = null);
    
    // 清理
    Task ClearAsync();
}
```

### 4.3 本地存储 API

```csharp
// CleanTools.SDK/Data/IPluginStorage.cs
public interface IPluginStorage
{
    // 插件数据目录
    string DataDirectory { get; }
    
    // 文件操作
    Task<string> GetFilePathAsync(string filename);
    Task<byte[]> ReadBytesAsync(string filename);
    Task WriteBytesAsync(string filename, byte[] data);
    Task<string> ReadTextAsync(string filename);
    Task WriteTextAsync(string filename, string text);
    
    // JSON 序列化
    Task<T?> ReadJsonAsync<T>(string filename);
    Task WriteJsonAsync<T>(string filename, T data);
    
    // 文件管理
    Task<bool> FileExistsAsync(string filename);
    Task DeleteFileAsync(string filename);
    Task<IEnumerable<string>> ListFilesAsync();
}
```

## 5. 日志 API (Logging APIs)

### 5.1 插件日志接口

```csharp
// CleanTools.SDK/Logging/IPluginLogger.cs
public interface IPluginLogger
{
    // 基本日志
    void LogTrace(string message, params object[] args);
    void LogDebug(string message, params object[] args);
    void LogInformation(string message, params object[] args);
    void LogWarning(string message, params object[] args);
    void LogError(string message, params object[] args);
    void LogCritical(string message, params object[] args);
    
    // 异常日志
    void LogError(Exception exception, string message, params object[] args);
    void LogCritical(Exception exception, string message, params object[] args);
    
    // 结构化日志
    void Log(LogLevel level, string message, params object[] args);
    void Log(LogLevel level, Exception? exception, string message, params object[] args);
    
    // 作用域
    IDisposable BeginScope<TState>(TState state);
}
```

## 6. 事件和消息 API (Events & Messaging)

### 6.1 事件总线

```csharp
// CleanTools.SDK/Events/IEventBus.cs
public interface IEventBus
{
    // 发布事件
    void Publish<TEvent>(TEvent eventData) where TEvent : class;
    Task PublishAsync<TEvent>(TEvent eventData) where TEvent : class;
    
    // 订阅事件
    IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class;
    IDisposable Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : class;
    
    // 条件订阅
    IDisposable Subscribe<TEvent>(
        Func<TEvent, bool> filter, 
        Action<TEvent> handler) where TEvent : class;
}
```

### 6.2 内置事件

```csharp
// CleanTools.SDK/Events/BuiltInEvents.cs

// 扫描事件
public class ScanStartedEvent
{
    public string ModuleId { get; set; }
    public DateTime StartTime { get; set; }
}

public class ScanCompletedEvent
{
    public string ModuleId { get; set; }
    public ScanResult Result { get; set; }
    public TimeSpan Duration { get; set; }
}

// 清理事件
public class CleanStartedEvent
{
    public string ModuleId { get; set; }
    public int ItemCount { get; set; }
}

public class CleanCompletedEvent
{
    public string ModuleId { get; set; }
    public CleanResult Result { get; set; }
}

// 系统事件
public class ApplicationStartedEvent { }
public class ApplicationShuttingDownEvent { }
public class SettingsChangedEvent { }
```

## 7. 实用工具 API (Utility APIs)

### 7.1 路径工具

```csharp
// CleanTools.SDK/Utilities/IPathUtilities.cs
public interface IPathUtilities
{
    // 路径处理
    string NormalizePath(string path);
    string ExpandEnvironmentVariables(string path);
    bool IsAbsolutePath(string path);
    string GetRelativePath(string basePath, string targetPath);
    
    // 路径验证
    bool IsValidPath(string path);
    bool IsSystemPath(string path);
    bool IsUserDataPath(string path);
    
    // 特殊目录
    string GetTempDirectory();
    string GetUserDataDirectory();
    string GetApplicationDataDirectory();
}
```

### 7.2 格式化工具

```csharp
// CleanTools.SDK/Utilities/IFormattingUtilities.cs
public interface IFormattingUtilities
{
    string FormatFileSize(long bytes);
    string FormatDuration(TimeSpan duration);
    string FormatDateTime(DateTime dateTime, string? format = null);
    string FormatNumber(long number);
}
```

## 8. API 使用示例

### 8.1 完整插件示例

```csharp
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;

public class MyCustomCleaner : ICleanerPlugin
{
    private IPluginContext _context;
    private IPluginFileService _fileService;
    private IPluginLogger _logger;
    
    public string Id => "com.example.mycleaner";
    public string Name => "My Custom Cleaner";
    public string Version => "1.0.0";
    
    public async Task InitializeAsync(IPluginContext context)
    {
        _context = context;
        _logger = context.Logger;
        _fileService = context.Services.GetService<IPluginFileService>();
        
        _logger.LogInformation("Plugin initialized");
        
        // 订阅事件
        _context.EventBus.Subscribe<ScanStartedEvent>(OnScanStarted);
    }
    
    public async Task<ScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = new ScanResult();
        var searchService = _context.Services.GetService<IPluginSearchService>();
        
        // 使用 Everything 搜索
        var files = await searchService.SearchAsync(new SearchQuery
        {
            Extension = "tmp",
            Path = @"C:\Temp"
        });
        
        foreach (var file in files)
        {
            // 检查白名单
            var whitelistService = _context.Services.GetService<IPluginWhitelistService>();
            if (await whitelistService.IsProtectedAsync(file.Path))
                continue;
            
            var fileInfo = await _fileService.GetFileInfoAsync(file.Path);
            result.Items.Add(new CleanItem
            {
                Path = file.Path,
                Size = fileInfo.Length,
                Type = CleanItemType.File
            });
            
            progress?.Report(new ScanProgress 
            { 
                ItemsFound = result.Items.Count 
            });
        }
        
        _logger.LogInformation("Scan completed, found {Count} items", result.Items.Count);
        return result;
    }
    
    public async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = new CleanResult();
        int processed = 0;
        
        foreach (var item in items)
        {
            try
            {
                await _fileService.DeleteFileAsync(item.Path);
                result.SuccessItems.Add(item);
                result.CleanedItems++;
                result.FreedSpace += item.Size;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete {Path}", item.Path);
                result.FailedItems.Add(item);
            }
            
            progress?.Report(new CleanProgress 
            { 
                ProcessedItems = ++processed,
                TotalItems = items.Count()
            });
        }
        
        return result;
    }
    
    private void OnScanStarted(ScanStartedEvent e)
    {
        _logger.LogInformation("Scan started: {ModuleId}", e.ModuleId);
    }
    
    public Task OnEnabledAsync() => Task.CompletedTask;
    public Task OnDisabledAsync() => Task.CompletedTask;
    public Task ShutdownAsync() 
    {
        _context.EventBus.UnsubscribeAll();
        return Task.CompletedTask;
    }
}
```

## 9. API 版本管理

### 9.1 版本策略

- API 遵循语义化版本（SemVer）
- 主版本号：破坏性变更
- 次版本号：新增功能（向后兼容）
- 修订号：Bug 修复

### 9.2 兼容性保证

```csharp
// CleanTools.SDK/Compatibility/ApiVersion.cs
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Class)]
public class ApiVersionAttribute : Attribute
{
    public string Version { get; }
    public ApiVersionAttribute(string version) => Version = version;
}

// 使用
[ApiVersion("1.0.0")]
public interface IPluginFileService { }
```

## 10. API 文档和工具

### 10.1 IntelliSense 文档

所有 API 接口提供完整的 XML 注释：
- 接口/方法说明
- 参数描述
- 返回值说明
- 使用示例
- 权限要求
- 异常说明

### 10.2 API 参考文档

自动生成 API 参考文档：
- DocFX 集成
- 在线文档网站
- 代码示例库

---

**设计原则**: 简单、一致、安全、高效
