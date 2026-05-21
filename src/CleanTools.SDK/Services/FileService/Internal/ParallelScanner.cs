using System.Runtime.CompilerServices;
using System.Threading.Channels;
using CleanTools.SDK.Services.FileService.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.SDK.Services.FileService.Internal;

/// <summary>
/// 并行扫描器 - 多线程并行扫描目录，流式返回结果
/// </summary>
internal class ParallelScanner
{
    private readonly PermissionChecker _permissionChecker;
    private readonly ILogger? _logger;

    public ParallelScanner(PermissionChecker permissionChecker, ILogger? logger = null)
    {
        _permissionChecker = permissionChecker;
        _logger = logger;
    }

    /// <summary>
    /// 流式扫描目录
    /// </summary>
    public async IAsyncEnumerable<ScanBatch> ScanAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var channel = Channel.CreateBounded<ScanBatch>(new BoundedChannelOptions(options.ChannelCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

        var scanTask = Task.Run(async () =>
        {
            try
            {
                await ScanToChannelAsync(paths, options, channel.Writer, cancellationToken);
            }
            finally
            {
                channel.Writer.Complete();
            }
        }, cancellationToken);

        await foreach (var batch in channel.Reader.ReadAllAsync(cancellationToken))
        {
            yield return batch;
        }

        await scanTask;
    }

    /// <summary>
    /// 扫描并返回完整摘要
    /// </summary>
    public async Task<ScanSummary> ScanWithSummaryAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions options,
        IProgress<UnifiedScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var summary = new ScanSummary
        {
            StartTime = DateTime.Now,
            ScannedDirectories = paths.ToList()
        };

        var largestFiles = new SortedSet<FileItem>(
            Comparer<FileItem>.Create((a, b) =>
            {
                var sizeCompare = b.Size.CompareTo(a.Size);
                return sizeCompare != 0 ? sizeCompare : string.Compare(a.Path, b.Path, StringComparison.Ordinal);
            }));

        var progressData = new UnifiedScanProgress();
        var lastProgressReport = DateTime.Now;
        var fileCount = 0;

        await foreach (var batch in ScanAsync(paths, options, cancellationToken))
        {
            foreach (var item in batch.Items)
            {
                fileCount++;

                if (item.IsDirectory)
                {
                    summary.TotalDirectoryCount++;
                }
                else
                {
                    summary.TotalFileCount++;
                    summary.TotalSize += item.Size;

                    // 按分类统计
                    if (!string.IsNullOrEmpty(item.Category))
                    {
                        if (!summary.SizeByCategory.ContainsKey(item.Category))
                        {
                            summary.SizeByCategory[item.Category] = 0;
                            summary.CountByCategory[item.Category] = 0;
                        }
                        summary.SizeByCategory[item.Category] += item.Size;
                        summary.CountByCategory[item.Category]++;
                    }

                    // 维护最大文件列表
                    if (!options.SummaryMode || largestFiles.Count < options.TopLargestFilesCount)
                    {
                        largestFiles.Add(item);
                        if (largestFiles.Count > options.TopLargestFilesCount)
                        {
                            largestFiles.Remove(largestFiles.Max!);
                        }
                    }
                    else if (item.Size > largestFiles.Max!.Size)
                    {
                        largestFiles.Remove(largestFiles.Max!);
                        largestFiles.Add(item);
                    }

                    if (item.RequiresElevation)
                        summary.ElevationRequiredCount++;

                    if (item.IsWhitelisted)
                        summary.WhitelistedCount++;
                }

                // 报告进度
                if (progress != null && fileCount % options.ProgressReportInterval == 0)
                {
                    var now = DateTime.Now;
                    var elapsed = (now - summary.StartTime).TotalSeconds;

                    progressData.ScannedFileCount = summary.TotalFileCount;
                    progressData.ScannedDirectoryCount = summary.TotalDirectoryCount;
                    progressData.ScannedSize = summary.TotalSize;
                    progressData.CurrentDirectory = batch.CurrentDirectory;
                    progressData.FilesPerSecond = elapsed > 0 ? fileCount / elapsed : 0;

                    progress.Report(progressData);
                    lastProgressReport = now;
                }
            }
        }

        summary.EndTime = DateTime.Now;
        summary.LargestFiles = largestFiles.ToList();
        summary.Success = true;

        return summary;
    }

    /// <summary>
    /// 批次编号计数器（线程安全）
    /// </summary>
    private int _batchNumber;

