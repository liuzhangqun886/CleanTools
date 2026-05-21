# Everything SDK 集成文档

> 版本: v1.0.0 | 最后更新: 2025-11-26

## 📋 目录

- [概述](#概述)
- [Everything SDK 简介](#everything-sdk-简介)
- [集成架构](#集成架构)
- [API 封装](#api-封装)
- [使用示例](#使用示例)
- [性能优化](#性能优化)
- [错误处理](#错误处理)
- [最佳实践](#最佳实践)

---

## 🎯 概述

CleanTools 使用 Everything SDK 作为核心搜索引擎，提供极速的文件搜索功能。Everything 是 Windows 平台上最快的文件搜索工具，能够在毫秒级时间内搜索整个硬盘。

### 为什么选择 Everything？

- ⚡ **极速搜索** - 毫秒级全盘搜索
- 💾 **低内存占用** - 仅占用几MB内存
- 🔄 **实时更新** - 文件系统变化实时反映
- 🎯 **精确匹配** - 支持正则表达式和高级语法
- 🆓 **免费开源** - MIT 许可证

---

## 📚 Everything SDK 简介

### 版本要求

- **最低版本**: Everything 1.4.1
- **推荐版本**: Everything 1.5.x
- **SDK 版本**: Everything SDK 1.4.1+

### 下载地址

- **Everything 应用**: https://www.voidtools.com/
- **Everything SDK**: https://www.voidtools.com/support/everything/sdk/

### 文件说明

```
Everything64.dll    # 64位 SDK DLL（约 1MB）
Everything-SDK.h    # C/C++ 头文件
```

---

## 🏗️ 集成架构

### 架构层次

```
┌─────────────────────────────────────┐
│         Plugin Layer                │
│  (使用 IEverythingService 接口)     │
└─────────────────────────────────────┘
                 ↓
┌─────────────────────────────────────┐
│      Core.Services.Everything       │
│  - EverythingService                │
│  - QueryBuilder                     │
└─────────────────────────────────────┘
                 ↓
┌─────────────────────────────────────┐
│       EverythingNative              │
│  (P/Invoke 封装)                    │
└─────────────────────────────────────┘
                 ↓
┌─────────────────────────────────────┐
│      Everything64.dll               │
│  (原生 DLL)                         │
└─────────────────────────────────────┘
```

### 关键组件

#### 1. **EverythingNative** (P/Invoke 封装)
- 封装所有原生 API
- 类型安全的枚举和常量
- 辅助方法（如 FILETIME 转换）

#### 2. **EverythingService** (服务实现)
- 实现 `IEverythingService` 接口
- 线程安全的搜索
- 自动初始化和状态检查

#### 3. **QueryBuilder** (查询构建器)
- 流畅的 API
- 类型安全的查询构建
- 支持复杂查询组合

---

## 🔧 API 封装

### 核心 API

```csharp
// 基础搜索
Everything_SetSearchW(string query)
Everything_QueryW(bool wait)
Everything_GetNumResults()

// 结果获取
Everything_GetResultFileNameW(uint index)
Everything_GetResultPathW(uint index)
Everything_GetResultFullPathNameW(uint index, StringBuilder buffer, uint size)
Everything_GetResultSize(uint index, out long size)
Everything_GetResultDateModified(uint index, out long fileTime)
Everything_GetResultDateCreated(uint index, out long fileTime)
Everything_IsFolderResult(uint index)

// 高级功能
Everything_SetRequestFlags(RequestFlags flags)
Everything_SetSort(Sort sortType)
Everything_SetMax(uint max)
Everything_SetOffset(uint offset)

// 状态检查
Everything_IsDBLoaded()
Everything_GetLastError()
Everything_GetMajorVersion()
```

### 请求标志

```csharp
[Flags]
public enum RequestFlags : uint
{
    FileName = 0x00000001,
    Path = 0x00000002,
    FullPathAndFileName = 0x00000004,
    Extension = 0x00000008,
    Size = 0x00000010,
    DateCreated = 0x00000020,
    DateModified = 0x00000040,
    DateAccessed = 0x00000080,
    Attributes = 0x00000100
}
```

### 排序方式

```csharp
public enum Sort : uint
{
    NameAscending = 1,
    NameDescending = 2,
    PathAscending = 3,
    PathDescending = 4,
    SizeAscending = 5,
    SizeDescending = 6,
    DateModifiedAscending = 13,
    DateModifiedDescending = 14
}
```

---

## 💡 使用示例

### 基础搜描

```csharp
// 注入服务
private readonly IEverythingService _everythingService;

// 简单搜索
var results = await _everythingService.SearchAsync("*.tmp");

foreach (var result in results)
{
    Console.WriteLine($"{result.Name} - {result.Size} bytes");
}
```

### 按扩展名搜索

```csharp
// 搜索所有 .log 文件
var logs = await _everythingService.SearchByExtensionAsync("log");
```

### 按路径搜索

```csharp
// 搜索特定目录
var tempFiles = await _everythingService.SearchByPathAsync(@"C:\Windows\Temp");
```

### 按大小搜索

```csharp
// 搜索大于 100MB 的文件
var largeFiles = await _everythingService.SearchBySizeAsync(
    minSize: 100 * 1024 * 1024);
```

### 按日期搜索

```csharp
// 搜索最近 7 天修改的文件
var recentFiles = await _everythingService.SearchByDateAsync(
    from: DateTime.Now.AddDays(-7));
```

### 使用查询构建器

```csharp
// 复杂查询
var results = await _everythingService.CreateQuery()
    .Path(@"C:\Users")
    .Extension("tmp")
    .Size(minSize: 1024 * 1024)  // > 1MB
    .Date(from: DateTime.Now.AddDays(-30))
    .ExecuteAsync();
```

---

## ⚡ 性能优化

### 1. 设置请求标志

只请求需要的字段，减少数据传输：

```csharp
// 只需要文件名和大小
EverythingNative.Everything_SetRequestFlags(
    EverythingNative.RequestFlags.FileName |
    EverythingNative.RequestFlags.Size);
```

### 2. 限制结果数量

```csharp
// 最多返回 1000 个结果
EverythingNative.Everything_SetMax(1000);
```

### 3. 使用偏移量分页

```csharp
// 分页查询
EverythingNative.Everything_SetOffset(0);
EverythingNative.Everything_SetMax(100);
// 第一页...

EverythingNative.Everything_SetOffset(100);
// 第二页...
```

### 4. 线程安全

```csharp
// EverythingService 内部使用锁保证线程安全
lock (_lockObject)
{
    // 搜索操作
}
```

---

## 🛡️ 错误处理

### 错误代码

```csharp
public enum ErrorCode : uint
{
    Ok = 0,
    Memory = 1,              // 内存不足
    Ipc = 2,                 // IPC 通信失败
    RegisterClassEx = 3,     // 注册窗口类失败
    CreateWindow = 4,        // 创建窗口失败
    CreateThread = 5,        // 创建线程失败
    InvalidIndex = 6,        // 无效索引
    InvalidCall = 7          // 无效调用
}
```

### 错误检查

```csharp
if (!EverythingNative.Everything_QueryW(true))
{
    var error = EverythingNative.Everything_GetLastError();
    
    switch (error)
    {
        case ErrorCode.Ipc:
            // Everything 未运行
            break;
        case ErrorCode.Memory:
            // 内存不足
            break;
        default:
            // 其他错误
            break;
    }
}
```

### 状态检查

```csharp
// 检查 Everything 是否运行
if (!_everythingService.IsRunning())
{
    throw new InvalidOperationException("Everything 未运行");
}
```

---

## 📖 最佳实践

### 1. 初始化检查

```csharp
public EverythingService(ILogger<EverythingService> logger)
{
    _logger = logger;
    
    // 构造函数中初始化
    Initialize();
}

private void Initialize()
{
    if (!EverythingNative.Everything_IsDBLoaded())
    {
        _logger.LogWarning("Everything 未运行");
        return;
    }
    
    // 设置默认标志
    EverythingNative.Everything_SetRequestFlags(/* ... */);
}
```

### 2. 异步操作

```csharp
// 使用 Task.Run 避免阻塞
public async Task<IEnumerable<SearchResult>> SearchAsync(string query)
{
    return await Task.Run(() =>
    {
        lock (_lockObject)
        {
            // 同步搜索操作
        }
    });
}
```

### 3. 资源清理

```csharp
// Everything SDK 不需要显式清理
// 但要确保不要过度占用资源
```

### 4. 查询优化

```csharp
// ✅ 好的查询
"*.tmp"                          // 简单明了
"path:C:\\Windows\\Temp *.log"  // 限定范围
"size:>1mb ext:tmp"             // 组合条件

// ❌ 避免的查询
"*.*"                           // 过于宽泛
"C:\\"                          // 返回所有文件
```

### 5. 日志记录

```csharp
_logger.LogDebug("执行 Everything 搜索: {Query}", query);
_logger.LogInformation("找到 {Count} 个结果", resultCount);
_logger.LogError("Everything 查询失败，错误: {Error}", error);
```

---

## 🔗 相关链接

- [Everything 官网](https://www.voidtools.com/)
- [Everything SDK 文档](https://www.voidtools.com/support/everything/sdk/)
- [Everything 搜索语法](https://www.voidtools.com/support/everything/searching/)
- [Everything 许可证](https://www.voidtools.com/License.txt)

---

## 📝 注意事项

### 运行时要求

1. **Everything 必须正在运行**
   - 下载并安装 Everything
   - 启动 Everything 应用
   - 等待数据库索引完成

2. **Everything64.dll 必须存在**
   - 放置在 `libs/` 目录
   - 编译时自动复制到输出目录

3. **权限要求**
   - Everything 需要管理员权限（首次运行）
   - 索引完成后可以普通权限运行

### 已知限制

- 仅支持 NTFS 文件系统的实时更新
- FAT32 等文件系统需要手动刷新
- 网络驱动器索引较慢

---

**最后更新**: 2025-11-26  
**维护者**: CleanTools Team  
**版本**: v1.0.0
