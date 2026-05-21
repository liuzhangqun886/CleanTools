using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Detection;

/// <summary>
/// 进程检测器实现
/// </summary>
public class ProcessChecker : IProcessChecker
{
    private readonly ILogger<ProcessChecker>? _logger;
    private readonly IBrowserDetector _browserDetector;

    /// <summary>
    /// 优雅关闭的默认等待时间
    /// </summary>
    private static readonly TimeSpan DefaultCloseTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// 等待轮询间隔
    /// </summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// 浏览器进程名称映射
    /// </summary>
    private static readonly Dictionary<string, string[]> BrowserProcessNames = new()
    {
        ["chrome"] = ["chrome"],
        ["edge"] = ["msedge"],
        ["firefox"] = ["firefox"],
        ["360chrome"] = ["360Chrome", "360SE"],
        ["qqbrowser"] = ["QQBrowser"],
        // 新增浏览器
        ["opera"] = ["opera"],
        ["operagx"] = ["opera"],
        ["brave"] = ["brave"],
        ["vivaldi"] = ["vivaldi"],
        ["arc"] = ["Arc"],
        ["yandex"] = ["browser"]
    };

    /// <summary>
    /// 浏览器显示名称映射
    /// </summary>
    private static readonly Dictionary<string, string> BrowserDisplayNames = new()
    {
        ["chrome"] = "Google Chrome",
        ["edge"] = "Microsoft Edge",
        ["firefox"] = "Mozilla Firefox",
        ["360chrome"] = "360安全浏览器",
        ["qqbrowser"] = "QQ浏览器",
        // 新增浏览器
        ["opera"] = "Opera",
        ["operagx"] = "Opera GX",
        ["brave"] = "Brave",
        ["vivaldi"] = "Vivaldi",
        ["arc"] = "Arc",
        ["yandex"] = "Yandex Browser"
    };

    public ProcessChecker(IBrowserDetector browserDetector, ILogger<ProcessChecker>? logger = null)
    {
        _browserDetector = browserDetector;
        _logger = logger;
    }

    public List<string> GetRunningBrowsers(IEnumerable<string> browserIds)
    {
        var runningBrowsers = new List<string>();

        foreach (var browserId in browserIds)
        {
            if (IsBrowserRunning(browserId))
            {
                runningBrowsers.Add(browserId);
            }
        }

        return runningBrowsers;
    }

