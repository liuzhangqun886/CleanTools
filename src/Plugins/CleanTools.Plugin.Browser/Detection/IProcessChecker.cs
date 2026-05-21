namespace CleanTools.Plugins.Browser.Detection;

/// <summary>
/// 进程检测器接口
/// </summary>
public interface IProcessChecker
{
    /// <summary>
    /// 获取正在运行的浏览器列表
    /// </summary>
    /// <param name="browserIds">要检查的浏览器ID列表</param>
    /// <returns>正在运行的浏览器ID列表</returns>
    List<string> GetRunningBrowsers(IEnumerable<string> browserIds);

    /// <summary>
    /// 检查指定浏览器是否正在运行
    /// </summary>
    /// <param name="browserId">浏览器ID</param>
    /// <returns>是否正在运行</returns>
    bool IsBrowserRunning(string browserId);

    /// <summary>
    /// 获取正在运行的浏览器的显示名称
    /// </summary>
    /// <param name="browserIds">要检查的浏览器ID列表</param>
    /// <returns>正在运行的浏览器名称列表</returns>
    List<string> GetRunningBrowserNames(IEnumerable<string> browserIds);

    /// <summary>
    /// 请求关闭指定浏览器的所有进程（优雅关闭）
    /// </summary>
    /// <param name="browserId">浏览器ID</param>
    /// <param name="timeout">等待进程退出的超时时间</param>
    /// <returns>关闭结果</returns>
    Task<ProcessCloseResult> RequestCloseAsync(string browserId, TimeSpan timeout);

    /// <summary>
    /// 强制终止指定浏览器的所有进程
    /// </summary>
    /// <param name="browserId">浏览器ID</param>
    /// <returns>终止的进程数量</returns>
    int ForceKillProcesses(string browserId);

    /// <summary>
    /// 等待浏览器进程退出
    /// </summary>
    /// <param name="browserId">浏览器ID</param>
    /// <param name="timeout">超时时间</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>是否已退出</returns>
    Task<bool> WaitForExitAsync(string browserId, TimeSpan timeout, CancellationToken cancellationToken = default);
}

/// <summary>
/// 进程关闭结果
/// </summary>
public class ProcessCloseResult
{
    /// <summary>
    /// 是否成功关闭所有进程
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 已关闭的进程数量
    /// </summary>
    public int ClosedCount { get; set; }

    /// <summary>
    /// 仍在运行的进程数量
    /// </summary>
    public int RemainingCount { get; set; }

    /// <summary>
    /// 错误信息（如果有）
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// 是否需要强制终止
    /// </summary>
    public bool RequiresForceKill => !Success && RemainingCount > 0;
}
