# CleanTools 编码规范

> 版本: v1.0.0 | 最后更新: 2025-11-25

## 📋 目录

- [通用规范](#通用规范)
- [C# 编码规范](#c-编码规范)
- [命名规范](#命名规范)
- [代码组织](#代码组织)
- [异常处理](#异常处理)
- [异步编程](#异步编程)
- [LINQ 使用](#linq-使用)
- [注释规范](#注释规范)
- [性能优化](#性能优化)

---

## 🎯 通用规范

### 核心原则

1. **可读性优先** - 代码是写给人看的
2. **简单明了** - 避免过度设计
3. **一致性** - 保持风格统一
4. **可维护性** - 便于后续修改
5. **可测试性** - 易于编写单元测试

### 代码格式化

**使用 EditorConfig 统一格式**

创建 `.editorconfig` 文件：

```ini
root = true

[*]
charset = utf-8
indent_style = space
indent_size = 4
insert_final_newline = true
trim_trailing_whitespace = true

[*.cs]
# 缩进
csharp_indent_case_contents = true
csharp_indent_switch_labels = true

# 换行
csharp_new_line_before_open_brace = all
csharp_new_line_before_else = true
csharp_new_line_before_catch = true
csharp_new_line_before_finally = true

# 空格
csharp_space_after_keywords_in_control_flow_statements = true
csharp_space_between_method_declaration_parameter_list_parentheses = false

# 代码风格
dotnet_sort_system_directives_first = true
csharp_prefer_braces = true:warning
```

---

## 🔧 C# 编码规范

### 1. 文件组织

```csharp
// 1. 文件头注释（可选）
// Copyright (c) CleanTools Team. All rights reserved.

// 2. Using 语句（按字母排序，System 在前）
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CleanTools.Core.Models;
using CleanTools.SDK.Abstractions;

// 3. 命名空间
namespace CleanTools.Core.Services
{
    // 4. 类定义
    /// <summary>
    /// 扫描服务实现
    /// </summary>
    public class ScanService : IScanService
    {
        // 5. 字段（私有字段使用 _ 前缀）
        private readonly IEverythingService _everythingService;
        private readonly ILogger<ScanService> _logger;
        
        // 6. 构造函数
        public ScanService(
            IEverythingService everythingService,
            ILogger<ScanService> logger)
        {
            _everythingService = everythingService ?? throw new ArgumentNullException(nameof(everythingService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
        
        // 7. 属性
        public bool IsScanning { get; private set; }
        
        // 8. 公共方法
        public async Task<ScanResult> ScanAsync(ScanOptions options)
        {
            // 实现
        }
        
        // 9. 私有方法
        private async Task<List<CleanItem>> ScanTempFilesAsync()
        {
            // 实现
        }
    }
}
```

### 2. 类设计规范

#### ✅ 正确示例

```csharp
// 单一职责，职责明确
public class FileCleanService
{
    private readonly IFileService _fileService;
    private readonly ILogger _logger;
    
    public FileCleanService(IFileService fileService, ILogger logger)
    {
        _fileService = fileService;
        _logger = logger;
    }
    
    public async Task<CleanResult> CleanAsync(IEnumerable<string> files)
    {
        var result = new CleanResult();
        
        foreach (var file in files)
        {
            try
            {
                await _fileService.DeleteFileAsync(file);
                result.SuccessCount++;
            }
            catch (Exception ex)
            {
                _logger.Error($"删除文件失败: {file}", ex);
                result.FailedFiles.Add(file);
            }
        }
        
        return result;
    }
}
```

#### ❌ 错误示例

```csharp
// 职责混乱，违反单一职责原则
public class CleanService
{
    public void Scan() { }
    public void Clean() { }
    public void ShowUI() { }
    public void SaveConfig() { }
    public void SendEmail() { }
    public void UpdateDatabase() { }
}
```

### 3. 方法设计规范

#### 方法长度
- **建议**: 不超过 50 行
- **最大**: 不超过 100 行
- **超过则拆分**: 提取为私有方法

#### ✅ 正确示例

```csharp
public async Task<ScanResult> ScanAsync(ScanOptions options)
{
    ValidateOptions(options);
    
    var items = new List<CleanItem>();
    
    if (options.IncludeTempFiles)
        items.AddRange(await ScanTempFilesAsync());
    
    if (options.IncludeBrowserCache)
        items.AddRange(await ScanBrowserCacheAsync());
    
    if (options.IncludeRecycleBin)
        items.AddRange(await ScanRecycleBinAsync());
    
    return new ScanResult { Items = items };
}

private void ValidateOptions(ScanOptions options)
{
    if (options == null)
        throw new ArgumentNullException(nameof(options));
}

private async Task<List<CleanItem>> ScanTempFilesAsync()
{
    // 实现
}
```

#### ❌ 错误示例

```csharp
// 方法过长，逻辑混乱
public async Task<ScanResult> ScanAsync(ScanOptions options)
{
    // 100+ 行代码
    // 包含验证、扫描、过滤、排序、格式化等所有逻辑
}
```

### 4. 参数规范

#### 参数数量
- **建议**: 不超过 3 个
- **超过则**: 使用参数对象

#### ✅ 正确示例

```csharp
// 使用参数对象 - 只包含通用参数（遵循ADR-001: 插件自治原则）
public class ScanOptions
{
    public ScanMode ScanMode { get; set; } = ScanMode.Quick;
    public long MinFileSize { get; set; } = 0;
    public long MaxFileSize { get; set; } = long.MaxValue;
    public int MaxDepth { get; set; } = 10;
    public DateTime? ModifiedAfter { get; set; }
    public List<string> SelectedModuleIds { get; set; } = new();
}

public async Task<PluginScanResult> ScanAsync(ScanOptions options)
{
    // 插件根据 options.ScanMode 自己决定扫描深度
    // 不需要 UI 层告诉插件"扫不扫临时文件"
}
```

> **注意**: 根据 ADR-001 架构决策，`ScanOptions` 不应包含插件特定的开关（如 `IncludeTempFiles`）。插件完全自治，自己决定扫描什么。详见 `Docs/Architecture/ADR-001-PLUGIN-AUTONOMY.md`。

#### ❌ 错误示例

```csharp
// 参数过多
public async Task<ScanResult> ScanAsync(
    bool includeTempFiles,
    bool includeBrowserCache,
    bool includeRecycleBin,
    long minFileSize,
    int maxDepth,
    bool recursive,
    bool followSymlinks)
{
    // 实现
}
```

---

## 📝 命名规范

### 命名风格

| 类型 | 风格 | 示例 |
|------|------|------|
| 命名空间 | PascalCase | `CleanTools.Core.Services` |
| 类 | PascalCase | `ScanService` |
| 接口 | I + PascalCase | `IScanService` |
| 方法 | PascalCase | `ScanAsync()` |
| 属性 | PascalCase | `IsScanning` |
| 公共字段 | PascalCase | `MaxRetryCount` |
| 私有字段 | _camelCase | `_logger` |
| 参数 | camelCase | `scanOptions` |
| 局部变量 | camelCase | `scanResult` |
| 常量 | PascalCase | `DefaultTimeout` |
| 枚举 | PascalCase | `ScanStatus` |
| 枚举值 | PascalCase | `InProgress` |

### 命名建议

#### ✅ 好的命名

```csharp
// 清晰、描述性强
public class WeChatCacheCleanerPlugin { }
public interface IFileService { }
public async Task<ScanResult> ScanAsync() { }
public bool IsValidPath(string path) { }
public int GetFileCount() { }

// 布尔值使用 Is/Has/Can 前缀
public bool IsEnabled { get; set; }
public bool HasPermission { get; set; }
public bool CanDelete { get; set; }

// 集合使用复数
public List<CleanItem> Items { get; set; }
public IEnumerable<Plugin> Plugins { get; set; }
```

#### ❌ 不好的命名

```csharp
// 缩写、不清晰
public class WCCPlugin { }  // 什么是 WCC？
public void Proc() { }      // 什么处理？
public int n;               // n 是什么？
public bool flag;           // 什么标志？

// 匈牙利命名法（已过时）
public string strName;
public int iCount;
```

---

## 🗂️ 代码组织

### 类成员顺序

```csharp
public class ExampleClass
{
    // 1. 常量
    private const int MaxRetryCount = 3;
    
    // 2. 静态字段
    private static readonly ILogger Logger = LogManager.GetLogger();
    
    // 3. 私有字段
    private readonly IService _service;
    private int _count;
    
    // 4. 构造函数
    public ExampleClass(IService service)
    {
        _service = service;
    }
    
    // 5. 属性
    public int Count => _count;
    
    // 6. 公共方法
    public void PublicMethod() { }
    
    // 7. 受保护方法
    protected virtual void ProtectedMethod() { }
    
    // 8. 私有方法
    private void PrivateMethod() { }
    
    // 9. 事件处理器
    private void OnSomethingChanged(object sender, EventArgs e) { }
}
```

### 文件组织

```
CleanTools.Core/
├── Models/              # 数据模型
│   ├── CleanItem.cs
│   └── ScanResult.cs
├── Services/            # 服务实现
│   ├── Interfaces/      # 接口定义
│   │   ├── IScanService.cs
│   │   └── ICleanService.cs
│   └── Implementations/
│       ├── ScanService.cs
│       └── CleanService.cs
├── Utils/               # 工具类
│   ├── FileHelper.cs
│   └── PathHelper.cs
└── Extensions/          # 扩展方法
    └── StringExtensions.cs
```

---

## ⚠️ 异常处理

### 异常处理原则

1. **不要吞掉异常** - 至少记录日志
2. **捕获具体异常** - 避免 `catch (Exception)`
3. **在合适的层级处理** - 不要过早捕获
4. **提供有意义的错误信息**

### ✅ 正确示例

```csharp
public async Task<CleanResult> CleanAsync(string path)
{
    try
    {
        // 验证参数
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("路径不能为空", nameof(path));
        
        if (!_fileService.IsSafePath(path))
            throw new InvalidOperationException($"路径不安全: {path}");
        
        // 执行清理
        await _fileService.DeleteFileAsync(path);
        
        return CleanResult.Success();
    }
    catch (UnauthorizedAccessException ex)
    {
        _logger.Error($"没有权限删除文件: {path}", ex);
        return CleanResult.Failure("权限不足");
    }
    catch (IOException ex)
    {
        _logger.Error($"删除文件时发生 IO 错误: {path}", ex);
        return CleanResult.Failure("文件正在使用中");
    }
    catch (Exception ex)
    {
        _logger.Error($"删除文件时发生未知错误: {path}", ex);
        throw; // 重新抛出未知异常
    }
}
```

### ❌ 错误示例

```csharp
// 吞掉异常
try
{
    await DeleteFileAsync(path);
}
catch { } // 什么都不做

// 捕获过于宽泛
try
{
    await DeleteFileAsync(path);
}
catch (Exception)
{
    return false; // 丢失异常信息
}

// 异常信息不明确
throw new Exception("错误"); // 什么错误？
```

### 自定义异常

```csharp
// 定义业务异常
public class PluginLoadException : Exception
{
    public string PluginId { get; }
    
    public PluginLoadException(string pluginId, string message)
        : base(message)
    {
        PluginId = pluginId;
    }
    
    public PluginLoadException(string pluginId, string message, Exception innerException)
        : base(message, innerException)
    {
        PluginId = pluginId;
    }
}

// 使用
throw new PluginLoadException(
    pluginId,
    $"加载插件失败: {pluginId}",
    innerException
);
```

---

## ⚡ 异步编程

### 异步方法规范

1. **方法名使用 Async 后缀**
2. **返回 Task 或 Task<T>**
3. **使用 async/await**
4. **支持 CancellationToken**
5. **避免 async void**（除了事件处理器）

### ✅ 正确示例

```csharp
// 标准异步方法
public async Task<ScanResult> ScanAsync(
    ScanOptions options,
    CancellationToken cancellationToken = default)
{
    // 参数验证
    ArgumentNullException.ThrowIfNull(options);
    
    // 检查取消
    cancellationToken.ThrowIfCancellationRequested();
    
    // 异步操作
    var results = await _everythingService.SearchAsync("*.tmp", cancellationToken);
    
    // 处理结果
    return new ScanResult { Items = results.ToList() };
}

// 并行异步操作
public async Task<List<ScanResult>> ScanAllPluginsAsync(
    CancellationToken cancellationToken = default)
{
    var tasks = _plugins.Select(p => p.ScanAsync(cancellationToken));
    var results = await Task.WhenAll(tasks);
    return results.ToList();
}

// 使用 ConfigureAwait(false) 避免上下文捕获（库代码）
public async Task<string> ReadFileAsync(string path)
{
    using var reader = new StreamReader(path);
    return await reader.ReadToEndAsync().ConfigureAwait(false);
}
```

### ❌ 错误示例

```csharp
// 不要使用 async void（除了事件处理器）
public async void ScanAsync() // ❌ 错误
{
    await _service.ScanAsync();
}

// 不要阻塞异步方法
public ScanResult Scan()
{
    return ScanAsync().Result; // ❌ 可能死锁
}

// 不要混用同步和异步
public async Task<ScanResult> ScanAsync()
{
    Thread.Sleep(1000); // ❌ 使用 await Task.Delay(1000)
    return await _service.ScanAsync();
}
```

### 进度报告

```csharp
public async Task<ScanResult> ScanAsync(
    IProgress<ScanProgress> progress = null,
    CancellationToken cancellationToken = default)
{
    var totalFiles = 1000;
    var processedFiles = 0;
    
    foreach (var file in files)
    {
        cancellationToken.ThrowIfCancellationRequested();
        
        await ProcessFileAsync(file);
        processedFiles++;
        
        // 报告进度
        progress?.Report(new ScanProgress
        {
            ProcessedFiles = processedFiles,
            TotalFiles = totalFiles,
            Percentage = (int)((double)processedFiles / totalFiles * 100),
            CurrentFile = file
        });
    }
    
    return result;
}
```

---

## 🔍 LINQ 使用

### LINQ 规范

#### ✅ 正确示例

```csharp
// 使用方法链（简单查询）
var largeTempFiles = files
    .Where(f => f.Extension == ".tmp")
    .Where(f => f.Size > 1024 * 1024)
    .OrderByDescending(f => f.Size)
    .Take(10)
    .ToList();

// 使用查询语法（复杂查询）
var result = from file in files
             where file.Extension == ".tmp"
             join meta in metadata on file.Name equals meta.FileName
             orderby file.Size descending
             select new CleanItem
             {
                 Name = file.Name,
                 Size = file.Size,
                 Category = meta.Category
             };

// 延迟执行 - 注意性能
var query = files.Where(f => f.Size > threshold); // 不立即执行
var list = query.ToList(); // 此时才执行

// 使用 Any/All 代替 Count
if (files.Any(f => f.Size > threshold)) { } // ✅ 好
if (files.Count(f => f.Size > threshold) > 0) { } // ❌ 差
```

### 避免常见陷阱

```csharp
// ❌ 错误 - 多次枚举
var items = GetItems(); // IEnumerable
var count = items.Count(); // 第一次枚举
var first = items.First(); // 第二次枚举

// ✅ 正确 - 物化为列表
var items = GetItems().ToList(); // 只枚举一次
var count = items.Count;
var first = items.First();

// ❌ 错误 - 在循环中查询
foreach (var user in users)
{
    var orders = db.Orders.Where(o => o.UserId == user.Id).ToList(); // N+1 问题
}

// ✅ 正确 - 批量查询
var userIds = users.Select(u => u.Id).ToList();
var orders = db.Orders.Where(o => userIds.Contains(o.UserId)).ToList();
```

---

## 💬 注释规范

### XML 文档注释

```csharp
/// <summary>
/// 扫描指定路径下的可清理文件
/// </summary>
/// <param name="path">要扫描的路径，必须是有效的文件系统路径</param>
/// <param name="options">扫描选项，控制扫描行为</param>
/// <param name="progress">进度报告器，用于报告扫描进度</param>
/// <param name="cancellationToken">取消令牌，用于取消扫描操作</param>
/// <returns>
/// 扫描结果，包含所有找到的可清理项。
/// 如果扫描被取消，返回部分结果。
/// </returns>
/// <exception cref="ArgumentNullException">当 <paramref name="path"/> 为 null 时抛出</exception>
/// <exception cref="ArgumentException">当 <paramref name="path"/> 不是有效路径时抛出</exception>
/// <exception cref="UnauthorizedAccessException">当没有访问权限时抛出</exception>
/// <remarks>
/// 此方法会递归扫描子目录，可能需要较长时间。
/// 建议使用 <paramref name="cancellationToken"/> 支持取消操作。
/// </remarks>
/// <example>
/// <code>
/// var options = new ScanOptions { IncludeSubfolders = true };
/// var result = await scanner.ScanAsync(@"C:\Temp", options);
/// Console.WriteLine($"找到 {result.Items.Count} 个可清理项");
/// </code>
/// </example>
public async Task<ScanResult> ScanAsync(
    string path,
    ScanOptions options,
    IProgress<ScanProgress> progress = null,
    CancellationToken cancellationToken = default)
{
    // 实现
}
```

### 代码注释

```csharp
public async Task<CleanResult> CleanAsync(IEnumerable<CleanItem> items)
{
    // 创建备份以支持撤销操作
    var backup = await CreateBackupAsync(items);
    
    try
    {
        // 按大小排序，先删除小文件（失败影响小）
        var sortedItems = items.OrderBy(i => i.Size);
        
        foreach (var item in sortedItems)
        {
            // TODO: 添加重试机制
            await DeleteItemAsync(item);
        }
        
        return CleanResult.Success();
    }
    catch (Exception ex)
    {
        // 恢复备份
        await RestoreBackupAsync(backup);
        throw;
    }
}
```

### 注释原则

1. **代码应该自解释** - 好的命名胜过注释
2. **注释解释"为什么"** - 而不是"是什么"
3. **保持注释更新** - 过时的注释比没有注释更糟
4. **避免无用注释**

```csharp
// ❌ 无用注释
// 设置 count 为 0
int count = 0;

// ✅ 有用注释
// 使用 0 初始化计数器，因为后续会累加
int count = 0;

// ❌ 显而易见
// 获取用户名
var userName = user.Name;

// ✅ 解释业务逻辑
// 使用显示名称，如果为空则使用登录名
var displayName = user.DisplayName ?? user.LoginName;
```

---

## 🚀 性能优化

### 1. 字符串操作

```csharp
// ✅ 使用 StringBuilder 拼接大量字符串
var sb = new StringBuilder();
foreach (var item in items)
{
    sb.AppendLine(item.ToString());
}
var result = sb.ToString();

// ❌ 避免在循环中拼接字符串
string result = "";
foreach (var item in items)
{
    result += item.ToString(); // 每次创建新字符串
}

// ✅ 使用字符串插值
var message = $"找到 {count} 个文件，总大小 {size} MB";

// ❌ 避免过多的字符串拼接
var message = "找到 " + count + " 个文件，总大小 " + size + " MB";
```

### 2. 集合操作

```csharp
// ✅ 预分配容量
var list = new List<CleanItem>(capacity: 1000);

// ✅ 使用合适的集合类型
var uniqueIds = new HashSet<string>(); // O(1) 查找
var orderedItems = new SortedSet<CleanItem>(); // 自动排序

// ❌ 避免不必要的转换
var list = items.ToList().ToArray().ToList(); // 多次转换

// ✅ 使用 Span<T> 处理数组片段（.NET 8）
Span<byte> buffer = stackalloc byte[256];
```

### 3. 避免装箱

```csharp
// ❌ 装箱
int value = 42;
object obj = value; // 装箱

// ✅ 使用泛型避免装箱
public void Process<T>(T value) where T : struct
{
    // 不会装箱
}
```

### 4. 使用对象池

```csharp
// 使用 ArrayPool 重用数组
var pool = ArrayPool<byte>.Shared;
var buffer = pool.Rent(1024);
try
{
    // 使用 buffer
}
finally
{
    pool.Return(buffer);
}
```

---

## ✅ 代码检查清单

在提交代码前，检查：

- [ ] 遵循命名规范
- [ ] 方法长度合理（< 50 行）
- [ ] 参数数量合理（< 4 个）
- [ ] 异常处理完善
- [ ] 异步方法正确使用
- [ ] 添加必要的注释
- [ ] 没有硬编码配置
- [ ] 没有魔法数字
- [ ] 通过代码分析器检查
- [ ] 编写单元测试

---

## 🛠️ 工具推荐

### 代码分析
- **StyleCop** - 代码风格检查
- **SonarLint** - 代码质量分析
- **Roslynator** - Roslyn 分析器

### 代码格式化
- **Visual Studio** - 内置格式化
- **ReSharper** - 强大的重构工具
- **CodeMaid** - 代码清理工具

### 配置示例

```xml
<!-- .editorconfig -->
[*.cs]
# CA1031: Do not catch general exception types
dotnet_diagnostic.CA1031.severity = warning

# IDE0058: Expression value is never used
dotnet_diagnostic.IDE0058.severity = none
```

---

**最后更新**: 2025-11-25  
**维护者**: CleanTools Team  
**版本**: v1.0.0