    /// <summary>
    /// 扫描到 Channel
    /// </summary>
    private async Task ScanToChannelAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions options,
        ChannelWriter<ScanBatch> writer,
        CancellationToken cancellationToken)
    {
        _batchNumber = 0;
        var pathList = paths.ToList();

        await Parallel.ForEachAsync(
            pathList,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = options.MaxParallelism,
                CancellationToken = cancellationToken
            },
            async (path, ct) =>
            {
                await ScanDirectoryAsync(path, options, writer, 0, ct);
            });
    }

    /// <summary>
    /// 扫描单个目录
    /// </summary>
    private async Task ScanDirectoryAsync(
        string path,
        UnifiedScanOptions options,
        ChannelWriter<ScanBatch> writer,
        int currentDepth,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return;

        if (currentDepth > options.MaxDepth)
            return;

        if (!Directory.Exists(path))
        {
            _logger?.LogDebug("Directory does not exist: {Path}", path);
            return;
        }

        // 检查是否是系统 Junction
        if (options.SkipSystemJunctions && _permissionChecker.IsSystemJunction(path))
        {
            _logger?.LogDebug("Skipping system junction: {Path}", path);
            return;
        }

        // 检查是否是 Reparse Point
        if (_permissionChecker.IsReparsePoint(path))
        {
            _logger?.LogDebug("Skipping reparse point: {Path}", path);
            return;
        }

        var batch = new ScanBatch
        {
            CurrentDirectory = path,
            BatchNumber = Interlocked.Increment(ref _batchNumber)
        };

        try
        {
            // 枚举文件
            var enumOptions = new EnumerationOptions
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = false,
                AttributesToSkip = FileAttributes.System
            };

            foreach (var file in Directory.EnumerateFiles(path, "*", enumOptions))
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                try
                {
                    var fileInfo = new FileInfo(file);

                    // 应用文件大小过滤
                    if (fileInfo.Length < options.MinFileSize || fileInfo.Length > options.MaxFileSize)
                        continue;

                    // 应用文件模式过滤
                    if (options.FilePatterns != null && options.FilePatterns.Length > 0)
                    {
                        var matched = false;
                        foreach (var pattern in options.FilePatterns)
                        {
                            if (MatchPattern(fileInfo.Name, pattern))
                            {
                                matched = true;
                                break;
                            }
                        }
                        if (!matched) continue;
                    }

                    var item = new FileItem
                    {
                        Path = file,
                        Name = fileInfo.Name,
                        Size = fileInfo.Length,
                        IsDirectory = false,
                        LastModified = fileInfo.LastWriteTime,
                        CreatedTime = fileInfo.CreationTime,
                        Extension = fileInfo.Extension,
                        RequiresElevation = _permissionChecker.RequiresElevation(file),
                        IsWhitelisted = !_permissionChecker.IsSafePath(file)
                    };

                    batch.Items.Add(item);
                    batch.TotalSizeInBatch += item.Size;

                    // 达到批次大小时写入 Channel
                    if (batch.Items.Count >= options.BatchSize)
                    {
                        await writer.WriteAsync(batch, cancellationToken);
                        batch = new ScanBatch
                        {
                            CurrentDirectory = path,
                            BatchNumber = Interlocked.Increment(ref _batchNumber)
                        };
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogDebug(ex, "Error processing file: {File}", file);
                }
            }

            // 写入剩余的批次
            if (batch.Items.Count > 0)
            {
                await writer.WriteAsync(batch, cancellationToken);
            }

            // 递归扫描子目录
            if (options.IncludeSubdirectories)
            {
                foreach (var subDir in Directory.EnumerateDirectories(path, "*", enumOptions))
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    await ScanDirectoryAsync(subDir, options, writer, currentDepth + 1, cancellationToken);
                }
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger?.LogDebug(ex, "Access denied to directory: {Path}", path);
        }
        catch (DirectoryNotFoundException ex)
        {
            _logger?.LogDebug(ex, "Directory not found: {Path}", path);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Error scanning directory: {Path}", path);
        }
    }

    /// <summary>
    /// 简单的通配符匹配
    /// </summary>
    private static bool MatchPattern(string fileName, string pattern)
    {
        if (string.IsNullOrEmpty(pattern))
            return true;

        // 简单实现：支持 * 和 ? 通配符
        var regexPattern = "^" + System.Text.RegularExpressions.Regex.Escape(pattern)
            .Replace("\\*", ".*")
            .Replace("\\?", ".") + "$";

        return System.Text.RegularExpressions.Regex.IsMatch(
            fileName, regexPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
}