    public bool IsBrowserRunning(string browserId)
    {
        if (!BrowserProcessNames.TryGetValue(browserId, out var processNames))
        {
            // 尝试从 BrowserDetector 获取进程名
            var browsers = _browserDetector.DetectInstalledBrowsers();
            if (browsers.TryGetValue(browserId, out var browserInfo) && 
                !string.IsNullOrEmpty(browserInfo.ProcessName))
            {
                processNames = new[] { browserInfo.ProcessName };
            }
            else
            {
                _logger?.LogWarning("未知的浏览器ID: {BrowserId}", browserId);
                return false;
            }
        }

        try
        {
            foreach (var processName in processNames)
            {
                var processes = Process.GetProcessesByName(processName);
                if (processes.Length > 0)
                {
                    _logger?.LogDebug("检测到浏览器进程: {ProcessName} ({Count}个)", 
                        processName, processes.Length);
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "检测浏览器进程失败: {BrowserId}", browserId);
        }

        return false;
    }

    public List<string> GetRunningBrowserNames(IEnumerable<string> browserIds)
    {
        var runningNames = new List<string>();

        foreach (var browserId in browserIds)
        {
            if (IsBrowserRunning(browserId))
            {
                if (BrowserDisplayNames.TryGetValue(browserId, out var displayName))
                {
                    runningNames.Add(displayName);
                }
                else
                {
                    var browsers = _browserDetector.DetectInstalledBrowsers();
                    if (browsers.TryGetValue(browserId, out var browserInfo))
                    {
                        runningNames.Add(browserInfo.Name);
                    }
                    else
                    {
                        runningNames.Add(browserId);
                    }
                }
            }
        }

        return runningNames;
    }

    public async Task<ProcessCloseResult> RequestCloseAsync(string browserId, TimeSpan timeout)
    {
        var result = new ProcessCloseResult();
        var processNames = GetProcessNames(browserId);

        if (processNames == null || processNames.Length == 0)
        {
            result.Success = true;
            return result;
        }

        var allProcesses = new List<Process>();
        foreach (var processName in processNames)
        {
            try
            {
                allProcesses.AddRange(Process.GetProcessesByName(processName));
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "获取进程列表失败: {ProcessName}", processName);
            }
        }

        if (allProcesses.Count == 0)
        {
            result.Success = true;
            return result;
        }

        _logger?.LogInformation("请求关闭 {BrowserId} 的 {Count} 个进程", browserId, allProcesses.Count);

        // 发送关闭信号（CloseMainWindow）
        foreach (var process in allProcesses)
        {
            try
            {
                if (!process.HasExited && process.MainWindowHandle != IntPtr.Zero)
                {
                    process.CloseMainWindow();
                    result.ClosedCount++;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "发送关闭信号失败: {ProcessId}", process.Id);
            }
        }

        // 等待进程退出
        var exitedSuccessfully = await WaitForExitAsync(browserId, timeout);

        if (exitedSuccessfully)
        {
            result.Success = true;
            result.RemainingCount = 0;
        }
        else
        {
            result.Success = false;
            result.RemainingCount = GetRunningProcessCount(browserId);
            result.ErrorMessage = $"部分进程未在 {timeout.TotalSeconds} 秒内退出";
        }

        // 释放进程对象
        foreach (var process in allProcesses)
        {
            process.Dispose();
        }

        return result;
    }

    public int ForceKillProcesses(string browserId)
    {
        var processNames = GetProcessNames(browserId);
        if (processNames == null || processNames.Length == 0)
            return 0;

        var killedCount = 0;

        foreach (var processName in processNames)
        {
            try
            {
                var processes = Process.GetProcessesByName(processName);
                foreach (var process in processes)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            process.Kill(entireProcessTree: true);
                            killedCount++;
                            _logger?.LogWarning("强制终止进程: {ProcessName} (PID: {ProcessId})", processName, process.Id);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "强制终止进程失败: {ProcessId}", process.Id);
                    }
                    finally
                    {
                        process.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "获取进程列表失败: {ProcessName}", processName);
            }
        }

        return killedCount;
    }

    public async Task<bool> WaitForExitAsync(string browserId, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline && !cancellationToken.IsCancellationRequested)
        {
            if (!IsBrowserRunning(browserId))
            {
                return true;
            }

            await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
        }

        return !IsBrowserRunning(browserId);
    }

    /// <summary>
    /// 获取浏览器的进程名称数组
    /// </summary>
    private string[]? GetProcessNames(string browserId)
    {
        if (BrowserProcessNames.TryGetValue(browserId, out var names))
        {
            return names;
        }

        var browsers = _browserDetector.DetectInstalledBrowsers();
        if (browsers.TryGetValue(browserId, out var browserInfo) &&
            !string.IsNullOrEmpty(browserInfo.ProcessName))
        {
            return [browserInfo.ProcessName];
        }

        _logger?.LogWarning("未知的浏览器ID: {BrowserId}", browserId);
        return null;
    }

    /// <summary>
    /// 获取指定浏览器运行中的进程数量
    /// </summary>
    private int GetRunningProcessCount(string browserId)
    {
        var processNames = GetProcessNames(browserId);
        if (processNames == null)
            return 0;

        var count = 0;
        foreach (var processName in processNames)
        {
            try
            {
                count += Process.GetProcessesByName(processName).Length;
            }
            catch
            {
                // 忽略异常
            }
        }
        return count;
    }
}
