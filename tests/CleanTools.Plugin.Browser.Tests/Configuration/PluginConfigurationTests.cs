using CleanTools.SDK.Models;
using FsCheck;
using System.Text.Json;

namespace CleanTools.Plugin.Browser.Tests.Configuration;

/// <summary>
/// plugin.json 配置测试
/// </summary>
[TestClass]
public class PluginConfigurationTests
{
    private static readonly string PluginJsonPath = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory,
        "..", "..", "..", "..", "..",
        "src", "Plugins", "CleanTools.Plugin.Browser", "plugin.json");

    private JsonDocument? _pluginConfig;

    [TestInitialize]
    public void Setup()
    {
        if (File.Exists(PluginJsonPath))
        {
            var json = File.ReadAllText(PluginJsonPath);
            _pluginConfig = JsonDocument.Parse(json);
        }
    }

    [TestCleanup]
    public void Cleanup()
    {
        _pluginConfig?.Dispose();
    }

    /// <summary>
    /// Feature: browser-cleaner-enhancement, Property 4: Clean item type coverage
    /// 验证所有配置的清理项类型都有对应的路径配置
    /// </summary>
    [TestMethod]
    public void Property4_CleanItemTypeCoverage()
    {
        // 跳过如果配置文件不存在
        if (_pluginConfig == null)
        {
            Assert.Inconclusive("plugin.json not found");
            return;
        }

        var cleanItems = _pluginConfig.RootElement.GetProperty("cleanItems");
        var requiredCleanTypes = new[] { "cache", "cookies", "history" };

        // 属性：每个浏览器配置都应该包含基本清理项类型
        Prop.ForAll<int>(browserIndex =>
        {
            var browsers = cleanItems.EnumerateArray().ToList();
            if (browserIndex < 0 || browserIndex >= browsers.Count)
                return true;

            var browser = browsers[browserIndex];
            var subItems = browser.GetProperty("subItems").EnumerateArray().ToList();
            var subItemIds = subItems.Select(s => s.GetProperty("id").GetString() ?? "").ToList();

            // 每个浏览器都应该有 cache, cookies, history 清理项
            foreach (var requiredType in requiredCleanTypes)
            {
                var hasType = subItemIds.Any(id => id.Contains(requiredType));
                if (!hasType) return false;
            }

            return true;
        }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// 验证所有浏览器配置都有有效的引擎类型
    /// </summary>
    [TestMethod]
    public void AllBrowsers_HaveValidEngineType()
    {
        if (_pluginConfig == null)
        {
            Assert.Inconclusive("plugin.json not found");
            return;
        }

        var validEngines = new[] { "Chromium", "Firefox" };
        var cleanItems = _pluginConfig.RootElement.GetProperty("cleanItems");

        foreach (var browser in cleanItems.EnumerateArray())
        {
            var browserId = browser.GetProperty("id").GetString();
            var engine = browser.GetProperty("engine").GetString();

            Assert.IsTrue(
                validEngines.Contains(engine),
                $"浏览器 {browserId} 的引擎类型 {engine} 无效");
        }
    }

    /// <summary>
    /// 验证所有清理项都有路径配置
    /// </summary>
    [TestMethod]
    public void AllCleanItems_HavePaths()
    {
        if (_pluginConfig == null)
        {
            Assert.Inconclusive("plugin.json not found");
            return;
        }

        var cleanItems = _pluginConfig.RootElement.GetProperty("cleanItems");

        foreach (var browser in cleanItems.EnumerateArray())
        {
            var browserId = browser.GetProperty("id").GetString();
            var subItems = browser.GetProperty("subItems");

            foreach (var subItem in subItems.EnumerateArray())
            {
                var subItemId = subItem.GetProperty("id").GetString();
                var paths = subItem.GetProperty("paths");
                var pathCount = paths.EnumerateArray().Count();

                Assert.IsTrue(
                    pathCount > 0,
                    $"清理项 {browserId}/{subItemId} 没有配置路径");
            }
        }
    }

    /// <summary>
    /// 验证支持的浏览器数量
    /// </summary>
    [TestMethod]
    public void PluginConfig_HasExpectedBrowsers()
    {
        if (_pluginConfig == null)
        {
            Assert.Inconclusive("plugin.json not found");
            return;
        }

        var cleanItems = _pluginConfig.RootElement.GetProperty("cleanItems");
        var browserIds = cleanItems.EnumerateArray()
            .Select(b => b.GetProperty("id").GetString())
            .ToList();

        // 验证包含所有预期的浏览器
        var expectedBrowsers = new[] { "chrome", "edge", "firefox", "360chrome", "qqbrowser" };
        foreach (var expected in expectedBrowsers)
        {
            Assert.IsTrue(
                browserIds.Contains(expected),
                $"缺少浏览器配置: {expected}");
        }
    }

    /// <summary>
    /// 验证 Firefox 使用 Firefox 引擎
    /// </summary>
    [TestMethod]
    public void Firefox_UsesFirefoxEngine()
    {
        if (_pluginConfig == null)
        {
            Assert.Inconclusive("plugin.json not found");
            return;
        }

        var cleanItems = _pluginConfig.RootElement.GetProperty("cleanItems");
        var firefox = cleanItems.EnumerateArray()
            .FirstOrDefault(b => b.GetProperty("id").GetString() == "firefox");

        Assert.IsNotNull(firefox);
        Assert.AreEqual("Firefox", firefox.GetProperty("engine").GetString());
    }

    /// <summary>
    /// 验证 Chromium 浏览器使用 Chromium 引擎
    /// </summary>
    [TestMethod]
    public void ChromiumBrowsers_UseChromiumEngine()
    {
        if (_pluginConfig == null)
        {
            Assert.Inconclusive("plugin.json not found");
            return;
        }

        var chromiumBrowsers = new[] { "chrome", "edge", "360chrome", "qqbrowser" };
        var cleanItems = _pluginConfig.RootElement.GetProperty("cleanItems");

        foreach (var browserId in chromiumBrowsers)
        {
            var browser = cleanItems.EnumerateArray()
                .FirstOrDefault(b => b.GetProperty("id").GetString() == browserId);

            Assert.AreEqual(
                "Chromium",
                browser.GetProperty("engine").GetString(),
                $"浏览器 {browserId} 应该使用 Chromium 引擎");
        }
    }
}
