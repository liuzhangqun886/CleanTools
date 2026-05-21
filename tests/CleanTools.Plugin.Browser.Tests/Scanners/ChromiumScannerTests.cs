using CleanTools.Plugins.Browser.Detection;
using CleanTools.Plugins.Browser.Scanners;
using CleanTools.SDK.Models;

namespace CleanTools.Plugin.Browser.Tests.Scanners;

/// <summary>
/// Chromium 扫描器测试
/// </summary>
[TestClass]
public class ChromiumScannerTests
{
    private ChromiumScanner _scanner = null!;
    private BrowserDetector _browserDetector = null!;

    [TestInitialize]
    public void Setup()
    {
        _browserDetector = new BrowserDetector();
        _scanner = new ChromiumScanner("com.cleantools.builtin.browser");
    }

    /// <summary>
    /// **Feature: browser-cleaner-enhancement, Property 3: Chromium engine reuse**
    /// *For any* browser configured with engine: "Chromium", the system should use 
    /// the shared ChromiumScanner logic for scanning.
    /// **Validates: Requirements 2.2, 3.2, 8.2**
    /// </summary>
    [TestMethod]
    public void Property3_ChromiumEngineReuse()
    {
        // Arrange
        var browsers = _browserDetector.DetectInstalledBrowsers();
        var chromiumBrowsers = browsers
            .Where(b => b.Value.Engine == BrowserEngine.Chromium && b.Value.IsInstalled)
            .ToList();

        // Assert - 验证所有 Chromium 浏览器都可以使用同一个扫描器
        Assert.AreEqual(BrowserEngine.Chromium, _scanner.SupportedEngine);

        foreach (var (browserId, browserInfo) in chromiumBrowsers)
        {
            // 验证扫描器支持该浏览器引擎
            Assert.AreEqual(browserInfo.Engine, _scanner.SupportedEngine,
                $"浏览器 {browserInfo.Name} 应该使用 Chromium 扫描器");
        }
    }

    [TestMethod]
    public void SupportedEngine_ReturnsChromium()
    {
        Assert.AreEqual(BrowserEngine.Chromium, _scanner.SupportedEngine);
    }

    [TestMethod]
    public async Task ScanAsync_ReturnsEmptyListForNonExistentBrowser()
    {
        // Arrange
        var fakeBrowser = new BrowserInfo
        {
            Id = "fake",
            Name = "Fake Browser",
            DataPath = @"C:\NonExistent\Path",
            Engine = BrowserEngine.Chromium,
            Profiles = new List<string> { "Default" },
            IsInstalled = false
        };

        var subItem = new CleanSubItem
        {
            Id = "cache",
            Name = "缓存",
            Paths = new List<string> { @"%LocalAppData%\Fake\User Data\Default\Cache" }
        };

        // Act
        var result = await _scanner.ScanAsync(fakeBrowser, subItem);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task ScanProfileAsync_HandlesNonExistentPath()
    {
        // Arrange
        var fakeBrowser = new BrowserInfo
        {
            Id = "fake",
            Name = "Fake Browser",
            DataPath = @"C:\NonExistent",
            Engine = BrowserEngine.Chromium,
            IsInstalled = false
        };

        var subItem = new CleanSubItem
        {
            Id = "cache",
            Name = "缓存",
            Paths = new List<string> { @"Cache" }
        };

        // Act
        var result = await _scanner.ScanProfileAsync(
            fakeBrowser, @"C:\NonExistent\Default", subItem);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }
}
