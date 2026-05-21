using CleanTools.Plugins.Browser.Detection;
using CleanTools.Plugins.Browser.Scanners;
using CleanTools.SDK.Models;
using FsCheck;
using Moq;

namespace CleanTools.Plugin.Browser.Tests.Scanners;

/// <summary>
/// BrowserScannerFactory 测试
/// </summary>
[TestClass]
public class BrowserScannerFactoryTests
{
    private BrowserScannerFactory _factory = null!;

    [TestInitialize]
    public void Setup()
    {
        _factory = new BrowserScannerFactory("test.plugin");
    }

    [TestMethod]
    public void GetScanner_ReturnsChromiumScanner_ForChromiumEngine()
    {
        var scanner = _factory.GetScanner(BrowserEngine.Chromium);
        
        Assert.IsNotNull(scanner);
        Assert.AreEqual(BrowserEngine.Chromium, scanner.SupportedEngine);
    }

    [TestMethod]
    public void GetScanner_ReturnsFirefoxScanner_ForFirefoxEngine()
    {
        var scanner = _factory.GetScanner(BrowserEngine.Firefox);
        
        Assert.IsNotNull(scanner);
        Assert.AreEqual(BrowserEngine.Firefox, scanner.SupportedEngine);
    }

    [TestMethod]
    public void GetScanner_ReturnsNull_ForOtherEngine()
    {
        var scanner = _factory.GetScanner(BrowserEngine.Other);
        
        Assert.IsNull(scanner);
    }

    [TestMethod]
    public void GetScanner_WithBrowserInfo_ReturnsCorrectScanner()
    {
        var chromeBrowser = new BrowserInfo
        {
            Id = "chrome",
            Name = "Google Chrome",
            Engine = BrowserEngine.Chromium
        };

        var scanner = _factory.GetScanner(chromeBrowser);
        
        Assert.IsNotNull(scanner);
        Assert.AreEqual(BrowserEngine.Chromium, scanner.SupportedEngine);
    }

    [TestMethod]
    public void SupportsEngine_ReturnsTrue_ForChromium()
    {
        Assert.IsTrue(_factory.SupportsEngine(BrowserEngine.Chromium));
    }

    [TestMethod]
    public void SupportsEngine_ReturnsTrue_ForFirefox()
    {
        Assert.IsTrue(_factory.SupportsEngine(BrowserEngine.Firefox));
    }

    [TestMethod]
    public void SupportsEngine_ReturnsFalse_ForOther()
    {
        Assert.IsFalse(_factory.SupportsEngine(BrowserEngine.Other));
    }

    [TestMethod]
    public void SupportedEngines_ContainsChromiumAndFirefox()
    {
        var engines = _factory.SupportedEngines.ToList();
        
        Assert.IsTrue(engines.Contains(BrowserEngine.Chromium));
        Assert.IsTrue(engines.Contains(BrowserEngine.Firefox));
    }

    [TestMethod]
    public void RegisterScanner_OverridesExistingScanner()
    {
        var mockScanner = new Mock<IBrowserScanner>();
        mockScanner.Setup(s => s.SupportedEngine).Returns(BrowserEngine.Chromium);
        
        _factory.RegisterScanner(BrowserEngine.Chromium, mockScanner.Object);
        var scanner = _factory.GetScanner(BrowserEngine.Chromium);
        
        Assert.AreSame(mockScanner.Object, scanner);
    }

    [TestMethod]
    public void RegisterScanner_AddsNewEngine()
    {
        var mockScanner = new Mock<IBrowserScanner>();
        mockScanner.Setup(s => s.SupportedEngine).Returns(BrowserEngine.Other);
        
        _factory.RegisterScanner(BrowserEngine.Other, mockScanner.Object);
        
        Assert.IsTrue(_factory.SupportsEngine(BrowserEngine.Other));
        Assert.AreSame(mockScanner.Object, _factory.GetScanner(BrowserEngine.Other));
    }

    /// <summary>
    /// Feature: browser-cleaner-enhancement, Property 7: Custom engine extensibility
    /// 验证可以注册和使用自定义扫描器
    /// </summary>
    [TestMethod]
    public void Property7_CustomEngineExtensibility()
    {
        // 属性：对于任何自定义扫描器，注册后应该能够正确获取
        Prop.ForAll<int>(seed =>
        {
            var factory = new BrowserScannerFactory("test.plugin");
            var mockScanner = new Mock<IBrowserScanner>();
            mockScanner.Setup(s => s.SupportedEngine).Returns(BrowserEngine.Other);
            
            // 注册自定义扫描器
            factory.RegisterScanner(BrowserEngine.Other, mockScanner.Object);
            
            // 验证可以获取
            var retrieved = factory.GetScanner(BrowserEngine.Other);
            return retrieved != null && ReferenceEquals(retrieved, mockScanner.Object);
        }).QuickCheckThrowOnFailure();
    }
}
