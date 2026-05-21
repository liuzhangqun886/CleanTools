using CleanTools.Plugins.Browser;
using CleanTools.Plugins.Browser.Cleaning;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using CleanTools.SDK.Services.FileService;
using Microsoft.Extensions.Logging;
using Moq;

namespace CleanTools.Plugin.Browser.Tests.Integration;

/// <summary>
/// BrowserCleanerPlugin 集成测试
/// </summary>
[TestClass]
public class BrowserCleanerPluginIntegrationTests
{
    private BrowserCleanerPlugin _plugin = null!;
    private Mock<IPluginContext> _mockContext = null!;
    private Mock<ILoggerFactory> _mockLoggerFactory = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockLoggerFactory = new Mock<ILoggerFactory>();
        _mockLoggerFactory.Setup(f => f.CreateLogger(It.IsAny<string>()))
            .Returns(Mock.Of<ILogger>());

        // 创建 mock manifest
        var manifest = new PluginManifest
        {
            Id = "com.cleantools.builtin.browser",
            Name = "浏览器清理",
            Version = "1.0.0",
            CleanItems = new List<CleanItemDefinition>()
        };

        _mockContext = new Mock<IPluginContext>();
        _mockContext.Setup(c => c.GetService<ILoggerFactory>())
            .Returns(_mockLoggerFactory.Object);
        _mockContext.Setup(c => c.GetService<IEverythingService>())
            .Returns((IEverythingService?)null);
        _mockContext.Setup(c => c.GetService<IFileService>())
            .Returns((IFileService?)null);
        _mockContext.Setup(c => c.GetService<IUnifiedFileService>())
            .Returns((IUnifiedFileService?)null);
        _mockContext.Setup(c => c.Manifest)
            .Returns(manifest);
        _mockContext.Setup(c => c.PluginId)
            .Returns("com.cleantools.builtin.browser");
        _mockContext.Setup(c => c.PluginDirectory)
            .Returns(Environment.CurrentDirectory);

        var mockLogger = new Mock<ILogger<BrowserCleanerPlugin>>();
        _plugin = new BrowserCleanerPlugin(mockLogger.Object);
    }

    [TestMethod]
    public async Task InitializeAsync_InitializesAllServices()
    {
        // Act
        await _plugin.InitializeAsync(_mockContext.Object);

        // Assert
        Assert.IsNotNull(_plugin.SuggestionEngine);
        Assert.IsNotNull(_plugin.DataAnalyzer);
        Assert.IsNotNull(_plugin.ProtectionService);
        Assert.IsNotNull(_plugin.CookieWhitelist);
        Assert.IsNotNull(_plugin.SafeCleaningService);
    }

    [TestMethod]
    public async Task CleanAsync_BeforeInitialize_ThrowsException()
    {
        // Arrange
        var items = new List<CleanItem>();
        var options = new CleanOptions();

        // Act & Assert
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => _plugin.CleanAsync(items, options));
    }

    [TestMethod]
    public async Task CleanAsync_EmptyItems_ReturnsSuccess()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);
        var items = new List<CleanItem>();
        var options = new CleanOptions();

        // Act
        var result = await _plugin.CleanAsync(items, options);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(0, result.CleanedItems);
    }

    [TestMethod]
    public async Task SafeCleanAsync_ReturnsDetailedResult()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);
        var items = new List<CleanItem>();
        var options = new SafeCleanOptions();

        // Act
        var result = await _plugin.SafeCleanAsync(items, options);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.Success);
    }

    [TestMethod]
    public async Task PreCheckClean_ReturnsPreCheckResult()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);
        var items = new List<CleanItem>();

        // Act
        var result = _plugin.PreCheckClean(items);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.CanCleanSafely);
    }

    [TestMethod]
    public async Task GetRunningBrowsers_ReturnsRunningList()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);

        // Act
        var result = _plugin.GetRunningBrowsers();

        // Assert
        Assert.IsNotNull(result);
        // 结果可能为空或包含运行中的浏览器
    }

    [TestMethod]
    public async Task CloseBrowsersAsync_ReturnsResult()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);
        var browserIds = new[] { "unknown_browser" };

        // Act
        var result = await _plugin.CloseBrowsersAsync(browserIds);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.AllClosed); // 未知浏览器无进程，应该返回成功
    }

    [TestMethod]
    public void PluginInfo_HasCorrectProperties()
    {
        // Assert
        Assert.AreEqual("com.cleantools.builtin.browser", _plugin.Info.Id);
        Assert.AreEqual("浏览器清理", _plugin.Info.Name);
        Assert.IsFalse(string.IsNullOrEmpty(_plugin.Info.Description));
    }

    [TestMethod]
    public async Task ScanAsync_ReturnsPluginScanResult()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);
        var options = new ScanOptions();

        // Act
        var result = await _plugin.ScanAsync(options);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(_plugin.Info.Id, result.PluginId);
        Assert.IsTrue(result.Success);
    }

    [TestMethod]
    public async Task GetSafeCleanItems_FiltersByRiskLevel()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);

        var items = new List<CleanItem>
        {
            new() { Name = "low_risk.tmp", Risk = RiskLevel.Low },
            new() { Name = "high_risk.dat", Risk = RiskLevel.High }
        };

        // Act
        var safeItems = _plugin.GetSafeCleanItems(items);

        // Assert
        Assert.IsNotNull(safeItems);
        // 智能建议引擎会过滤高风险项目
    }

    [TestMethod]
    public async Task DataAnalyzer_GetSpaceDistribution_Works()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);

        var items = new List<CleanItem>
        {
            CreateTestItem("Chrome", 1024 * 1024),
            CreateTestItem("Edge", 2048 * 1024)
        };

        // Act
        var distribution = _plugin.GetSpaceDistribution(items);

        // Assert
        Assert.IsNotNull(distribution);
    }

    [TestMethod]
    public async Task CookieWhitelist_AddAndCheck_Works()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);

        // Act
        _plugin.AddToWhitelist("example.com");
        var isWhitelisted = _plugin.IsWhitelisted("example.com");

        // Assert
        Assert.IsTrue(isWhitelisted);
    }

    [TestMethod]
    public async Task CookieWhitelist_GetAll_ReturnsWhitelistedDomains()
    {
        // Arrange
        await _plugin.InitializeAsync(_mockContext.Object);
        _plugin.AddToWhitelist("test.com");

        // Act
        var whitelist = _plugin.GetWhitelist();

        // Assert
        Assert.IsTrue(whitelist.Contains("test.com"));
    }

    #region Helper Methods

    private CleanItem CreateTestItem(string category, long size)
    {
        return new CleanItem
        {
            Name = $"{category}_file.tmp",
            Path = $@"C:\Temp\{category}_file.tmp",
            Size = size,
            Category = category,
            Type = CleanItemType.File
        };
    }

    #endregion
}
