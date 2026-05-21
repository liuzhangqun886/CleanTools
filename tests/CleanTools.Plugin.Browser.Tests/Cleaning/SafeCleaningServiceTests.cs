using CleanTools.Plugins.Browser.Cleaning;
using CleanTools.Plugins.Browser.Detection;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Moq;

namespace CleanTools.Plugin.Browser.Tests.Cleaning;

/// <summary>
/// 安全清理服务测试
/// </summary>
[TestClass]
public class SafeCleaningServiceTests
{
    private Mock<IProcessChecker> _mockProcessChecker = null!;
    private Mock<IBrowserDetector> _mockBrowserDetector = null!;
    private Mock<IFileService> _mockFileService = null!;
    private SafeCleaningService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockProcessChecker = new Mock<IProcessChecker>();
        _mockBrowserDetector = new Mock<IBrowserDetector>();
        _mockFileService = new Mock<IFileService>();

        // 默认配置
        _mockBrowserDetector.Setup(d => d.DetectInstalledBrowsers())
            .Returns(new Dictionary<string, BrowserInfo>
            {
                ["chrome"] = new BrowserInfo { Id = "chrome", Name = "Google Chrome", IsInstalled = true },
                ["edge"] = new BrowserInfo { Id = "edge", Name = "Microsoft Edge", IsInstalled = true }
            });

        _mockProcessChecker.Setup(p => p.GetRunningBrowsers(It.IsAny<IEnumerable<string>>()))
            .Returns(new List<string>());

        _mockProcessChecker.Setup(p => p.GetRunningBrowserNames(It.IsAny<IEnumerable<string>>()))
            .Returns(new List<string>());

        _mockFileService.Setup(f => f.IsSafePath(It.IsAny<string>()))
            .Returns(true);

