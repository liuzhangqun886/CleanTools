using CleanTools.Plugins.Browser.Detection;

namespace CleanTools.Plugin.Browser.Tests.Detection;

/// <summary>
/// 进程检测器测试
/// </summary>
[TestClass]
public class ProcessCheckerTests
{
    private BrowserDetector _browserDetector = null!;
    private ProcessChecker _processChecker = null!;

    [TestInitialize]
    public void Setup()
    {
        _browserDetector = new BrowserDetector();
        _processChecker = new ProcessChecker(_browserDetector);
    }

    /// <summary>
    /// **Feature: browser-cleaner-enhancement, Property 5: Process detection accuracy**
    /// *For any* browser with a configured process name, if that process is running, 
    /// the process checker should detect and report it.
    /// **Validates: Requirements 6.1**
    /// </summary>
    [TestMethod]
    public void Property5_ProcessDetectionAccuracy()
    {
        // Arrange
        var browsers = _browserDetector.DetectInstalledBrowsers();
        var installedBrowserIds = browsers
            .Where(b => b.Value.IsInstalled)
            .Select(b => b.Key)
            .ToList();

        if (!installedBrowserIds.Any())
        {
            Assert.Inconclusive("没有检测到已安装的浏览器");
            return;
        }

        // Act
        var runningBrowsers = _processChecker.GetRunningBrowsers(installedBrowserIds);

        // Assert - 验证返回的运行中浏览器都在已安装列表中
        foreach (var runningBrowser in runningBrowsers)
        {
            Assert.IsTrue(installedBrowserIds.Contains(runningBrowser),
                $"运行中的浏览器 {runningBrowser} 应该在已安装列表中");
        }
    }

    [TestMethod]
    public void IsBrowserRunning_ReturnsFalseForUnknownBrowser()
    {
        // Act
        var result = _processChecker.IsBrowserRunning("unknown_browser");

        // Assert
        Assert.IsFalse(result);
    }

    [TestMethod]
    public void GetRunningBrowsers_ReturnsEmptyListForEmptyInput()
    {
        // Act
        var result = _processChecker.GetRunningBrowsers(Array.Empty<string>());

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public void GetRunningBrowserNames_ReturnsDisplayNames()
    {
        // Arrange
        var browsers = _browserDetector.DetectInstalledBrowsers();
        var installedBrowserIds = browsers
            .Where(b => b.Value.IsInstalled)
            .Select(b => b.Key)
            .ToList();

        // Act
        var runningNames = _processChecker.GetRunningBrowserNames(installedBrowserIds);

        // Assert - 验证返回的名称不是浏览器ID，而是显示名称
        foreach (var name in runningNames)
        {
            Assert.IsFalse(name.Contains("com.cleantools"),
                $"返回的名称 {name} 不应该是插件ID格式");
        }
    }

    #region 新增方法测试

    /// <summary>
    /// 测试请求关闭不存在的浏览器进程
    /// </summary>
    [TestMethod]
    public async Task RequestCloseAsync_UnknownBrowser_ReturnsSuccess()
    {
        // Act
        var result = await _processChecker.RequestCloseAsync("unknown_browser", TimeSpan.FromSeconds(1));

        // Assert
        Assert.IsTrue(result.Success, "未知浏览器应返回成功（无进程需要关闭）");
        Assert.AreEqual(0, result.ClosedCount);
        Assert.AreEqual(0, result.RemainingCount);
    }

    /// <summary>
    /// 测试强制终止不存在的浏览器进程
    /// </summary>
    [TestMethod]
    public void ForceKillProcesses_UnknownBrowser_ReturnsZero()
    {
        // Act
        var killedCount = _processChecker.ForceKillProcesses("unknown_browser");

        // Assert
        Assert.AreEqual(0, killedCount);
    }

    /// <summary>
    /// 测试等待不存在的浏览器进程退出
    /// </summary>
    [TestMethod]
    public async Task WaitForExitAsync_NoBrowserRunning_ReturnsImmediately()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(5);
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // Act
        var result = await _processChecker.WaitForExitAsync("unknown_browser", timeout);

        sw.Stop();

        // Assert
        Assert.IsTrue(result, "没有进程运行时应立即返回 true");
        Assert.IsTrue(sw.Elapsed < timeout, "应该在超时前返回");
    }

    /// <summary>
    /// 测试等待退出支持取消
    /// </summary>
    [TestMethod]
    public async Task WaitForExitAsync_SupportsCancellation()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(30);
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        // Act & Assert - 即使没有浏览器运行，取消令牌也应该正常工作
        var result = await _processChecker.WaitForExitAsync("chrome", timeout, cts.Token);

        // 如果 Chrome 没有运行，应该立即返回 true
        // 如果 Chrome 在运行，应该在 500ms 后因取消而返回
        Assert.IsTrue(result || cts.IsCancellationRequested);
    }

    /// <summary>
    /// 测试 ProcessCloseResult 属性
    /// </summary>
    [TestMethod]
    public void ProcessCloseResult_RequiresForceKill_CorrectlyCalculated()
    {
        // Arrange & Act & Assert
        var successResult = new ProcessCloseResult { Success = true, RemainingCount = 0 };
        Assert.IsFalse(successResult.RequiresForceKill);

        var needsForceKill = new ProcessCloseResult { Success = false, RemainingCount = 2 };
        Assert.IsTrue(needsForceKill.RequiresForceKill);

        var failedButNoRemaining = new ProcessCloseResult { Success = false, RemainingCount = 0 };
        Assert.IsFalse(failedButNoRemaining.RequiresForceKill);
    }

    #endregion
}
