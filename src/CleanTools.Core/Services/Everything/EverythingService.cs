using CleanTools.SDK.Abstractions;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;
using System.Text;

namespace CleanTools.Core.Services.Everything;

/// <summary>
/// Everything 搜索服务实现
/// </summary>
public class EverythingService : IEverythingService
{
    private readonly ILogger<EverythingService> _logger;
    private readonly EverythingChecker _checker;
    private readonly object _lockObject = new();
    private bool _isInitialized;
    private EverythingStatus? _status;

    public EverythingService(
        ILogger<EverythingService> logger,
        EverythingChecker checker)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _checker = checker ?? throw new ArgumentNullException(nameof(checker));
        Initialize();
    }

    /// <summary>
    /// 获取 Everything 状态
    /// </summary>
    public EverythingStatus GetStatus()
    {
        return _status ?? _checker.CheckStatus();
    }

    /// <summary>
    /// 初始化 Everything
    /// </summary>
    private void Initialize()
    {
        lock (_lockObject)
        {
            if (_isInitialized)
            {
                return;
            }

            try
            {
                // 检查 Everything 状态
                _status = _checker.CheckStatus();

                if (!_status.IsReady)
                {
                    _logger.LogWarning(
                        "Everything 未就绪: {Status} - {Action}",
                        _status.GetStatusDescription(),
                        _status.GetSuggestedAction());
                    return;
                }

                // 设置默认请求标志
                EverythingNative.Everything_SetRequestFlags(
                    EverythingNative.RequestFlags.FullPathAndFileName |
                    EverythingNative.RequestFlags.Size |
                    EverythingNative.RequestFlags.DateModified |
                    EverythingNative.RequestFlags.DateCreated);

                _logger.LogInformation(
                    "Everything SDK 初始化成功，版本: {Version}",
                    _status.Version);

                _isInitialized = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Everything SDK 初始化失败");
                _status = new EverythingStatus
                {
                    OverallStatus = EverythingOverallStatus.Error,
                    ErrorMessage = ex.Message
                };
            }
        }
    }

    /// <summary>
    /// 执行搜索
    /// </summary>
    public async Task<IEnumerable<SearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query, nameof(query));

        // 如果未初始化，尝试重新初始化（Everything 可能在启动后才就绪）
        if (!_isInitialized)
        {
            Initialize();
        }

        if (!_isInitialized)
        {
            var status = GetStatus();
            _logger.LogWarning(
                "Everything 未就绪: {Status}。建议操作: {Action}",
                status.GetStatusDescription(),
                status.GetSuggestedAction());

            throw new InvalidOperationException(
                $"Everything 未就绪: {status.GetStatusDescription()}。{status.GetSuggestedAction()}");
        }

        return await Task.Run(() =>
        {
            try
            {
                lock (_lockObject)
                {
                    _logger.LogDebug("执行 Everything 搜索: {Query}", query);

                    // 设置搜索字符串
                    EverythingNative.Everything_SetSearchW(query);

                    // 执行查询
                    if (!EverythingNative.Everything_QueryW(true))
                    {
                        var error = EverythingNative.Everything_GetLastError();
                        _logger.LogError("Everything 查询失败，错误代码: {ErrorCode}", error);
                        return Enumerable.Empty<SearchResult>();
                    }

                    // 获取结果数量
                    var resultCount = EverythingNative.Everything_GetNumResults();
                    _logger.LogDebug("找到 {Count} 个结果", resultCount);

                    if (resultCount == 0)
                    {
                        return Enumerable.Empty<SearchResult>();
                    }

                    // 读取结果
                    var results = new List<SearchResult>();

                    for (uint i = 0; i < resultCount; i++)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            break;
                        }

                        try
                        {
                            var result = GetResultAtIndex(i);
                            if (result != null)
                            {
                                results.Add(result);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "读取搜索结果失败，索引: {Index}", i);
                        }
                    }

                    return results;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Everything 搜索失败: {Query}", query);
                throw;
            }
        }, cancellationToken);
    }

    /// <summary>
    /// 按扩展名搜索
    /// </summary>
    public async Task<IEnumerable<SearchResult>> SearchByExtensionAsync(
        string extension,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extension, nameof(extension));

        var query = $"*.{extension.TrimStart('.')}";
        return await SearchAsync(query, cancellationToken);
    }

    /// <summary>
    /// 按路径搜索
    /// </summary>
    public async Task<IEnumerable<SearchResult>> SearchByPathAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));

        var query = $"path:\"{path}\"";
        return await SearchAsync(query, cancellationToken);
    }

    /// <summary>
    /// 按大小搜索
    /// </summary>
    public async Task<IEnumerable<SearchResult>> SearchBySizeAsync(
        long minSize,
        long? maxSize = null,
        CancellationToken cancellationToken = default)
    {
        var query = maxSize.HasValue
            ? $"size:{minSize}-{maxSize.Value}"
            : $"size:>{minSize}";

        return await SearchAsync(query, cancellationToken);
    }

    /// <summary>
    /// 按日期搜索
    /// </summary>
    public async Task<IEnumerable<SearchResult>> SearchByDateAsync(
        DateTime from,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var toDate = to ?? DateTime.Now;
        var query = $"dm:{from:yyyy-MM-dd}..{toDate:yyyy-MM-dd}";

        return await SearchAsync(query, cancellationToken);
    }

    /// <summary>
    /// 创建查询构建器
    /// </summary>
    public IQueryBuilder CreateQuery()
    {
        return new QueryBuilder(this);
    }

    /// <summary>
    /// 获取指定索引的搜索结果
    /// </summary>
    private SearchResult? GetResultAtIndex(uint index)
    {
        try
        {
            // 获取完整路径
            var pathBuffer = new StringBuilder(260);
            EverythingNative.Everything_GetResultFullPathNameW(index, pathBuffer, 260);
            var fullPath = pathBuffer.ToString();

            if (string.IsNullOrEmpty(fullPath))
            {
                return null;
            }

            // 获取文件名
            var fileNamePtr = EverythingNative.Everything_GetResultFileNameW(index);
            var fileName = Marshal.PtrToStringUni(fileNamePtr) ?? string.Empty;

            // 获取大小
            long size = 0;
            EverythingNative.Everything_GetResultSize(index, out size);

            // 获取修改时间
            long modifiedTime = 0;
            EverythingNative.Everything_GetResultDateModified(index, out modifiedTime);

            // 获取创建时间
            long createdTime = 0;
            EverythingNative.Everything_GetResultDateCreated(index, out createdTime);

            // 检查是否为文件夹
            var isFolder = EverythingNative.Everything_IsFolderResult(index);

            return new SearchResult
            {
                Name = fileName,
                FullPath = fullPath,
                Size = isFolder ? 0 : size,
                IsFolder = isFolder,
                DateModified = EverythingNative.FileTimeToDateTime(modifiedTime),
                DateCreated = EverythingNative.FileTimeToDateTime(createdTime)
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取搜索结果失败，索引: {Index}", index);
            return null;
        }
    }

    /// <summary>
    /// 检查 Everything 是否正在运行
    /// </summary>
    public bool IsRunning()
    {
        try
        {
            return EverythingNative.Everything_IsDBLoaded();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "检查 Everything 运行状态失败");
            return false;
        }
    }
}
