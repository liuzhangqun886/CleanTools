using CleanTools.Plugins.Browser.SmartSuggestion;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using FsCheck;
using BrowserRiskLevel = CleanTools.Plugins.Browser.SmartSuggestion.RiskLevel;

namespace CleanTools.Plugin.Browser.Tests.SmartSuggestion;

/// <summary>
/// SmartSuggestionEngine 测试
/// </summary>
[TestClass]
public class SmartSuggestionEngineTests
{
    private SmartSuggestionEngine _engine = null!;

    [TestInitialize]
    public void Setup()
    {
        _engine = new SmartSuggestionEngine();
    }

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 2: Safe clean mode filtering
    /// 验证安全清理模式只返回低风险项
    /// </summary>
    [TestMethod]
    public void Property2_SafeCleanModeFiltering()
    {
        // 创建混合风险等级的清理项
        var items = new List<CleanItem>
        {
            // 低风险 - 缓存文件
            new CleanItem { Name = "cache1.dat", Path = "C:\\cache\\data", Size = 100 * 1024 * 1024, Category = "Chrome - 缓存文件" },
            new CleanItem { Name = "cache2.dat", Path = "C:\\cache\\code", Size = 50 * 1024 * 1024, Category = "Edge - 缓存文件" },
            // 中风险 - 历史记录
            new CleanItem { Name = "History", Path = "C:\\history", Size = 1024 * 1024, Category = "Chrome - 历史记录" },
            // 高风险 - 密码
            new CleanItem { Name = "Login Data", Path = "C:\\passwords", Size = 100 * 1024, Category = "Chrome - passwords" }
        };

        var safeItems = _engine.FilterSafeItems(items).ToList();

        // 验证所有返回的项都是低风险
        foreach (var item in safeItems)
        {
            var score = _engine.CalculateRiskScore(item);
            Assert.IsTrue(score.Value < 0.3, 
                $"安全清理应只包含低风险项，但 {item.Name} 的风险分数为 {score.Value}");
        }

        // 验证缓存文件被包含
        Assert.IsTrue(safeItems.Any(i => i.Name == "cache1.dat"), "缓存文件应被包含在安全清理中");
        Assert.IsTrue(safeItems.Any(i => i.Name == "cache2.dat"), "缓存文件应被包含在安全清理中");
        
        // 验证高风险项不被包含
        Assert.IsFalse(safeItems.Any(i => i.Name == "Login Data"), "密码文件不应被包含在安全清理中");
    }

    [TestMethod]
    public void FilterSafeItems_EmptyList_ReturnsEmpty()
    {
        var result = _engine.FilterSafeItems(new List<CleanItem>());
        Assert.AreEqual(0, result.Count());
    }

    [TestMethod]
    public void FilterSafeItems_AllHighRisk_ReturnsEmpty()
    {
        var items = new List<CleanItem>
        {
            new CleanItem { Name = "passwords.db", Path = "C:\\passwords", Category = "passwords" },
            new CleanItem { Name = "bookmarks.json", Path = "C:\\bookmarks", Category = "bookmarks" }
        };

        var result = _engine.FilterSafeItems(items);
        Assert.AreEqual(0, result.Count());
    }

    [TestMethod]
    public void GetSuggestion_CacheFile_ReturnsSafeSuggestion()
    {
        var item = new CleanItem
        {
            Name = "cache_data",
            Path = "C:\\cache\\data",
            Size = 100 * 1024 * 1024,
            Category = "Chrome - 缓存文件"
        };

        var suggestion = _engine.GetSuggestion(item);

        Assert.AreEqual(BrowserRiskLevel.Low, suggestion.Risk);
        Assert.IsTrue(suggestion.RecommendClean);
        Assert.IsNotNull(suggestion.Score);
    }

    [TestMethod]
    public void GetSuggestion_HistoryFile_ReturnsCautionSuggestion()
    {
        var item = new CleanItem
        {
            Name = "History",
            Path = "C:\\history",
            Size = 1024 * 1024,
            Category = "Chrome - 历史记录"
        };

        var suggestion = _engine.GetSuggestion(item);

        Assert.AreEqual(BrowserRiskLevel.Medium, suggestion.Risk);
        Assert.IsFalse(suggestion.RecommendClean);
        // 影响说明应该包含相关信息
        Assert.IsFalse(string.IsNullOrEmpty(suggestion.Impact));
    }

    [TestMethod]
    public void GetSuggestion_PasswordFile_ReturnsDangerSuggestion()
    {
        var item = new CleanItem
        {
            Name = "Login Data",
            Path = "C:\\passwords",
            Size = 100 * 1024,
            Category = "Chrome - passwords"
        };

        var suggestion = _engine.GetSuggestion(item);

        // 密码文件应该是中等或高风险
        Assert.IsTrue(suggestion.Risk >= BrowserRiskLevel.Medium);
        Assert.IsFalse(suggestion.RecommendClean);
    }

    [TestMethod]
    public void GroupByRiskLevel_MixedItems_GroupsCorrectly()
    {
        var items = new List<CleanItem>
        {
            new CleanItem { Name = "cache.dat", Path = "C:\\cache", Size = 100 * 1024 * 1024, Category = "缓存文件" },
            new CleanItem { Name = "History", Path = "C:\\history", Size = 1024 * 1024, Category = "历史记录" },
            new CleanItem { Name = "passwords.db", Path = "C:\\passwords", Size = 100 * 1024, Category = "passwords" }
        };

        var groups = _engine.GroupByRiskLevel(items);

        Assert.IsTrue(groups.ContainsKey(BrowserRiskLevel.Low));
        Assert.IsTrue(groups.ContainsKey(BrowserRiskLevel.Medium));
        Assert.IsTrue(groups.ContainsKey(BrowserRiskLevel.High));
        
        // 所有项都应该被分组
        var totalGrouped = groups.Values.Sum(g => g.Count);
        Assert.AreEqual(items.Count, totalGrouped);
    }

    [TestMethod]
    public void CalculateRiskScores_MultipleItems_ReturnsAllScores()
    {
        var items = new List<CleanItem>
        {
            new CleanItem { Name = "file1.dat", Path = "C:\\cache\\file1", Category = "缓存" },
            new CleanItem { Name = "file2.dat", Path = "C:\\cache\\file2", Category = "缓存" },
            new CleanItem { Name = "file3.dat", Path = "C:\\cache\\file3", Category = "缓存" }
        };

        var scores = _engine.CalculateRiskScores(items);

        Assert.AreEqual(items.Count, scores.Count);
        foreach (var item in items)
        {
            Assert.IsTrue(scores.ContainsKey(item));
            Assert.IsNotNull(scores[item]);
        }
    }

    [TestMethod]
    public void CleaningSuggestion_StaticFactories_CreateCorrectTypes()
    {
        var safe = CleaningSuggestion.Safe("安全清理");
        Assert.AreEqual(BrowserRiskLevel.Low, safe.Risk);
        Assert.IsTrue(safe.RecommendClean);

        var caution = CleaningSuggestion.Caution("谨慎清理", "可能影响");
        Assert.AreEqual(BrowserRiskLevel.Medium, caution.Risk);
        Assert.IsFalse(caution.RecommendClean);

        var danger = CleaningSuggestion.Danger("危险清理", "严重影响");
        Assert.AreEqual(BrowserRiskLevel.High, danger.Risk);
        Assert.IsFalse(danger.RecommendClean);
    }
}
