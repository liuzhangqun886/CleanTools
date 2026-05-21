# 插件 API 参考

> 版本: v1.0.0 | 日期: 2025-11-29

## 📚 目录

- [核心接口](#核心接口)
- [基类](#基类)
- [数据模型](#数据模型)
- [枚举类型](#枚举类型)
- [异常类型](#异常类型)
- [工具类](#工具类)

---

## 核心接口

### ICleanerPlugin

所有清理插件必须实现的接口。

```csharp
namespace CleanTools.SDK.Abstractions;

public interface ICleanerPlugin
{
    /// <summary>
    /// 插件唯一标识
    /// </summary>
    string Id { get; }

    /// <summary>
    /// 插件显示名称
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 插件描述
    /// </summary>
    string Description { get; }

    /// <summary>
    /// 插件作者
    /// </summary>
    string Author { get; }

    /// <summary>
    /// 插件版本
    /// </summary>
    string Version { get; }

    /// <summary>
    /// 扫描文件
    /// </summary>
    Task<ScanResult> ScanAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 清理文件
    /// </summary>
    Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
```

### IPluginContext

插件上下文，提供插件运行时的环境信息。

```csharp
namespace CleanTools.SDK.Abstractions;

public interface IPluginContext
{
    /// <summary>
    /// 获取插件配置
    /// </summary>
    IConfiguration Config { get; }

    /// <summary>
    /// 获取日志记录器
    /// </summary>
    ILogger Logger { get; }

    /// <summary>
    /// 检查是否有指定权限
    /// </summary>
    bool HasPermission(string permission);

    /// <summary>
    /// 获取应用数据目录
    /// </summary>
    string GetDataDirectory();

    /// <summary>
    /// 获取插件缓存目录
    /// </summary>
    string GetCacheDirectory();
}
```

### ILogger

日志记录接口。

```csharp
namespace CleanTools.SDK.Abstractions;

public interface ILogger
{
    void LogDebug(string message);
    void LogInformation(string message);
    void LogWarning(string message);
    void LogError(string message);
    void LogError(Exception exception, string message);
}
```

---

## 基类

### BaseCleanerPlugin

所有清理插件的基类，提供通用功能。

```csharp
namespace CleanTools.SDK.Base;

public abstract class BaseCleanerPlugin : ICleanerPlugin
{
    /// <summary>
    /// 构造函数
    /// </summary>
    protected BaseCleanerPlugin(IPluginContext context);

    // 属性
    public string Id { get; protected set; }
    public string Name { get; protected set; }
    public string Description { get; protected set; }
    public string Author { get; protected set; }
    public string Version { get; protected set; }
    public IPluginContext Context { get; }
    public ILogger Logger { get; }

    // 必须实现的方法
    public abstract Task<ScanResult> ScanAsync(
        CancellationToken cancellationToken = default);

    public abstract Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    // 可选的生命周期方法
    public virtual Task OnLoadAsync() => Task.CompletedTask;
    public virtual Task OnUnloadAsync() => Task.CompletedTask;
    public virtual Task OnEnableAsync() => Task.CompletedTask;
    public virtual Task OnDisableAsync() => Task.CompletedTask;

    // 辅助方法
    protected string GetAppDataPath(string appName);
    protected string GetLocalAppDataPath(string appName);
    protected string GetTempPath();
    protected bool IsFileLocked(string filePath);
}
```

---

## 数据模型

### ScanResult

扫描结果模型。

```csharp
namespace CleanTools.SDK.Models;

public class ScanResult
{
    /// <summary>
    /// 扫描到的文件列表
    /// </summary>
    public List<CleanItem> Items { get; set; } = new();

    /// <summary>
    /// 文件总大小（字节）
    /// </summary>
    public long TotalSize { get; set; }

    /// <summary>
    /// 文件总数
    /// </summary>
    public int FileCount => Items.Count;

    /// <summary>
    /// 添加单个文件
    /// </summary>
    public void AddFile(CleanItem item);

    /// <summary>
    /// 添加多个文件
    /// </summary>
    public void AddFiles(IEnumerable<CleanItem> items);

    /// <summary>
    /// 按类别分组
    /// </summary>
    public IGrouping<string, CleanItem>[] GroupByCategory();
}
```

### CleanItem

清理项目模型。

```csharp
namespace CleanTools.SDK.Models;

public class CleanItem
{
    /// <summary>
    /// 文件路径
    /// </summary>
    public string Path { get; set; }

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// 文件类别
    /// </summary>
    public string Category { get; set; }

    /// <summary>
    /// 风险等级
    /// </summary>
    public RiskLevel RiskLevel { get; set; }

    /// <summary>
    /// 最后修改时间
    /// </summary>
    public DateTime ModifiedTime { get; set; }

    /// <summary>
    /// 是否已选中
    /// </summary>
    public bool IsSelected { get; set; }

    /// <summary>
    /// 格式化的大小字符串
    /// </summary>
    public string FormattedSize => FormatBytes(Size);
}
```

### CleanResult

清理结果模型。

```csharp
namespace CleanTools.SDK.Models;

public class CleanResult
{
    /// <summary>
    /// 成功删除的文件数
    /// </summary>
    public int SuccessCount { get; set; }

    /// <summary>
    /// 删除失败的文件数
    /// </summary>
    public int FailureCount { get; set; }

    /// <summary>
    /// 删除的总字节数
    /// </summary>
    public long TotalBytesDeleted { get; set; }

    /// <summary>
    /// 错误列表
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// 是否全部成功
    /// </summary>
    public bool IsSuccessful => FailureCount == 0;

    /// <summary>
    /// 格式化的删除大小
    /// </summary>
    public string FormattedSize => FormatBytes(TotalBytesDeleted);
}
```

### CleanProgress

清理进度模型。

```csharp
namespace CleanTools.SDK.Models;

public class CleanProgress
{
    /// <summary>
    /// 当前处理的文件索引
    /// </summary>
    public int Current { get; set; }

    /// <summary>
    /// 总文件数
    /// </summary>
    public int Total { get; set; }

    /// <summary>
    /// 当前处理的文件路径
    /// </summary>
    public string CurrentFile { get; set; }

    /// <summary>
    /// 已删除的字节数
    /// </summary>
    public long BytesDeleted { get; set; }

    /// <summary>
    /// 进度百分比 (0-100)
    /// </summary>
    public int Percentage => Total > 0 ? (Current * 100) / Total : 0;
}
```

### CleanOptions

清理选项模型。

```csharp
namespace CleanTools.SDK.Models;

public class CleanOptions
{
    /// <summary>
    /// 是否安全删除（覆盖数据）
    /// </summary>
    public bool SecureDelete { get; set; } = false;

    /// <summary>
    /// 是否跳过系统文件
    /// </summary>
    public bool SkipSystemFiles { get; set; } = true;

    /// <summary>
    /// 是否跳过只读文件
    /// </summary>
    public bool SkipReadOnlyFiles { get; set; } = false;

    /// <summary>
    /// 最小文件大小（字节）
    /// </summary>
    public long MinFileSize { get; set; } = 0;

    /// <summary>
    /// 最大文件大小（字节）
    /// </summary>
    public long MaxFileSize { get; set; } = long.MaxValue;
}
```

---

## 枚举类型

### RiskLevel

风险等级枚举。

```csharp
namespace CleanTools.SDK.Enums;

public enum RiskLevel
{
    /// <summary>
    /// 低风险 - 安全删除
    /// </summary>
    Low = 0,

    /// <summary>
    /// 中风险 - 谨慎删除
    /// </summary>
    Medium = 1,

    /// <summary>
    /// 高风险 - 需要确认
    /// </summary>
    High = 2
}
```

### PluginStatus

插件状态枚举。

```csharp
namespace CleanTools.SDK.Enums;

public enum PluginStatus
{
    /// <summary>
    /// 未加载
    /// </summary>
    Unloaded = 0,

    /// <summary>
    /// 已加载
    /// </summary>
    Loaded = 1,

    /// <summary>
    /// 已启用
    /// </summary>
    Enabled = 2,

    /// <summary>
    /// 已禁用
    /// </summary>
    Disabled = 3,

    /// <summary>
    /// 加载失败
    /// </summary>
    Failed = 4
}
```

---

## 异常类型

### PluginException

插件异常基类。

```csharp
namespace CleanTools.SDK.Exceptions;

public class PluginException : Exception
{
    public string PluginId { get; set; }
    public PluginException(string message, string pluginId = null);
    public PluginException(string message, Exception innerException, string pluginId = null);
}
```

### PluginLoadException

插件加载异常。

```csharp
public class PluginLoadException : PluginException
{
    public PluginLoadException(string message, string pluginId = null);
}
```

### PluginExecutionException

插件执行异常。

```csharp
public class PluginExecutionException : PluginException
{
    public PluginExecutionException(string message, string pluginId = null);
}
```

---

## 工具类

### FileHelper

文件操作辅助类。

```csharp
namespace CleanTools.SDK.Helpers;

public static class FileHelper
{
    /// <summary>
    /// 格式化字节大小
    /// </summary>
    public static string FormatBytes(long bytes);

    /// <summary>
    /// 检查文件是否被锁定
    /// </summary>
    public static bool IsFileLocked(string filePath);

    /// <summary>
    /// 安全删除文件
    /// </summary>
    public static bool TryDeleteFile(string filePath, bool secure = false);

    /// <summary>
    /// 获取目录大小
    /// </summary>
    public static long GetDirectorySize(string directoryPath);
}
```

### PathHelper

路径操作辅助类。

```csharp
namespace CleanTools.SDK.Helpers;

public static class PathHelper
{
    /// <summary>
    /// 获取应用数据目录
    /// </summary>
    public static string GetAppDataPath(string appName);

    /// <summary>
    /// 获取本地应用数据目录
    /// </summary>
    public static string GetLocalAppDataPath(string appName);

    /// <summary>
    /// 获取临时目录
    /// </summary>
    public static string GetTempPath();

    /// <summary>
    /// 展开环境变量
    /// </summary>
    public static string ExpandEnvironmentVariables(string path);
}
```

---

## 属性和特性

### CleanerPluginAttribute

插件元数据属性。

```csharp
namespace CleanTools.SDK.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public class CleanerPluginAttribute : Attribute
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Author { get; set; }
    public string Version { get; set; }
    public string Category { get; set; }
}
```

---

**机帅不出BUG！** 💪
