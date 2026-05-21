using CleanTools.SDK.Services.FileService.Models;

namespace CleanTools.SDK.Services.FileService;

/// <summary>
/// 统一文件服务接口
/// 提供高性能的文件扫描、删除、权限检查等功能
/// </summary>
public interface IUnifiedFileService : IDisposable
{
    #region 扫描操作

    /// <summary>
    /// 流式扫描目录，返回 IAsyncEnumerable 用于流式处理
    /// </summary>
    /// <param name="paths">要扫描的目录路径列表</param>
    /// <param name="options">扫描选项</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>扫描批次的异步枚举</returns>
    IAsyncEnumerable<ScanBatch> ScanAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 扫描目录并返回完整摘要
    /// </summary>
    /// <param name="paths">要扫描的目录路径列表</param>
    /// <param name="options">扫描选项</param>
    /// <param name="progress">进度报告</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>扫描摘要</returns>
    Task<ScanSummary> ScanWithSummaryAsync(
        IEnumerable<string> paths,
        UnifiedScanOptions? options = null,
        IProgress<UnifiedScanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    #endregion

    #region 删除操作

    /// <summary>
    /// 批量删除文件
    /// </summary>
    /// <param name="items">要删除的文件项列表</param>
    /// <param name="options">删除选项</param>
    /// <param name="progress">进度报告</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>删除结果</returns>
    Task<UnifiedDeleteResult> DeleteAsync(
        IEnumerable<FileItem> items,
        UnifiedDeleteOptions? options = null,
        IProgress<UnifiedDeleteProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 流式批量删除文件，返回每个批次的结果
    /// </summary>
    /// <param name="items">要删除的文件项列表</param>
    /// <param name="options">删除选项</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>批量删除结果的异步枚举</returns>
    IAsyncEnumerable<BatchDeleteResult> DeleteBatchAsync(
        IEnumerable<FileItem> items,
        UnifiedDeleteOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 删除单个文件或目录
    /// </summary>
    /// <param name="path">文件或目录路径</param>
    /// <param name="options">删除选项</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>删除结果</returns>
    Task<DeleteItemResult> DeleteSingleAsync(
        string path,
        UnifiedDeleteOptions? options = null,
        CancellationToken cancellationToken = default);

    #endregion

    #region 权限检查

    /// <summary>
    /// 检查路径是否需要管理员权限
    /// </summary>
    /// <param name="path">文件或目录路径</param>
    /// <returns>是否需要提权</returns>
    bool RequiresElevation(string path);

    /// <summary>
    /// 检查路径是否安全（不在白名单中）
    /// </summary>
    /// <param name="path">文件或目录路径</param>
    /// <returns>是否安全可删除</returns>
    bool IsSafePath(string path);

    /// <summary>
    /// 批量检查路径是否需要管理员权限
    /// </summary>
    /// <param name="paths">路径列表</param>
    /// <returns>路径到是否需要提权的映射</returns>
    Dictionary<string, bool> CheckElevationRequired(IEnumerable<string> paths);

    #endregion

    #region 文件信息

    /// <summary>
    /// 获取文件元数据
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <returns>文件元数据</returns>
    Task<FileMetadata> GetFileMetadataAsync(string path);

    /// <summary>
    /// 检测驱动器类型
    /// </summary>
    /// <param name="path">路径</param>
    /// <returns>驱动器类型</returns>
    StorageDriveType DetectDriveType(string path);

    #endregion

    #region 服务状态

    /// <summary>
    /// 检查管理员服务是否可用
    /// </summary>
    /// <returns>是否可用</returns>
    Task<bool> IsAdminServiceAvailableAsync();

    /// <summary>
    /// 取消所有正在进行的操作
    /// </summary>
    void CancelAllOperations();

    #endregion
}
