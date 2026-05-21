# 插件迁移指南：使用 UnifiedFileService

## 概述

本指南帮助插件开发者将现有插件迁移到使用 `UnifiedFileService`，以获得更好的性能和统一的错误处理。

## 迁移前后对比

### 迁移前（直接使用 File.Delete）

```csharp
public override Task<CleanResult> CleanAsync(
    IEnumerable<CleanItem> items,
    CleanOptions options,
    IProgress<CleanProgress>? progress = null,
    CancellationToken cancellationToken = default)
{
    var itemList = items.ToList();
    var successItems = new List<CleanItem>();
    var failedItems = new List<CleanItem>();
    var failureReasons = new Dictionary<string, string>();
    long freedSpace = 0;

    foreach (var item in itemList)
    {
        try
        {
            if (File.Exists(item.Path))
            {
                File.Delete(item.Path);
                freedSpace += item.Size;
                successItems.Add(item);
            }
        }
        catch (Exception ex)
        {
            failedItems.Add(item);
            failureReasons[item.Path] = ex.Message;
        }
    }

    return Task.FromResult(new CleanResult { ... });
}
```

### 迁移后（使用 UnifiedFileService）

```csharp
public override async Task<CleanResult> CleanAsync(
    IEnumerable<CleanItem> items,
    CleanOptions options,
    IProgress<CleanProgress>? progress = null,
    CancellationToken cancellationToken = default)
{
    EnsureInitialized();

    var itemList = items.ToList();
    var fileItems = itemList.Select(ToFileItem).ToList();

    // 使用 UnifiedFileService 删除
    var deleteProgress = new Progress<UnifiedDeleteProgress>(p =>
    {
        ReportCleanProgress(progress, p.ProcessedCount, p.TotalCount, p.FreedSpace, p.CurrentFile);
    });

    var deleteResult = await DeleteFilesAsync(
        fileItems,
        new UnifiedDeleteOptions
        {
            MoveToRecycleBin = options.MoveToRecycleBin,
            UseParallel = true,
            MaxDegreeOfParallelism = 4
        },
        deleteProgress,
        cancellationToken);

    // 转换结果
    var successItems = new List<CleanItem>();
    var failedItems = new List<CleanItem>();
    var failureReasons = new Dictionary<string, string>();

    foreach (var result in deleteResult.Results)
    {
        var item = itemList.FirstOrDefault(i => i.Path == result.Path);
        if (item == null) continue;

        if (result.Success)
            successItems.Add(item);
        else
        {
            failedItems.Add(item);
            failureReasons[result.Path] = result.ErrorMessage ?? "未知错误";
        }
    }

    return new CleanResult
    {
        Success = failedItems.Count == 0,
        FreedSpace = deleteResult.FreedSpace,
        CleanedItems = successItems.Count,
        TotalItems = itemList.Count,
        SuccessItems = successItems,
        FailedItems = failedItems,
        FailureReasons = failureReasons,
        Status = successItems.Count > 0 ? CleanStatus.Completed : CleanStatus.Failed,
        Message = $"清理完成：成功{successItems.Count}个，失败{failedItems.Count}个"
    };
}
```

## 迁移步骤

### 1. 添加必要的 using

```csharp
using CleanTools.SDK.Services.FileService;
using CleanTools.SDK.Services.FileService.Models;
```

### 2. 将方法改为 async

```csharp
// 之前
public override Task<CleanResult> CleanAsync(...)

// 之后
public override async Task<CleanResult> CleanAsync(...)
```

### 3. 使用 ToFileItem 转换

```csharp
var fileItems = itemList.Select(ToFileItem).ToList();
```

### 4. 调用 DeleteFilesAsync

```csharp
var deleteResult = await DeleteFilesAsync(
    fileItems,
    new UnifiedDeleteOptions
    {
        MoveToRecycleBin = options.MoveToRecycleBin,
        UseParallel = true
    },
    deleteProgress,
    cancellationToken);
```

### 5. 转换结果

遍历 `deleteResult.Results` 并映射回 `CleanItem`。

## BaseCleanerPlugin 提供的辅助方法

| 方法 | 说明 |
|------|------|
| `GetFileService()` | 获取 IUnifiedFileService 实例 |
| `ScanFilesAsync()` | 扫描目录 |
| `DeleteFilesAsync()` | 批量删除文件 |
| `DeleteSingleFileAsync()` | 删除单个文件 |
| `IsPathSafe()` | 检查路径是否安全 |
| `PathRequiresElevation()` | 检查是否需要管理员权限 |
| `ToFileItem()` | CleanItem → FileItem |
| `ToCleanItem()` | FileItem → CleanItem |

## 迁移优势

1. **并行删除**: 自动使用多线程并行删除
2. **权限处理**: 自动检测并使用管理员权限
3. **白名单保护**: 自动跳过白名单中的文件
4. **错误分类**: 结构化的错误信息
5. **重试机制**: 文件占用时自动重试
6. **回收站支持**: 统一的回收站处理

## 常见问题

### Q: 如果 UnifiedFileService 不可用怎么办？

A: `DeleteFilesAsync` 方法内置了回退机制，会自动使用传统的 `File.Delete` 方法。

### Q: 如何处理需要管理员权限的文件？

A: `UnifiedFileService` 会自动检测并分离需要提权的文件，通过 `AdminService` 处理。

### Q: 如何自定义并行度？

A: 通过 `UnifiedDeleteOptions.MaxDegreeOfParallelism` 设置：

```csharp
new UnifiedDeleteOptions
{
    UseParallel = true,
    MaxDegreeOfParallelism = 8  // 默认为 4
}
```

### Q: 如何禁用回收站？

A: 设置 `MoveToRecycleBin = false`：

```csharp
new UnifiedDeleteOptions
{
    MoveToRecycleBin = false  // 永久删除
}
```

## 已迁移的官方插件

- WindowsCleanerPlugin
- CustomDirectoryPlugin
- LargeFilesPlugin
- WpsCleanPlugin
- OfficeCleanPlugin

可参考这些插件的实现作为迁移示例。
