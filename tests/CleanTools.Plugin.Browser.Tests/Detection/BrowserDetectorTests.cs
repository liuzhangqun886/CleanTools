using CleanTools.Plugins.Browser.Detection;
using FsCheck;

namespace CleanTools.Plugin.Browser.Tests.Detection;

/// <summary>
/// 浏览器检测器测试
/// </summary>
[TestClass]
public class BrowserDetectorTests
{
    private BrowserDetector _detector = null!;

    [TestInitialize]
    public void Setup()
    {
        _detector = new BrowserDetector();
    }

    /// <summary>
    /// **Feature: browser-cleaner-enhancement, Property 1: Browser detection correctness**
    /// *For any* browser configuration with a valid data path, if the path exists on the file system, 
    /// the browser detection should return IsInstalled = true.
    /// **Validates: Requirements 1.1, 2.1, 3.1**
    /// </summary>
    [TestMethod]
    public void Property1_BrowserDetectionCorrectness()
    {
        // Arrange
        var detector = new BrowserDetector();
        
        // Act
        var browsers = detector.DetectInstalledBrowsers();
        
        // Assert - 对于每个检测到的浏览器，验证路径存在性与 IsInstalled 一致
        foreach (var (browserId, browserInfo) in browsers)
        {
            var pathExists = Directory.Exists(browserInfo.DataPath);
            Assert.AreEqual(pathExists, browserInfo.IsInstalled,
                $"浏览器 {browserInfo.Name} 的检测结果与路径存在性不一致。" +
                $"路径: {browserInfo.DataPath}, 存在: {pathExists}, IsInstalled: {browserInfo.IsInstalled}");
        }
    }

    [TestMethod]
    public void DetectInstalledBrowsers_ReturnsAllConfiguredBrowsers()
    {
        // Act
        var browsers = _detector.DetectInstalledBrowsers();
        
        // Assert - 应该返回所有配置的浏览器（无论是否安装）
        Assert.IsTrue(browsers.ContainsKey("chrome"), "应包含 Chrome");
        Assert.IsTrue(browsers.ContainsKey("edge"), "应包含 Edge");
        Assert.IsTrue(browsers.ContainsKey("firefox"), "应包含 Firefox");
        Assert.IsTrue(browsers.ContainsKey("360chrome"), "应包含 360浏览器");
        Assert.IsTrue(browsers.ContainsKey("qqbrowser"), "应包含 QQ浏览器");
    }

    [TestMethod]
    public void DetectInstalledBrowsers_SetsCorrectEngineType()
    {
        // Act
        var browsers = _detector.DetectInstalledBrowsers();
        
        // Assert
        Assert.AreEqual(BrowserEngine.Chromium, browsers["chrome"].Engine);
        Assert.AreEqual(BrowserEngine.Chromium, browsers["edge"].Engine);
        Assert.AreEqual(BrowserEngine.Firefox, browsers["firefox"].Engine);
        Assert.AreEqual(BrowserEngine.Chromium, browsers["360chrome"].Engine);
        Assert.AreEqual(BrowserEngine.Chromium, browsers["qqbrowser"].Engine);
    }

    [TestMethod]
    public void IsBrowserInstalled_ReturnsTrueForInstalledBrowser()
    {
        // Arrange - 检测所有浏览器
        var browsers = _detector.DetectInstalledBrowsers();
        var installedBrowser = browsers.FirstOrDefault(b => b.Value.IsInstalled);
        
        if (installedBrowser.Key == null)
        {
            Assert.Inconclusive("没有检测到已安装的浏览器");
            return;
        }
        
        // Act
        var result = _detector.IsBrowserInstalled(installedBrowser.Key);
        
        // Assert
        Assert.IsTrue(result);
    }

    [TestMethod]
    public void GetBrowserDataPath_ReturnsPathForInstalledBrowser()
    {
        // Arrange
        var browsers = _detector.DetectInstalledBrowsers();
        var installedBrowser = browsers.FirstOrDefault(b => b.Value.IsInstalled);
        
        if (installedBrowser.Key == null)
        {
            Assert.Inconclusive("没有检测到已安装的浏览器");
            return;
        }
        
        // Act
        var path = _detector.GetBrowserDataPath(installedBrowser.Key);
        
        // Assert
        Assert.IsNotNull(path);
        Assert.IsTrue(Directory.Exists(path));
    }

    [TestMethod]
    public void GetProfileDirectories_ReturnsProfilesForInstalledBrowser()
    {
        // Arrange
        var browsers = _detector.DetectInstalledBrowsers();
        var installedBrowser = browsers.FirstOrDefault(b => b.Value.IsInstalled && b.Value.Profiles.Count > 0);
        
        if (installedBrowser.Key == null)
        {
            Assert.Inconclusive("没有检测到有配置文件的已安装浏览器");
            return;
        }
        
        // Act
        var profiles = _detector.GetProfileDirectories(installedBrowser.Key);
        
        // Assert
        Assert.IsTrue(profiles.Count > 0, "应该返回至少一个配置文件目录");
        foreach (var profile in profiles)
        {
            Assert.IsTrue(Directory.Exists(profile), $"配置文件目录应该存在: {profile}");
        }
    }

    [TestMethod]
    public void ClearCache_ForcesRedetection()
    {
        // Arrange
        var browsers1 = _detector.DetectInstalledBrowsers();
        
        // Act
        _detector.ClearCache();
        var browsers2 = _detector.DetectInstalledBrowsers();
        
        // Assert - 两次检测结果应该相同（但是不同的对象实例）
        Assert.AreEqual(browsers1.Count, browsers2.Count);
    }
}
