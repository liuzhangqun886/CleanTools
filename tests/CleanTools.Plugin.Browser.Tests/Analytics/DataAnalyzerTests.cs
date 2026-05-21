using CleanTools.Plugins.Browser.Analytics;
using CleanTools.SDK.Models;
using FsCheck;

namespace CleanTools.Plugin.Browser.Tests.Analytics;

[TestClass]
public class DataAnalyzerTests
{
    private DataAnalyzer _analyzer = null!;

    [TestInitialize]
    public void Setup()
    {
        _analyzer = new DataAnalyzer();
    }

    #region Space Distribution Tests

    [TestMethod]
    public void GetSpaceDistribution_EmptyItems_ReturnsEmptyDistribution()
    {
        var result = _analyzer.GetSpaceDistribution(Array.Empty<CleanItem>());

        Assert.AreEqual(0, result.TotalSize);
        Assert.AreEqual(0, result.BrowserSizes.Count);
    }

    [TestMethod]
    public void GetSpaceDistribution_SingleBrowser_CalculatesCorrectly()
    {
        var items = new[]
        {
            CreateCleanItem("chrome", 1000),
            CreateCleanItem("chrome", 2000),
            CreateCleanItem("chrome", 3000)
        };

        var result = _analyzer.GetSpaceDistribution(items);

        Assert.AreEqual(6000, result.TotalSize);
        Assert.AreEqual(1, result.BrowserSizes.Count);
        Assert.AreEqual(6000, result.BrowserSizes["chrome"]);
    }

    [TestMethod]
    public void GetSpaceDistribution_MultipleBrowsers_GroupsCorrectly()
    {
        var items = new[]
        {
            CreateCleanItem("chrome", 1000),
            CreateCleanItem("edge", 2000),
            CreateCleanItem("chrome", 3000),
            CreateCleanItem("firefox", 4000)
        };

        var result = _analyzer.GetSpaceDistribution(items);

        Assert.AreEqual(10000, result.TotalSize);
        Assert.AreEqual(3, result.BrowserSizes.Count);
        Assert.AreEqual(4000, result.BrowserSizes["chrome"]);
        Assert.AreEqual(2000, result.BrowserSizes["edge"]);
        Assert.AreEqual(4000, result.BrowserSizes["firefox"]);
    }

    [TestMethod]
    public void GetSpaceDistribution_GetLargestBrowser_ReturnsCorrect()
    {
        var items = new[]
        {
            CreateCleanItem("chrome", 1000),
            CreateCleanItem("edge", 5000),
            CreateCleanItem("firefox", 2000)
        };

        var result = _analyzer.GetSpaceDistribution(items);

        Assert.AreEqual("edge", result.GetLargestBrowser());
    }

    [TestMethod]
    public void GetSpaceDistribution_GetPercentages_CalculatesCorrectly()
    {
        var items = new[]
        {
            CreateCleanItem("chrome", 5000),
            CreateCleanItem("edge", 5000)
        };

        var result = _analyzer.GetSpaceDistribution(items);
        var percentages = result.GetPercentages();

        Assert.AreEqual(50.0, percentages["chrome"], 0.01);
        Assert.AreEqual(50.0, percentages["edge"], 0.01);
    }

    #endregion

    #region Data Type Breakdown Tests

    [TestMethod]
    public void GetDataTypeBreakdown_EmptyItems_ReturnsEmptyBreakdown()
    {
        var result = _analyzer.GetDataTypeBreakdown("chrome", Array.Empty<CleanItem>());

        Assert.AreEqual(0, result.TotalSize);
        Assert.AreEqual(0, result.TypeSizes.Count);
    }

    [TestMethod]
    public void GetDataTypeBreakdown_FiltersByBrowser()
    {
        var items = new[]
        {
            CreateCleanItem("chrome", 1000, "Cache"),
            CreateCleanItem("edge", 2000, "Cache"),
            CreateCleanItem("chrome", 3000, "Cookie")
        };

        var result = _analyzer.GetDataTypeBreakdown("chrome", items);

        Assert.AreEqual(4000, result.TotalSize);
    }

