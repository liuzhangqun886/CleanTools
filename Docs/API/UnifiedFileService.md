# UnifiedFileService API 文档

## 概述

`UnifiedFileService` 是 CleanTools 的高性能统一文件服务，提供并行扫描、批量删除、权限管理等功能。

## 接口定义

```csharp
public interface IUnifiedFileService : IDisposable
{
    // 流式扫描
    IAsyncEnumerable<ScanBatch> ScanAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions? options = null,
        CancellationToken cancellationToken = default);

    // 带摘要的扫描
    Task<ScanSummary> ScanWithSummaryAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions? options = null,
        IProgress<UnifiedScanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    // 批量删除
    Task<UnifiedDeleteResult> DeleteAsync(
        IEnumerable<FileItem> items,
        UnifiedDeleteOptions? options = null,
        IProgress<UnifiedDeleteProgress>? progress = null,
        CancellationToken cancellationToken = default);

    // 单文件删除
    Task<DeleteItemResult> DeleteSingleAsync(
        string path,
        UnifiedDeleteOptions? options = null,
        CancellationToken cancellationToken = default);

    // 权限检查
    bool RequiresElevation(string path);
    bool IsSafePath(string path);
}
```

## 扫描选项 (UnifiedScanOptions)

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| IncludeSubdirectories | bool | true | 是否递归扫描子目录 |
| MaxDepth | int | -1 | 最大递归深度，-1 表示无限制 |
| FilePatterns | List<string> | ["*"] | 文件匹配模式 |
| ExcludePatterns | List<string> | [] | 排除模式 |
| MinFileSize | long | 0 | 最小文件大小 |
| MaxFileSize | long | long.MaxValue | 最大文件大小 |
| BatchSize | int | 100 | 每批返回的文件数量 |
| MaxDegreeOfParallelism | int | 4 | 最大并行度 |
| SkipSystemDirectories | bool | true | 跳过系统目录 |
| SkipHiddenFiles | bool | false | 跳过隐藏文件 |

## 删除选项 (UnifiedDeleteOptions)

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| MoveToRecycleBin | bool | true | 移动到回收站而非永久删除 |
| UseParallel | bool | true | 使用并行删除 |
| MaxDegreeOfParallelism | int | 4 | 最大并行度 |
| RetryCount | int | 3 | 失败重试次数 |
| RetryDelayMs | int | 100 | 重试延迟（毫秒） |
| ForceDelete | bool | false | 强制删除（忽略只读属性） |
| UseAdminForSystemFiles | bool | true | 系统文件使用管理员权限 |

## 使用示例

### 基本扫描

```csharp
var fileService = serviceProvider.GetRequiredService<IUnifiedFileService>();

// 流式扫描
await foreach (var batch in fileService.ScanAsync(new[] { @"C:\Temp" }))
{
    foreach (var file in batch.Files)
    {
        Console.WriteLine($"{file.Path} - {file.Size} bytes");
    }
}
```

### 带进度的扫描

```csharp
var progress = new Progress<UnifiedScanProgress>(p =>
{
    Console.WriteLine($"已扫描: {p.ScannedFileCount} 文件, {p.ScannedSize} 字节");
});

var summary = await fileService.ScanWithSummaryAsync(
    new[] { @"C:\Temp" },
    new UnifiedScanOptions { IncludeSubdirectories = true },
    progress);

Console.WriteLine($"总计: {summary.TotalFileCount} 文件, {summary.TotalSize} 字节");
```

### 批量删除

```csharp
var items = new List<FileItem>
{
    new FileItem { Path = @"C:\Temp\file1.txt", Size = 1024 },
    new FileItem { Path = @"C:\Temp\file2.txt", Size = 2048 }
};

var progress = new Progress<UnifiedDeleteProgress>(p =>
{
    Console.WriteLine($"进度: {p.ProcessedCount}/{p.TotalCount}");
});

var result = await fileService.DeleteAsync(
    items,
    new UnifiedDeleteOptions { MoveToRecycleBin = true },
    progress);

Console.WriteLine($"成功: {result.SuccessCount}, 失败: {result.FailedCount}");
```

## 在插件中使用

### 通过 BaseCleanerPlugin 辅助方法

```csharp
public class MyPlugin : BaseCleanerPlugin
{
    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var fileItems = items.Select(ToFileItem).ToList();
        
        var deleteResult = await DeleteFilesAsync(
            fileItems,
            new UnifiedDeleteOptions
            {
                MoveToRecycleBin = options.MoveToRecycleBin,
                UseParallel = true
            },
            null,
            cancellationToken);

        // 转换结果...
    }
}
```

## 错误分类 (ErrorCategory)

| 枚举值 | 说明 |
|--------|------|
| None | 无错误 |
| PermissionDenied | 权限不足 |
| FileInUse | 文件被占用 |
| FileNotFound | 文件不存在 |
| PathTooLong | 路径过长 |
| DiskFull | 磁盘已满 |
| NetworkError | 网络错误 |
| Whitelisted | 文件在白名单中 |
| Unknown | 未知错误 |

## 性能特性

- **并行扫描**: 使用 `Parallel.ForEachAsync` 实现多线程扫描
- **流式返回**: 使用 `IAsyncEnumerable` 实现流式结果返回
- **动态批次**: 根据文件数量动态调整删除批次大小
- **权限分离**: 自动分离普通文件和需要提权的文件
- **智能重试**: 针对文件占用错误自动重试

## 注意事项

1. 服务注册为单例，应用退出时会自动释放资源
2. 白名单检查会自动跳过受保护的文件
3. 系统目录删除需要管理员权限
4. 建议使用 `MoveToRecycleBin = true` 以便用户恢复误删文件
