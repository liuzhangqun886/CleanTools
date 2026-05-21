using CleanTools.Plugins.Browser.Detection;
using CleanTools.Plugins.Browser.Scanners;
using CleanTools.SDK.Models;

namespace CleanTools.Plugin.Browser.Tests.Scanners;

/// <summary>
/// Firefox 扫描器测试
/// </summary>
[TestClass]
public class FirefoxScannerTests
{
    private FirefoxScanner _scanner = null!;
    private BrowserDetector _browserDetector = null!;

    [TestInitialize]
    public void Setup()
    {
        _browserDetector = new BrowserDetector();
        _scanner = new FirefoxScanner("com.cleantools.builtin.browser");
    }

    /// <summary>
    /// **Feature: browser-cleaner-enhancement, Property 2: Multi-profile enumeration completeness**
    /// *For any* browser with multiple profile directories, the scanner should enumerate 
    /// and return all profile directories matching the configured pattern.
    /// **Validates: Requirements 1.2, 5.1, 5.2**
    /// </summary>
    [TestMethod]
    public void Property2_MultiProfileEnumerationCompleteness()
    {
        // Arrange
        var browsers = _browserDetector.DetectInstalledBrowsers();
        
        // 检查所有已安装的浏览器
        foreach (var (browserId, browserInfo) in browsers.Where(b => b.Value.IsInstalled))
        {
            // Act - 获取配置文件目录
            var profileDirs = _browserDetector.GetProfileDirectories(browserId);

            // Assert - 验证返回的目录数量与 Profiles 列表一致
            Assert.AreEqual(browserInfo.Profiles.Count, profileDirs.Count,
                $"浏览器 {browserInfo.Name} 的配置文件目录数量应该与 Profiles 列表一致");

            // 验证每个目录都存在
            foreach (var dir in profileDirs)
            {
                Assert.IsTrue(Directory.Exists(dir),
                    $"配置文件目录应该存在: {dir}");
            }
        }
    }

    [TestMethod]
    public void SupportedEngine_ReturnsFirefox()
    {
        Assert.AreEqual(BrowserEngine.Firefox, _scanner.SupportedEngine);
    }

    [TestMethod]
    public async Task ScanAsync_ReturnsEmptyListForNonExistentBrowser()
    {
        // Arrange
        var fakeBrowser = new BrowserInfo
        {
            Id = "firefox",
            Name = "Mozilla Firefox",
            DataPath = @"C:\NonExistent\Firefox\Profiles",
            Engine = BrowserEngine.Firefox,
            Profiles = new List<string> { "test.default" },
            IsInstalled = false
        };

        var subItem = new CleanSubItem
        {
            Id = "firefox_cache",
            Name = "缓存",
            Paths = new List<string> { "cache2" }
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
            Id = "firefox",
            Name = "Mozilla Firefox",
            DataPath = @"C:\NonExistent",
            Engine = BrowserEngine.Firefox,
            IsInstalled = false
        };

        var subItem = new CleanSubItem
        {
            Id = "cache",
            Name = "缓存",
            Paths = new List<string> { "cache2" }
        };

        // Act
        var result = await _scanner.ScanProfileAsync(
            fakeBrowser, @"C:\NonExistent\test.default", subItem);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }
}
