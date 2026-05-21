namespace CleanTools.SDK.Abstractions;

/// <summary>
/// Everything 搜索服务接口
/// </summary>
public interface IEverythingService
{
    /// <summary>
    /// 执行搜索
    /// </summary>
    /// <param name="query">搜索查询</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>搜索结果</returns>
    Task<IEnumerable<SearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 按扩展名搜索
    /// </summary>
    /// <param name="extension">扩展名（不含点）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>搜索结果</returns>
    Task<IEnumerable<SearchResult>> SearchByExtensionAsync(
        string extension,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 按路径搜索
    /// </summary>
    /// <param name="path">路径</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>搜索结果</returns>
    Task<IEnumerable<SearchResult>> SearchByPathAsync(
        string path,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 按大小搜索
    /// </summary>
    /// <param name="minSize">最小大小（字节）</param>
    /// <param name="maxSize">最大大小（字节，null 表示无限制）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>搜索结果</returns>
    Task<IEnumerable<SearchResult>> SearchBySizeAsync(
        long minSize,
        long? maxSize = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 按日期搜索
    /// </summary>
    /// <param name="from">开始日期</param>
    /// <param name="to">结束日期（null 表示当前）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>搜索结果</returns>
    Task<IEnumerable<SearchResult>> SearchByDateAsync(
        DateTime from,
        DateTime? to = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 创建查询构建器
    /// </summary>
    /// <returns>查询构建器</returns>
    IQueryBuilder CreateQuery();

    /// <summary>
    /// 检查 Everything 是否正在运行
    /// </summary>
    /// <returns>是否运行</returns>
    bool IsRunning();
}

/// <summary>
/// 搜索结果
/// </summary>
public class SearchResult
{
    /// <summary>
    /// 文件名
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 完整路径
    /// </summary>
    public string FullPath { get; set; } = string.Empty;

    /// <summary>
    /// 大小（字节）
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// 是否是文件夹
    /// </summary>
    public bool IsFolder { get; set; }

    /// <summary>
    /// 修改日期
    /// </summary>
    public DateTime DateModified { get; set; }

    /// <summary>
    /// 创建日期
    /// </summary>
    public DateTime DateCreated { get; set; }
}

/// <summary>
/// 查询构建器接口
/// </summary>
public interface IQueryBuilder
{
    /// <summary>
    /// 添加路径条件
    /// </summary>
    IQueryBuilder Path(string path);

    /// <summary>
    /// 添加扩展名条件
    /// </summary>
    IQueryBuilder Extension(string extension);

    /// <summary>
    /// 添加大小条件
    /// </summary>
    IQueryBuilder Size(long minSize, long? maxSize = null);

    /// <summary>
    /// 添加日期条件
    /// </summary>
    IQueryBuilder Date(DateTime from, DateTime? to = null);

    /// <summary>
    /// 添加自定义条件
    /// </summary>
    IQueryBuilder Where(string condition);

    /// <summary>
    /// 构建查询字符串
    /// </summary>
    string Build();

    /// <summary>
    /// 执行查询
    /// </summary>
    Task<IEnumerable<SearchResult>> ExecuteAsync(CancellationToken cancellationToken = default);
}
