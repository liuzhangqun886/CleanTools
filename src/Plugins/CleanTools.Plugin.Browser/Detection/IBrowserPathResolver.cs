namespace CleanTools.Plugins.Browser.Detection;

/// <summary>
/// 浏览器路径解析器接口
/// 支持从多个来源发现浏览器数据目录
/// </summary>
public interface IBrowserPathResolver
{
    /// <summary>
    /// 解析浏览器的所有可能数据目录
    /// </summary>
    /// <param name="browserId">浏览器ID</param>
    /// <returns>所有找到的数据目录路径</returns>
    List<BrowserDataPath> ResolveDataPaths(string browserId);

    /// <summary>
    /// 获取浏览器的主数据目录（优先级最高的）
    /// </summary>
    string? GetPrimaryDataPath(string browserId);

    /// <summary>
    /// 添加用户自定义路径
    /// </summary>
    void AddCustomPath(string browserId, string path, string? label = null);

    /// <summary>
    /// 移除用户自定义路径
    /// </summary>
    void RemoveCustomPath(string browserId, string path);

    /// <summary>
    /// 获取用户自定义路径列表
    /// </summary>
    List<BrowserDataPath> GetCustomPaths(string browserId);

    /// <summary>
    /// 保存自定义路径配置
    /// </summary>
    Task SaveCustomPathsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 加载自定义路径配置
    /// </summary>
    Task LoadCustomPathsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// 浏览器数据路径信息
/// </summary>
public class BrowserDataPath
{
    /// <summary>
    /// 完整路径
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// 路径来源
    /// </summary>
    public PathSource Source { get; set; }

    /// <summary>
    /// 用户标签（仅用于自定义路径）
    /// </summary>
    public string? Label { get; set; }

    /// <summary>
    /// 是否存在
    /// </summary>
    public bool Exists { get; set; }

    /// <summary>
    /// 优先级（越小越高）
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// 配置文件列表
    /// </summary>
    public List<string> Profiles { get; set; } = new();
}

/// <summary>
/// 路径来源
/// </summary>
public enum PathSource
{
    /// <summary>
    /// 默认路径（环境变量展开）
    /// </summary>
    Default = 0,

    /// <summary>
    /// 从注册表读取
    /// </summary>
    Registry = 1,

    /// <summary>
    /// 从浏览器配置文件读取
    /// </summary>
    BrowserConfig = 2,

    /// <summary>
    /// 用户自定义
    /// </summary>
    Custom = 3,

    /// <summary>
    /// 便携版检测
    /// </summary>
    Portable = 4
}