        _mockFileService.Setup(f => f.DeleteFileAsync(It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync(true);

        _service = new SafeCleaningService(
            _mockProcessChecker.Object,
            _mockBrowserDetector.Object,
            _mockFileService.Object);
    }

    #region PreCheck Tests

    [TestMethod]
    public void PreCheck_NoBrowserRunning_CanCleanSafely()
    {
        // Arrange
        var items = CreateTestItems("chrome", 5);

        // Act
        var result = _service.PreCheck(items);

        // Assert
        Assert.IsTrue(result.CanCleanSafely);
        Assert.AreEqual(0, result.RunningBrowsers.Count);
        Assert.IsNull(result.WarningMessage);
    }

    [TestMethod]
    public void PreCheck_BrowserRunning_ReturnsWarning()
    {
        // Arrange
        _mockProcessChecker.Setup(p => p.GetRunningBrowsers(It.IsAny<IEnumerable<string>>()))
            .Returns(new List<string> { "chrome" });
        _mockProcessChecker.Setup(p => p.GetRunningBrowserNames(It.IsAny<List<string>>()))
            .Returns(new List<string> { "Google Chrome" });

        var items = CreateTestItems("chrome", 5);

        // Act
        var result = _service.PreCheck(items);

        // Assert
        Assert.IsFalse(result.CanCleanSafely);
        Assert.AreEqual(1, result.RunningBrowsers.Count);
        Assert.IsNotNull(result.WarningMessage);
        Assert.IsTrue(result.WarningMessage.Contains("Google Chrome"));
    }

    [TestMethod]
    public void PreCheck_EmptyItems_ReturnsCanCleanSafely()
    {
        // Arrange
        var items = new List<CleanItem>();

        // Act
        var result = _service.PreCheck(items);

        // Assert
        Assert.IsTrue(result.CanCleanSafely);
    }

    #endregion

    #region CleanAsync Tests

    [TestMethod]
    public async Task CleanAsync_EmptyItems_ReturnsSuccessWithMessage()
    {
        // Arrange
        var items = new List<CleanItem>();
        var options = new SafeCleanOptions();

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual("没有需要清理的项目", result.Message);
    }

    [TestMethod]
    public async Task CleanAsync_AllFilesDeleted_ReturnsSuccess()
    {
        // Arrange
        var items = CreateTestItems("chrome", 3);
        var options = new SafeCleanOptions();

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(3, result.SuccessItems.Count);
        Assert.AreEqual(0, result.FailedItems.Count);
        Assert.AreEqual(items.Sum(i => i.Size), result.FreedSpace);
    }

    [TestMethod]
    public async Task CleanAsync_FileDeleteFails_RecordsFailure()
    {
        // Arrange
        var items = CreateTestItems("chrome", 3);
        var options = new SafeCleanOptions { SkipLockedFiles = false };

        _mockFileService.SetupSequence(f => f.DeleteFileAsync(It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false)  // 第二个文件删除失败
            .ReturnsAsync(true);

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.AreEqual(2, result.SuccessItems.Count);
        Assert.AreEqual(1, result.FailedItems.Count);
    }

    [TestMethod]
    public async Task CleanAsync_PathNotSafe_SkipsItem()
    {
        // Arrange
        var items = CreateTestItems("chrome", 3);
        var options = new SafeCleanOptions();

        _mockFileService.SetupSequence(f => f.IsSafePath(It.IsAny<string>()))
            .Returns(true)
            .Returns(false)  // 第二个文件不安全
            .Returns(true);

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert
        Assert.AreEqual(2, result.SuccessItems.Count);
        Assert.AreEqual(1, result.SkippedItems.Count);
        Assert.IsTrue(result.FailureReasons.ContainsValue("路径被白名单保护"));
    }

    [TestMethod]
    public async Task CleanAsync_BrowserRunning_AutoClose_ClosesAndCleans()
    {
        // Arrange
        _mockProcessChecker.Setup(p => p.GetRunningBrowsers(It.IsAny<IEnumerable<string>>()))
            .Returns(new List<string> { "chrome" });

        _mockProcessChecker.Setup(p => p.RequestCloseAsync("chrome", It.IsAny<TimeSpan>()))
            .ReturnsAsync(new ProcessCloseResult { Success = true, ClosedCount = 1 });

        var items = CreateTestItems("chrome", 3);
        var options = new SafeCleanOptions { AutoCloseBrowsers = true };

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert
        Assert.IsTrue(result.BrowsersClosed);
        CollectionAssert.Contains(result.ClosedBrowsers, "chrome");
        _mockProcessChecker.Verify(p => p.RequestCloseAsync("chrome", It.IsAny<TimeSpan>()), Times.Once);
    }

    [TestMethod]
    public async Task CleanAsync_BrowserRunning_NoAutoClose_SkipsItems()
    {
        // Arrange
        _mockProcessChecker.Setup(p => p.GetRunningBrowsers(It.IsAny<IEnumerable<string>>()))
            .Returns(new List<string> { "chrome" });

        var items = CreateTestItems("chrome", 3);
        var options = new SafeCleanOptions { AutoCloseBrowsers = false };

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert
        Assert.IsFalse(result.BrowsersClosed);
        Assert.AreEqual(3, result.SkippedItems.Count);
        Assert.AreEqual(0, result.SuccessItems.Count);
    }

    [TestMethod]
    public async Task CleanAsync_ReportsProgress()
    {
        // Arrange
        var items = CreateTestItems("chrome", 5);
        var options = new SafeCleanOptions();
        var progressReports = new List<CleanProgress>();
        var progress = new Progress<CleanProgress>(p => progressReports.Add(p));

        // Act
        await _service.CleanAsync(items, options, progress);

        // 等待进度报告
        await Task.Delay(100);

        // Assert
        Assert.IsTrue(progressReports.Count > 0, "应该有进度报告");
    }

    [TestMethod]
    public async Task CleanAsync_SupportsCancellation()
    {
        // Arrange
        var items = CreateTestItems("chrome", 100);
        var options = new SafeCleanOptions();
        var cts = new CancellationTokenSource();

        // 在第一次删除后取消
        var deleteCount = 0;
        _mockFileService.Setup(f => f.DeleteFileAsync(It.IsAny<string>(), It.IsAny<bool>()))
            .Returns(() =>
            {
                if (++deleteCount > 5)
                    cts.Cancel();
                return Task.FromResult(true);
            });

        // Act
        var result = await _service.CleanAsync(items, options, cancellationToken: cts.Token);

        // Assert
        Assert.IsTrue(result.SuccessItems.Count < 100, "取消后应该停止清理");
    }

    #endregion

    #region CloseBrowsersAsync Tests

    [TestMethod]
    public async Task CloseBrowsersAsync_GracefulClose_ReturnsSuccess()
    {
        // Arrange
        _mockProcessChecker.Setup(p => p.RequestCloseAsync(It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .ReturnsAsync(new ProcessCloseResult { Success = true, ClosedCount = 1 });

        // Act
        var result = await _service.CloseBrowsersAsync(new[] { "chrome", "edge" });

        // Assert
        Assert.IsTrue(result.AllClosed);
        Assert.AreEqual(2, result.ClosedBrowsers.Count);
        Assert.IsFalse(result.UsedForceKill);
    }

    [TestMethod]
    public async Task CloseBrowsersAsync_GracefulFails_ForceKillEnabled_UsesForceKill()
    {
        // Arrange
        _mockProcessChecker.Setup(p => p.RequestCloseAsync(It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .ReturnsAsync(new ProcessCloseResult { Success = false, RemainingCount = 1 });

        _mockProcessChecker.Setup(p => p.ForceKillProcesses(It.IsAny<string>()))
            .Returns(1);

        // Act
        var result = await _service.CloseBrowsersAsync(new[] { "chrome" }, forceKill: true);

        // Assert
        Assert.IsTrue(result.AllClosed);
        Assert.IsTrue(result.UsedForceKill);
        _mockProcessChecker.Verify(p => p.ForceKillProcesses("chrome"), Times.Once);
    }

    [TestMethod]
    public async Task CloseBrowsersAsync_GracefulFails_ForceKillDisabled_ReturnsFailed()
    {
        // Arrange
        _mockProcessChecker.Setup(p => p.RequestCloseAsync(It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .ReturnsAsync(new ProcessCloseResult { Success = false, RemainingCount = 1 });

        // Act
        var result = await _service.CloseBrowsersAsync(new[] { "chrome" }, forceKill: false);

        // Assert
        Assert.IsFalse(result.AllClosed);
        Assert.AreEqual(1, result.FailedBrowsers.Count);
        Assert.IsNotNull(result.ErrorMessage);
    }

    #endregion

    #region SafeCleanOptions Tests

    [TestMethod]
    public void SafeCleanOptions_FromCleanOptions_CorrectlyConverts()
    {
        // Arrange
        var cleanOptions = new CleanOptions
        {
            MoveToRecycleBin = false,
            SkipLockedFiles = false,
            ContinueOnError = false
        };

        // Act
        var safeOptions = SafeCleanOptions.FromCleanOptions(cleanOptions);

        // Assert
        Assert.IsFalse(safeOptions.MoveToRecycleBin);
        Assert.IsFalse(safeOptions.SkipLockedFiles);
        Assert.IsFalse(safeOptions.ContinueOnError);
    }

    #endregion

    #region SafeCleanResult Tests

    [TestMethod]
    public void SafeCleanResult_ToCleanResult_CorrectlyConverts()
    {
        // Arrange
        var safeResult = new SafeCleanResult
        {
            FreedSpace = 1024 * 1024,
            SuccessItems = [CreateTestItem("chrome", "test1.tmp", 1024)],
            FailedItems = [CreateTestItem("chrome", "test2.tmp", 2048)],
            SkippedItems = [CreateTestItem("chrome", "test3.tmp", 512)],
            Message = "测试消息"
        };

        // Act
        var cleanResult = safeResult.ToCleanResult();

        // Assert
        Assert.IsFalse(cleanResult.Success); // 有失败项
        Assert.AreEqual(1024 * 1024, cleanResult.FreedSpace);
        Assert.AreEqual(1, cleanResult.CleanedItems);
        Assert.AreEqual(3, cleanResult.TotalItems);
        // 有成功项时状态为 Completed（部分成功）
        Assert.AreEqual(CleanStatus.Completed, cleanResult.Status);
        Assert.AreEqual("测试消息", cleanResult.Message);
    }

    [TestMethod]
    public void SafeCleanResult_ToCleanResult_AllFailed_ReturnsFailed()
    {
        // Arrange
        var safeResult = new SafeCleanResult
        {
            FreedSpace = 0,
            SuccessItems = [],
            FailedItems = [CreateTestItem("chrome", "test.tmp", 1024)],
            Message = "全部失败"
        };

        // Act
        var cleanResult = safeResult.ToCleanResult();

        // Assert
        Assert.IsFalse(cleanResult.Success);
        Assert.AreEqual(CleanStatus.Failed, cleanResult.Status);
    }

    [TestMethod]
    public void SafeCleanResult_Success_WhenNoFailedItems()
    {
        // Arrange
        var result = new SafeCleanResult
        {
            SuccessItems = [CreateTestItem("chrome", "test.tmp", 1024)],
            FailedItems = [],
            SkippedItems = [CreateTestItem("chrome", "skipped.tmp", 512)]
        };

        // Assert
        Assert.IsTrue(result.Success);
    }

    #endregion

    #region Helper Methods

    private List<CleanItem> CreateTestItems(string browserId, int count)
    {
        return Enumerable.Range(1, count)
            .Select(i => CreateTestItem(browserId, $"test{i}.tmp", i * 1024))
            .ToList();
    }

    private CleanItem CreateTestItem(string browserId, string name, long size)
    {
        return new CleanItem
        {
            Name = name,
            Path = $@"C:\Users\Test\AppData\Local\{browserId}\Cache\{name}",
            Size = size,
            Category = $"{browserId} Cache",
            Type = CleanItemType.File,
            ExtendedData = new Dictionary<string, object> { ["BrowserId"] = browserId }
        };
    }

    #endregion
}
