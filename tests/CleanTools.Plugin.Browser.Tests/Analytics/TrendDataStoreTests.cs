using CleanTools.Plugins.Browser.Analytics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CleanTools.Plugin.Browser.Tests.Analytics;

[TestClass]
public class TrendDataStoreTests
{
    private TrendDataStore _store = null!;
    private string _testDataPath = null!;

    [TestInitialize]
    public void Setup()
    {
        _testDataPath = Path.Combine(Path.GetTempPath(), $"TrendDataStoreTests_{Guid.NewGuid()}.json");
        _store = new TrendDataStore(_testDataPath);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (File.Exists(_testDataPath))
        {
            File.Delete(_testDataPath);
        }
    }

    #region Record and Retrieve Tests

    [TestMethod]
    public void RecordPoint_SinglePoint_CanBeRetrieved()
    {
        _store.RecordPoint("chrome", 1000, 10);

        var trend = _store.GetTrend("chrome");

        Assert.AreEqual(1, trend.Points.Count);
        Assert.AreEqual(1000, trend.Points[0].Size);
        Assert.AreEqual(10, trend.Points[0].FileCount);
    }

    [TestMethod]
    public void RecordPoint_MultiplePoints_AllRetrieved()
    {
        _store.RecordPoint("chrome", 1000, 10);
        _store.RecordPoint("chrome", 2000, 20);
        _store.RecordPoint("chrome", 3000, 30);

        var trend = _store.GetTrend("chrome");

        Assert.AreEqual(3, trend.Points.Count);
    }

    [TestMethod]
    public void RecordPoint_MultipleBrowsers_SeparatelyStored()
    {
        _store.RecordPoint("chrome", 1000, 10);
        _store.RecordPoint("edge", 2000, 20);

        var chromeTrend = _store.GetTrend("chrome");
        var edgeTrend = _store.GetTrend("edge");

        Assert.AreEqual(1, chromeTrend.Points.Count);
        Assert.AreEqual(1, edgeTrend.Points.Count);
        Assert.AreEqual(1000, chromeTrend.Points[0].Size);
        Assert.AreEqual(2000, edgeTrend.Points[0].Size);
    }

    [TestMethod]
    public void GetTrend_NonExistentBrowser_ReturnsEmptyTrend()
    {
        var trend = _store.GetTrend("nonexistent");

        Assert.AreEqual(0, trend.Points.Count);
        Assert.AreEqual("nonexistent", trend.BrowserId);
    }

    #endregion

    #region Days Filter Tests

    [TestMethod]
    public void GetTrend_FiltersByDays()
    {
        // 这个测试需要模拟不同日期的数据点
        // 由于 RecordPoint 使用 DateTime.Now，我们只能测试当前数据
        _store.RecordPoint("chrome", 1000, 10);

        var trend7Days = _store.GetTrend("chrome", 7);
        var trend30Days = _store.GetTrend("chrome", 30);

        Assert.AreEqual(1, trend7Days.Points.Count);
        Assert.AreEqual(1, trend30Days.Points.Count);
    }

    #endregion

    #region Statistics Tests

    [TestMethod]
    public void TrendData_GetAverageSize_CalculatesCorrectly()
    {
        _store.RecordPoint("chrome", 1000, 10);
        _store.RecordPoint("chrome", 2000, 20);
        _store.RecordPoint("chrome", 3000, 30);

        var trend = _store.GetTrend("chrome");

        Assert.AreEqual(2000, trend.GetAverageSize());
    }

    [TestMethod]
    public void TrendData_GetMaxSize_ReturnsMax()
    {
        _store.RecordPoint("chrome", 1000, 10);
        _store.RecordPoint("chrome", 5000, 50);
        _store.RecordPoint("chrome", 3000, 30);

        var trend = _store.GetTrend("chrome");

        Assert.AreEqual(5000, trend.GetMaxSize());
    }

    [TestMethod]
    public void TrendData_GetMinSize_ReturnsMin()
    {
        _store.RecordPoint("chrome", 1000, 10);
        _store.RecordPoint("chrome", 5000, 50);
        _store.RecordPoint("chrome", 3000, 30);

        var trend = _store.GetTrend("chrome");

        Assert.AreEqual(1000, trend.GetMinSize());
    }

    [TestMethod]
    public void TrendData_GetGrowthRate_CalculatesCorrectly()
    {
        _store.RecordPoint("chrome", 1000, 10);
        _store.RecordPoint("chrome", 1500, 15);

        var trend = _store.GetTrend("chrome");

        // Growth = (1500 - 1000) / 1000 * 100 = 50%
        Assert.AreEqual(50.0, trend.GetGrowthRate(), 0.01);
    }

    [TestMethod]
    public void TrendData_EmptyPoints_ReturnsZeroStats()
    {
        var trend = _store.GetTrend("nonexistent");

        Assert.AreEqual(0, trend.GetAverageSize());
        Assert.AreEqual(0, trend.GetMaxSize());
        Assert.AreEqual(0, trend.GetMinSize());
        Assert.AreEqual(0, trend.GetGrowthRate());
    }

    #endregion

    #region Clear Tests

    [TestMethod]
    public void ClearTrend_RemovesBrowserData()
    {
        _store.RecordPoint("chrome", 1000, 10);
        _store.RecordPoint("edge", 2000, 20);

        _store.ClearTrend("chrome");

        var chromeTrend = _store.GetTrend("chrome");
        var edgeTrend = _store.GetTrend("edge");

        Assert.AreEqual(0, chromeTrend.Points.Count);
        Assert.AreEqual(1, edgeTrend.Points.Count);
    }

    [TestMethod]
    public void ClearAllTrends_RemovesAllData()
    {
        _store.RecordPoint("chrome", 1000, 10);
        _store.RecordPoint("edge", 2000, 20);

        _store.ClearAllTrends();

        var allTrends = _store.GetAllTrends();

        Assert.AreEqual(0, allTrends.Count);
    }

    #endregion

    #region Persistence Tests

    [TestMethod]
    public void Data_PersistsAcrossInstances()
    {
        _store.RecordPoint("chrome", 1000, 10);

        // 创建新实例
        var newStore = new TrendDataStore(_testDataPath);
        var trend = newStore.GetTrend("chrome");

        Assert.AreEqual(1, trend.Points.Count);
        Assert.AreEqual(1000, trend.Points[0].Size);
    }

    [TestMethod]
    public void GetAllTrends_ReturnsAllBrowsers()
    {
        _store.RecordPoint("chrome", 1000, 10);
        _store.RecordPoint("edge", 2000, 20);
        _store.RecordPoint("firefox", 3000, 30);

        var allTrends = _store.GetAllTrends();

        Assert.AreEqual(3, allTrends.Count);
        Assert.IsTrue(allTrends.ContainsKey("chrome"));
        Assert.IsTrue(allTrends.ContainsKey("edge"));
        Assert.IsTrue(allTrends.ContainsKey("firefox"));
    }

    #endregion
}
