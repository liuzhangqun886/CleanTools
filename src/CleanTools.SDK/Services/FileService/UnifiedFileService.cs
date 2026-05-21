using System.Runtime.CompilerServices;
using CleanTools.SDK.Interfaces;
using CleanTools.SDK.Services.FileService.Internal;
using CleanTools.SDK.Services.FileService.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.SDK.Services.FileService;

/// <summary>
/// 统一文件服务 - 提供高性能的文件扫描、删除、权限检查等功能
/// </summary>
public class UnifiedFileService : IUnifiedFileService
{
    private readonly PermissionChecker _permissionChecker;
    private readonly ParallelScanner _scanner;
    private readonly BatchDeleter _deleter;
    private readonly IAdminDeleteService? _adminService;
    private readonly IWhitelistService? _whitelistService;
    private readonly ILogger<UnifiedFileService>? _logger;
    private readonly CancellationTokenSource _globalCts = new();
    private bool _disposed;

    public UnifiedFileService(
        IAdminDeleteService? adminService = null,
        IWhitelistService? whitelistService = null,
        ILogger<UnifiedFileService>? logger = null)
    {
        _adminService = adminService;
        _whitelistService = whitelistService;
        _logger = logger;

        _permissionChecker = new PermissionChecker(whitelistService, logger);
        _scanner = new ParallelScanner(_permissionChecker, logger);
        _deleter = new BatchDeleter(_permissionChecker, adminService, logger);
    }

    #region 扫描操作

    /// <inheritdoc />
    public IAsyncEnumerable<ScanBatch> ScanAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        options ??= new UnifiedScanOptions();

        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_globalCts.Token, cancellationToken);
        return _scanner.ScanAsync(paths, options, linkedCts.Token);
    }

    /// <inheritdoc />
    public async Task<ScanSummary> ScanWithSummaryAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions? options = null,
        IProgress<UnifiedScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        options ??= new UnifiedScanOptions();

        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_globalCts.Token, cancellationToken);

        try
        {
            return await _scanner.ScanWithSummaryAsync(paths, options, progress, linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            _logger?.LogInformation("Scan operation was cancelled");
            return new ScanSummary
            {
                Success = false,
                Errors = { "Operation was cancelled" }
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during scan operation");
            return new ScanSummary
            {
                Success = false,
                Errors = { ex.Message }
            };
        }
    }

    #endregion

    #region 删除操作

    /// <inheritdoc />
    public async Task<UnifiedDeleteResult> DeleteAsync(
        IEnumerable<FileItem> items,
        UnifiedDeleteOptions? options = null,
        IProgress<UnifiedDeleteProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        options ??= new UnifiedDeleteOptions();

        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_globalCts.Token, cancellationToken);

        try
        {
            return await _deleter.DeleteAsync(items, options, progress, linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            _logger?.LogInformation("Delete operation was cancelled");
            return new UnifiedDeleteResult
            {
                StartTime = DateTime.Now,
                EndTime = DateTime.Now
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during delete operation");
            return new UnifiedDeleteResult
            {
                StartTime = DateTime.Now,
                EndTime = DateTime.Now
            };
        }
    }

    /// <inheritdoc />
    public IAsyncEnumerable<BatchDeleteResult> DeleteBatchAsync(
        IEnumerable<FileItem> items,
        UnifiedDeleteOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        options ??= new UnifiedDeleteOptions();

        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_globalCts.Token, cancellationToken);
        return _deleter.DeleteBatchAsync(items, options, linkedCts.Token);
    }

    /// <inheritdoc />
    public async Task<DeleteItemResult> DeleteSingleAsync(
        string path,
        UnifiedDeleteOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        options ??= new UnifiedDeleteOptions();

        var item = File.Exists(path)
            ? FileItem.FromPath(path)
            : FileItem.FromDirectory(path);

        item.RequiresElevation = _permissionChecker.RequiresElevation(path);
        item.IsWhitelisted = !_permissionChecker.IsSafePath(path);

        return await _deleter.DeleteSingleFileAsync(item, options, cancellationToken);
    }

    #endregion

    #region 权限检查

    /// <inheritdoc />
    public bool RequiresElevation(string path)
    {
        ThrowIfDisposed();
        return _permissionChecker.RequiresElevation(path);
    }

    /// <inheritdoc />
    public bool IsSafePath(string path)
    {
        ThrowIfDisposed();
        return _permissionChecker.IsSafePath(path);
    }

    /// <inheritdoc />
    public Dictionary<string, bool> CheckElevationRequired(IEnumerable<string> paths)
    {
        ThrowIfDisposed();
        return _permissionChecker.CheckElevationRequired(paths);
    }

    #endregion

    #region 文件信息

    /// <inheritdoc />
    public Task<FileMetadata> GetFileMetadataAsync(string path)
    {
        ThrowIfDisposed();

        var metadata = File.Exists(path)
            ? FileMetadata.FromPath(path)
            : FileMetadata.FromDirectory(path);

        metadata.RequiresElevation = _permissionChecker.RequiresElevation(path);
        metadata.IsWhitelisted = !_permissionChecker.IsSafePath(path);
        metadata.DriveType = _permissionChecker.DetectDriveType(path);

        return Task.FromResult(metadata);
    }

    /// <inheritdoc />
    public StorageDriveType DetectDriveType(string path)
    {
        ThrowIfDisposed();
        return _permissionChecker.DetectDriveType(path);
    }

    #endregion

    #region 服务状态

    /// <inheritdoc />
    public async Task<bool> IsAdminServiceAvailableAsync()
    {
        ThrowIfDisposed();

        if (_adminService == null)
            return false;

        try
        {
            return await _adminService.IsAvailableAsync();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Error checking admin service availability");
            return false;
        }
    }

    /// <inheritdoc />
    public void CancelAllOperations()
    {
        ThrowIfDisposed();
        _globalCts.Cancel();
    }

    #endregion

    #region IDisposable

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(UnifiedFileService));
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _globalCts.Cancel();
        _globalCts.Dispose();
        _disposed = true;

        GC.SuppressFinalize(this);
    }

    #endregion
}
