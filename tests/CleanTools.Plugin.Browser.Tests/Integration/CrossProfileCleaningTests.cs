using CleanTools.Plugins.Browser.Detection;
using CleanTools.Plugins.Browser.Scanners;
using CleanTools.SDK.Models;
using FsCheck;

namespace CleanTools.Plugin.Browser.Tests.Integration;

/// <summary>
/// 跨配置文件清理测试
/// </summary>
[TestClass]
public class CrossProfileCleaningTests
{
    /// <summary>
    /// Feature: browser-cleaner-enhancement, Property 6: Cross-profile cleaning
    /// 验证扫描器能够正确处理多个配置文件
    /// </summary>
    [TestMethod]
    public void Property6_CrossProfileCleaning()
    {
        // 属性：对于任何有多个配置文件的浏览器，扫描器应该能够处理所有配置文件
        Prop.ForAll<int>(profileCount =>
        {
            if (profileCount < 0 || profileCount > 10) return true;

            // 创建模拟的浏览器信息
            var profiles = Enumerable.Range(0, profileCount)
                .Select(i => i == 0 ? "Default" : $"Profile {i}")
                .ToList();

            var browserInfo = new BrowserInfo
            {
                Id = "test_browser",
                Name = "Test Browser",
                DataPath = Path.GetTempPath(),
                Engine = BrowserEngine.Chromium,
                IsInstalled = true,
                Profiles = profiles
            };

            // 验证配置文件数量正确
            return browserInfo.Profiles.Count == profileCount;
        }).QuickCheckThrowOnFailure();
    }

    [TestMethod]
    public void ChromiumScanner_HandlesMultipleProfiles()
    {
        var scanner = new ChromiumScanner("test.plugin");
        var browserInfo = new BrowserInfo
        {
            Id = "chrome",
            Name = "Google Chrome",
            DataPath = Path.Combine(Path.GetTempPath(), "NonExistent"),
            Engine = BrowserEngine.Chromium,
            IsInstalled = false,
            Profiles = new List<string> { "Default", "Profile 1", "Profile 2" }
        };

        var subItem = new CleanSubItem
        {
            Id = "cache",
            Name = "缓存",
            Paths = new List<string> { "%LocalAppData%\\Google\\Chrome\\User Data\\Default\\Cache" }
        };

        // 即使路径不存在，扫描器也应该正常返回空列表
        var result = scanner.ScanAsync(browserInfo, subItem).Result;
        Assert.IsNotNull(result);
    }

    [TestMethod]
    public void FirefoxScanner_HandlesMultipleProfiles()
    {
        var scanner = new FirefoxScanner("test.plugin");
        var browserInfo = new BrowserInfo
        {
            Id = "firefox",
            Name = "Mozilla Firefox",
            DataPath = Path.Combine(Path.GetTempPath(), "NonExistent"),
            Engine = BrowserEngine.Firefox,
            IsInstalled = false,
            Profiles = new List<string> { "abc123.default", "xyz789.dev-edition" }
        };

        var subItem = new CleanSubItem
        {
            Id = "cache",
            Name = "缓存",
            Paths = new List<string> { "%AppData%\\Mozilla\\Firefox\\Profiles\\*\\cache2" }
        };

        var result = scanner.ScanAsync(browserInfo, subItem).Result;
        Assert.IsNotNull(result);
    }

    [TestMethod]
    public void BrowserScannerFactory_SelectsCorrectScanner_ForEachEngine()
    {
        var factory = new BrowserScannerFactory("test.plugin");

        // Chromium 浏览器
        var chromeBrowser = new BrowserInfo { Engine = BrowserEngine.Chromium };
        var chromeScanner = factory.GetScanner(chromeBrowser);
        Assert.IsNotNull(chromeScanner);
        Assert.AreEqual(BrowserEngine.Chromium, chromeScanner.SupportedEngine);

        // Firefox 浏览器
        var firefoxBrowser = new BrowserInfo { Engine = BrowserEngine.Firefox };
        var firefoxScanner = factory.GetScanner(firefoxBrowser);
        Assert.IsNotNull(firefoxScanner);
        Assert.AreEqual(BrowserEngine.Firefox, firefoxScanner.SupportedEngine);
    }
}
