using CleanTools.SDK.Models;

namespace CleanTools.Plugins.Browser.Cleaning;

/// <summary>
/// 安全清理服务接口
/// </summary>
public interface ISafeCleaningService
{
    /// <summary>
    /// 执行安全清理
    /// </summary>
    /// <param name="items">要清理的项目</param>
    /// <param name="options">清理选项</param>
    /// <param name="progress">进度报告</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>清理结果</returns>
    Task<SafeCleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        SafeCleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 预检查 - 检查是否有浏览器正在运行
    /// </summary>
    /// <param name="items">要清理的项目</param>
    /// <returns>预检查结果</returns>
    PreCleanCheckResult PreCheck(IEnumerable<CleanItem> items);

    /// <summary>
    /// 请求关闭相关浏览器
    /// </summary>
    /// <param name="browserIds">浏览器ID列表</param>
    /// <param name="forceKill">是否强制终止</param>
    /// <returns>关闭结果</returns>
    Task<BrowserCloseResult> CloseBrowsersAsync(
        IEnumerable<string> browserIds,
        bool forceKill = false);
}

/// <summary>
/// 安全清理选项
/// </summary>
public class SafeCleanOptions
{
    /// <summary>
    /// 是否移动到回收站（默认 true）
    /// </summary>
    public bool MoveToRecycleBin { get; set; } = true;

    /// <summary>
    /// 清理前是否自动关闭浏览器（默认 false，需要用户确认）
    /// </summary>
    public bool AutoCloseBrowsers { get; set; } = false;

    /// <summary>
    /// 关闭浏览器的超时时间
    /// </summary>
    public TimeSpan BrowserCloseTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// 优雅关闭失败后是否强制终止
    /// </summary>
    public bool ForceKillOnTimeout { get; set; } = false;

    /// <summary>
    /// 最大重试次数
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// 重试间隔
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// 是否跳过被锁定的文件
    /// </summary>
    public bool SkipLockedFiles { get; set; } = true;

    /// <summary>
    /// 遇到错误时是否继续
    /// </summary>
    public bool ContinueOnError { get; set; } = true;

    /// <summary>
    /// 从 SDK CleanOptions 转换
    /// </summary>
    public static SafeCleanOptions FromCleanOptions(CleanOptions options)
    {
        return new SafeCleanOptions
        {
            MoveToRecycleBin = options.MoveToRecycleBin,
            SkipLockedFiles = options.SkipLockedFiles,
            ContinueOnError = options.ContinueOnError
        };
    }
}

/// <summary>
/// 安全清理结果
/// </summary>
public class SafeCleanResult
{
    /// <summary>
    /// 是否成功（无失败项）
    /// </summary>
    public bool Success => FailedItems.Count == 0;

    /// <summary>
    /// 释放的空间（字节）
    /// </summary>
    public long FreedSpace { get; set; }

    /// <summary>
    /// 成功清理的项目
    /// </summary>
    public List<CleanItem> SuccessItems { get; set; } = [];

    /// <summary>
    /// 失败的项目
    /// </summary>
    public List<CleanItem> FailedItems { get; set; } = [];

    /// <summary>
    /// 跳过的项目（如白名单保护）
    /// </summary>
    public List<CleanItem> SkippedItems { get; set; } = [];

    /// <summary>
    /// 失败原因（路径 -> 原因）
    /// </summary>
    public Dictionary<string, string> FailureReasons { get; set; } = [];

    /// <summary>
    /// 是否关闭了浏览器
    /// </summary>
    public bool BrowsersClosed { get; set; }

    /// <summary>
    /// 关闭的浏览器列表
    /// </summary>
    public List<string> ClosedBrowsers { get; set; } = [];

    /// <summary>
    /// 结果消息
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 转换为 SDK CleanResult
    /// </summary>
    public CleanResult ToCleanResult()
    {
        return new CleanResult
        {
            Success = Success,
            FreedSpace = FreedSpace,
            CleanedItems = SuccessItems.Count,
            TotalItems = SuccessItems.Count + FailedItems.Count + SkippedItems.Count,
            SuccessItems = SuccessItems,
            FailedItems = FailedItems,
            FailureReasons = FailureReasons,
            Status = Success ? SDK.Enums.CleanStatus.Completed :
                     SuccessItems.Count > 0 ? SDK.Enums.CleanStatus.Completed :
                     SDK.Enums.CleanStatus.Failed,
            Message = Message
        };
    }
}

/// <summary>
/// 预检查结果
/// </summary>
public class PreCleanCheckResult
{
    /// <summary>
    /// 是否可以安全清理（无运行中的浏览器）
    /// </summary>
    public bool CanCleanSafely => RunningBrowsers.Count == 0;

    /// <summary>
    /// 运行中的浏览器ID列表
    /// </summary>
    public List<string> RunningBrowsers { get; set; } = [];

    /// <summary>
    /// 运行中的浏览器显示名称
    /// </summary>
    public List<string> RunningBrowserNames { get; set; } = [];

    /// <summary>
    /// 受影响的清理项数量（按浏览器分组）
    /// </summary>
    public Dictionary<string, int> AffectedItemCounts { get; set; } = [];

    /// <summary>
    /// 警告消息
    /// </summary>
    public string? WarningMessage { get; set; }
}

/// <summary>
/// 浏览器关闭结果
/// </summary>
public class BrowserCloseResult
{
    /// <summary>
    /// 是否全部关闭成功
    /// </summary>
    public bool AllClosed { get; set; }

    /// <summary>
    /// 成功关闭的浏览器
    /// </summary>
    public List<string> ClosedBrowsers { get; set; } = [];

    /// <summary>
    /// 关闭失败的浏览器
    /// </summary>
    public List<string> FailedBrowsers { get; set; } = [];

    /// <summary>
    /// 是否使用了强制终止
    /// </summary>
    public bool UsedForceKill { get; set; }

    /// <summary>
    /// 错误消息
    /// </summary>
    public string? ErrorMessage { get; set; }
}