    [TestMethod]
    public void GetDataTypeBreakdown_GroupsByDataType()
    {
        var items = new[]
        {
            CreateCleanItem("chrome", 1000, "Cache"),
            CreateCleanItem("chrome", 2000, "Cache"),
            CreateCleanItem("chrome", 3000, "Cookie")
        };

        var result = _analyzer.GetDataTypeBreakdown("chrome", items);

        Assert.AreEqual(2, result.TypeSizes.Count);
        Assert.AreEqual(3000, result.TypeSizes["缓存"]);
        Assert.AreEqual(3000, result.TypeSizes["Cookie"]);
    }

    [TestMethod]
    public void GetDataTypeBreakdown_GetLargestType_ReturnsCorrect()
    {
        var items = new[]
        {
            CreateCleanItem("chrome", 1000, "Cache"),
            CreateCleanItem("chrome", 5000, "Cookie")
        };

        var result = _analyzer.GetDataTypeBreakdown("chrome", items);

        Assert.AreEqual("Cookie", result.GetLargestType());
    }

    #endregion

    #region Property-Based Tests

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 3: Data aggregation correctness
    /// For any set of clean items, the total size calculated by the DataAnalyzer 
    /// should equal the sum of individual item sizes.
    /// </summary>
    [TestMethod]
    public void Property3_TotalSize_Equals_SumOfIndividualSizes()
    {
        var browsers = new[] { "chrome", "edge", "firefox", "360", "qq" };

        Prop.ForAll(
            Arb.From(
                from count in Gen.Choose(0, 20)
                from items in Gen.ArrayOf(count,
                    from browser in Gen.Elements(browsers)
                    from size in Gen.Choose(100, 100000)
                    select CreateCleanItem(browser, size))
                select items),
            items =>
            {
                var result = _analyzer.GetSpaceDistribution(items);
                var expectedTotal = items.Sum(i => i.Size);
                return result.TotalSize == expectedTotal;
            }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 3: Data aggregation correctness
    /// Grouping by browser should partition all items (no items lost).
    /// </summary>
    [TestMethod]
    public void Property3_BrowserGrouping_PartitionsAllItems()
    {
        var browsers = new[] { "chrome", "edge", "firefox" };

        Prop.ForAll(
            Arb.From(
                from count in Gen.Choose(1, 15)
                from items in Gen.ArrayOf(count,
                    from browser in Gen.Elements(browsers)
                    from size in Gen.Choose(100, 50000)
                    select CreateCleanItem(browser, size))
                select items),
            items =>
            {
                var result = _analyzer.GetSpaceDistribution(items);
                var sumOfBrowserSizes = result.BrowserSizes.Values.Sum();
                return sumOfBrowserSizes == result.TotalSize;
            }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 3: Data aggregation correctness
    /// Percentages should sum to 100% (within floating point tolerance).
    /// </summary>
    [TestMethod]
    public void Property3_Percentages_SumTo100()
    {
        var browsers = new[] { "chrome", "edge", "firefox" };

        Prop.ForAll(
            Arb.From(
                from count in Gen.Choose(1, 15)
                from items in Gen.ArrayOf(count,
                    from browser in Gen.Elements(browsers)
                    from size in Gen.Choose(100, 50000)
                    select CreateCleanItem(browser, size))
                select items),
            items =>
            {
                if (!items.Any()) return true;

                var result = _analyzer.GetSpaceDistribution(items);
                if (result.TotalSize == 0) return true;

                var percentages = result.GetPercentages();
                var sum = percentages.Values.Sum();
                return Math.Abs(sum - 100.0) < 0.01;
            }).QuickCheckThrowOnFailure();
    }

    #endregion

    #region Helper Methods

    private static CleanItem CreateCleanItem(string browserId, long size, string? category = null)
    {
        return new CleanItem
        {
            Name = $"{browserId} item",
            Path = $"C:\\Users\\Test\\AppData\\Local\\{browserId}\\test.dat",
            Size = size,
            Category = category ?? $"{browserId} Cache",
            PluginId = $"com.cleantools.builtin.browser:{browserId}"
        };
    }

    #endregion
}
