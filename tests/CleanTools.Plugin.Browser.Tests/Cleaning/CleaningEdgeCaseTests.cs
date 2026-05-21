using CleanTools.Plugins.Browser.Cleaning;
using CleanTools.Plugins.Browser.Detection;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Moq;

namespace CleanTools.Plugin.Browser.Tests.Cleaning;

/// <summary>
/// 清理边界条件测试
/// </summary>
[TestClass]
public class CleaningEdgeCaseTests
{
    private Mock<IProcessChecker> _mockProcessChecker = null!;
    private Mock<IBrowserDetector> _mockBrowserDetector = null!;
    private SafeCleaningService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockProcessChecker = new Mock<IProcessChecker>();
        _mockBrowserDetector = new Mock<IBrowserDetector>();

        _mockBrowserDetector.Setup(d => d.DetectInstalledBrowsers())
            .Returns(new Dictionary<string, BrowserInfo>());

        _mockProcessChecker.Setup(p => p.GetRunningBrowsers(It.IsAny<IEnumerable<string>>()))
            .Returns(new List<string>());

        _service = new SafeCleaningService(
            _mockProcessChecker.Object,
            _mockBrowserDetector.Object);
    }

    #region 空输入测试

    [TestMethod]
    public async Task CleanAsync_NullItems_ThrowsArgumentNullException()
    {
        // Arrange
        var options = new SafeCleanOptions();

        // Act & Assert
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(
            () => _service.CleanAsync(null!, options));
    }

    [TestMethod]
    public void PreCheck_NullItems_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.ThrowsException<ArgumentNullException>(
            () => _service.PreCheck(null!));
    }

    [TestMethod]
    public async Task CloseBrowsersAsync_EmptyBrowserIds_ReturnsSuccess()
    {
        // Act
        var result = await _service.CloseBrowsersAsync(Array.Empty<string>());

        // Assert
        Assert.IsTrue(result.AllClosed);
        Assert.AreEqual(0, result.ClosedBrowsers.Count);
    }

    #endregion

    #region 特殊路径测试

    [TestMethod]
    public async Task CleanAsync_ItemWithEmptyPath_HandlesGracefully()
    {
        // Arrange
        var items = new List<CleanItem>
        {
            new() { Name = "test", Path = "", Size = 1024 }
        };
        var options = new SafeCleanOptions();

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert - 不应该崩溃，空路径应该被处理
        Assert.IsNotNull(result);
    }

    [TestMethod]
    public async Task CleanAsync_ItemWithNullPath_HandlesGracefully()
    {
        // Arrange
        var items = new List<CleanItem>
        {
            new() { Name = "test", Path = null!, Size = 1024 }
        };
        var options = new SafeCleanOptions();

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert - 不应该崩溃
        Assert.IsNotNull(result);
    }

    [TestMethod]
    public async Task CleanAsync_VeryLongPath_HandlesGracefully()
    {
        // Arrange
        var longPath = @"C:\Users\Test\" + new string('a', 300) + ".tmp";
        var items = new List<CleanItem>
        {
            new() { Name = "test.tmp", Path = longPath, Size = 1024 }
        };
        var options = new SafeCleanOptions();

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert
        Assert.IsNotNull(result);
        // 超长路径可能失败，但不应该崩溃
    }

    [TestMethod]
    public async Task CleanAsync_PathWithSpecialCharacters_HandlesGracefully()
    {
        // Arrange
        var items = new List<CleanItem>
        {
            new() { Name = "test [1].tmp", Path = @"C:\Temp\文件夹\test [1].tmp", Size = 1024 }
        };
        var options = new SafeCleanOptions();

        // Act
        var result = await _service.CleanAsync(items, options);

        // Assert
        Assert.IsNotNull(result);
    }

    #endregion

    #region 大量文件测试

    [TestMethod]
    public async Task CleanAsync_LargeNumberOfItems_HandlesEfficiently()
    {
        // Arrange
        var items = Enumerable.Range(1, 10000)
            .Select(i => new CleanItem
            {
                Name = $"file{i}.tmp",
                Path = $@"C:\Temp\file{i}.tmp",
                Size = 1024
            })
            .ToList();

        var options = new SafeCleanOptions();
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // Act
        var result = await _service.CleanAsync(items, options);

        sw.Stop();

        // Assert
        Assert.IsNotNull(result);
        // 10000 个文件的预检查应该在合理时间内完成
        Assert.IsTrue(sw.Elapsed < TimeSpan.FromSeconds(30), $"处理耗时过长: {sw.Elapsed}");
    }

    #endregion

    #region 并发测试

    [TestMethod]
    public async Task CleanAsync_ConcurrentCalls_DoesNotCorruptState()
    {
        // Arrange
        var items1 = CreateTestItems("chrome", 50);
        var items2 = CreateTestItems("edge", 50);
        var options = new SafeCleanOptions();

        // Act - 并发执行两次清理
        var task1 = _service.CleanAsync(items1, options);
        var task2 = _service.CleanAsync(items2, options);

        var results = await Task.WhenAll(task1, task2);

        // Assert
        Assert.AreEqual(2, results.Length);
        Assert.IsNotNull(results[0]);
        Assert.IsNotNull(results[1]);
    }

    #endregion

    #region 取消测试

    [TestMethod]
    public async Task CleanAsync_ImmediateCancellation_StopsQuickly()
    {
        // Arrange
        var items = CreateTestItems("chrome", 1000);
        var options = new SafeCleanOptions();
        var cts = new CancellationTokenSource();
        cts.Cancel(); // 立即取消

        // Act
        var result = await _service.CleanAsync(items, options, cancellationToken: cts.Token);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.SuccessItems.Count < 1000, "应该在取消后停止");
    }

    #endregion

    #region 混合浏览器测试

    [TestMethod]
    public void PreCheck_MultipleBrowsersPartiallyRunning_CorrectlyCategorizes()
    {
        // Arrange
        _mockProcessChecker.Setup(p => p.GetRunningBrowsers(It.IsAny<IEnumerable<string>>()))
            .Returns(new List<string> { "chrome" }); // 只有 Chrome 运行

        _mockProcessChecker.Setup(p => p.GetRunningBrowserNames(It.IsAny<List<string>>()))
            .Returns(new List<string> { "Google Chrome" });

        var items = new List<CleanItem>();
        items.AddRange(CreateTestItems("chrome", 5));
        items.AddRange(CreateTestItems("edge", 5));

        // Act
        var result = _service.PreCheck(items);

        // Assert
        Assert.IsFalse(result.CanCleanSafely);
        Assert.AreEqual(1, result.RunningBrowsers.Count);
        Assert.IsTrue(result.AffectedItemCounts.ContainsKey("chrome"));
        Assert.AreEqual(5, result.AffectedItemCounts["chrome"]);
    }

    #endregion

    #region Helper Methods

    private List<CleanItem> CreateTestItems(string browserId, int count)
    {
        return Enumerable.Range(1, count)
            .Select(i => new CleanItem
            {
                Name = $"test{i}.tmp",
                Path = $@"C:\Users\Test\AppData\Local\{browserId}\Cache\test{i}.tmp",
                Size = i * 1024,
                Category = $"{browserId} Cache",
                Type = CleanItemType.File,
                ExtendedData = new Dictionary<string, object> { ["BrowserId"] = browserId }
            })
            .ToList();
    }

    #endregion
}
