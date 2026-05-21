# API 参考

## 核心接口

### ICleanerPlugin

插件必须实现的主接口。

```csharp
public interface ICleanerPlugin : IAsyncDisposable
{
    // 插件信息
    PluginInfo Info { get; }
    
    // 初始化
    Task InitializeAsync(IPluginContext context);
    
    // 检查是否支持当前环境
    Task<bool> IsSupportedAsync();
    
    // 扫描
    Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
    
    // 清理
    Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);
    
    // 获取清理项定义
    List<CleanItemDefinition> GetCleanItems();
    
    // 获取参数
    PluginParameters GetParameters();
}
```

### IPluginContext

插件上下文，提供服务访问。

```csharp
public interface IPluginContext
{
    // 插件ID
    string PluginId { get; }
    
    // 插件目录
    string PluginDirectory { get; }
    
    // 数据目录
    string DataDirectory { get; }
    
    // 插件清单
    PluginManifest Manifest { get; }
    
    // 宿主服务
    IPluginHost Host { get; }
    
    // 日志
    ILogger Logger { get; }
    
    // 配置
    IPluginConfiguration Configuration { get; }
    
    // 获取服务
    T? GetService<T>() where T : class;
    
    // 释放资源
    void ReleaseResources();
}
```

### IPluginConfiguration

配置管理接口。

```csharp
public interface IPluginConfiguration
{
    // 获取配置值
    T Get<T>(string key, T defaultValue = default!);
    
    // 设置配置值
    void Set<T>(string key, T value);
    
    // 检查键是否存在
    bool Contains(string key);
    
    // 删除键
    void Remove(string key);
    
    // 保存到磁盘
    Task SaveAsync();
    
    // 从磁盘加载
    Task LoadAsync();
    
    // 重置
    Task ResetAsync();
    
    // 获取配置分组
    IPluginConfiguration GetSection(string sectionName);
}
```

## 基类

### BaseCleanerPlugin

推荐继承的基类，提供默认实现。

```csharp
public abstract class BaseCleanerPlugin : ICleanerPlugin
{
    // 插件上下文
    protected IPluginContext? Context { get; private set; }
    
    // 必须实现
    public abstract PluginInfo Info { get; }
    
    public abstract Task<PluginScanResult> ScanAsync(...);
    
    public abstract Task<CleanResult> CleanAsync(...);
    
    // 可选重写
    public virtual Task InitializeAsync(IPluginContext context);
    public virtual Task<bool> IsSupportedAsync();
    public virtual List<CleanItemDefinition> GetCleanItems();
    public virtual PluginParameters GetParameters();
    public virtual ValueTask DisposeAsync();
}
```

## 数据模型

### PluginInfo

```csharp
public class PluginInfo
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public Version Version { get; set; }
    public string Author { get; set; }
    public string Category { get; set; }
    public bool IsEnabled { get; set; }
    public ModuleSource Source { get; set; }
}
```

### CleanItem

```csharp
public class CleanItem
{
    public string Path { get; set; }
    public string Name { get; set; }
    public long Size { get; set; }
    public CleanItemType Type { get; set; }
    public RiskLevel RiskLevel { get; set; }
    public string? Description { get; set; }
    public bool IsSelected { get; set; }
}
```

### ScanOptions / CleanOptions

```csharp
public class ScanOptions
{
    public ScanMode Mode { get; set; }
    public bool IncludeHidden { get; set; }
    public long MinFileSize { get; set; }
}

public class CleanOptions
{
    public bool MoveToRecycleBin { get; set; }
    public bool ContinueOnError { get; set; }
    public bool SkipLockedFiles { get; set; }
}
```

## 枚举

### CleanItemType

```csharp
public enum CleanItemType
{
    File,
    Directory,
    RegistryKey,
    Other
}
```

### RiskLevel

```csharp
public enum RiskLevel
{
    Safe,      // 安全删除
    Low,       // 低风险
    Medium,    // 中等风险
    High       // 高风险
}
```

### ModuleSource

```csharp
public enum ModuleSource
{
    BuiltIn,    // 内置
    Official,   // 官方认证
    Community   // 社区
}
```
