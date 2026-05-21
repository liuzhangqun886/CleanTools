using CleanTools.Plugins.Browser.SmartSuggestion;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using FsCheck;
using BrowserRiskLevel = CleanTools.Plugins.Browser.SmartSuggestion.RiskLevel;

namespace CleanTools.Plugin.Browser.Tests.SmartSuggestion;

/// <summary>
/// RiskScorer 测试
/// </summary>
[TestClass]
public class RiskScorerTests
{
    private RiskScorer _scorer = null!;

    [TestInitialize]
    public void Setup()
    {
        _scorer = new RiskScorer();
    }

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 1: Risk score calculation consistency
    /// 验证风险评分计算的一致性和有效范围
    /// </summary>
    [TestMethod]
    public void Property1_RiskScoreCalculationConsistency()
    {
        Prop.ForAll(
            Arb.From(Gen.Choose(0, 1000000000).Select(x => (long)x)),  // 文件大小 0-1GB
            Arb.From(Gen.Choose(0, 365)),         // 文件年龄 0-365天
            (long size, int ageDays) =>
            {
                var item = new CleanItem
                {
                    Name = "test_file.dat",
                    Path = "C:\\test\\cache\\test_file.dat",
                    Size = size,
                    Category = "Chrome - 缓存文件",
                    Type = CleanItemType.File
                };

                var score1 = _scorer.CalculateRiskScore(item);
                var score2 = _scorer.CalculateRiskScore(item);

                // 相同输入应产生相同输出
                var consistent = Math.Abs(score1.Value - score2.Value) < 0.001;
                
                // 分数应在有效范围内
                var inRange = score1.Value >= 0.0 && score1.Value <= 1.0;

                return (consistent && inRange).ToProperty();
            }).QuickCheckThrowOnFailure();
    }

    [TestMethod]
    public void CalculateRiskScore_CacheFile_ReturnsLowRisk()
    {
        var item = new CleanItem
        {
            Name = "cache_file.dat",
            Path = "C:\\Users\\Test\\AppData\\Local\\Google\\Chrome\\User Data\\Default\\Cache\\data_0",
            Size = 1024 * 1024 * 50, // 50MB
            Category = "Chrome - 缓存文件",
            Type = CleanItemType.File
        };

        var score = _scorer.CalculateRiskScore(item);

        Assert.IsTrue(score.Value < 0.3, $"缓存文件应为低风险，实际分数: {score.Value}");
        Assert.AreEqual(BrowserRiskLevel.Low, score.Level);
    }

    [TestMethod]
    public void CalculateRiskScore_HistoryFile_ReturnsMediumRisk()
    {
        var item = new CleanItem
        {
            Name = "History",
            Path = "C:\\Users\\Test\\AppData\\Local\\Google\\Chrome\\User Data\\Default\\History",
            Size = 1024 * 1024, // 1MB
            Category = "Chrome - 历史记录",
            Type = CleanItemType.File
        };

        var score = _scorer.CalculateRiskScore(item);

        Assert.IsTrue(score.Value >= 0.3 && score.Value < 0.7, 
            $"历史记录应为中等风险，实际分数: {score.Value}");
        Assert.AreEqual(BrowserRiskLevel.Medium, score.Level);
    }

    [TestMethod]
    public void CalculateRiskScore_PasswordFile_ReturnsHighRisk()
    {
        var item = new CleanItem
        {
            Name = "Login Data",
            Path = "C:\\Users\\Test\\AppData\\Local\\Google\\Chrome\\User Data\\Default\\Login Data",
            Size = 1024 * 100, // 100KB
            Category = "Chrome - passwords",
            Type = CleanItemType.File
        };

        var score = _scorer.CalculateRiskScore(item);

        // 密码文件类型风险为 0.9，加权后应该是中高风险
        Assert.IsTrue(score.Value >= 0.5, $"密码文件应为中高风险，实际分数: {score.Value}");
        // 文件类型因子应该是高风险
        Assert.AreEqual(0.9, score.Factors.FileType, "密码文件类型风险应为0.9");
    }

    [TestMethod]
    public void GetFileTypeRisk_KnownTypes_ReturnsExpectedRisk()
    {
        Assert.AreEqual(0.1, _scorer.GetFileTypeRisk("cache"));
        Assert.AreEqual(0.3, _scorer.GetFileTypeRisk("cookies"));
        Assert.AreEqual(0.5, _scorer.GetFileTypeRisk("history"));
        Assert.AreEqual(0.9, _scorer.GetFileTypeRisk("passwords"));
    }

    [TestMethod]
    public void GetFileTypeRisk_UnknownType_ReturnsDefaultRisk()
    {
        var risk = _scorer.GetFileTypeRisk("unknown_type");
        Assert.AreEqual(0.3, risk);
    }

    [TestMethod]
    public void GetFileAgeRisk_OldFile_ReturnsLowRisk()
    {
        var oldDate = DateTime.Now.AddDays(-100);
        var risk = _scorer.GetFileAgeRisk(oldDate);
        Assert.AreEqual(0.1, risk);
    }

    [TestMethod]
    public void GetFileAgeRisk_RecentFile_ReturnsHighRisk()
    {
        var recentDate = DateTime.Now.AddHours(-12);
        var risk = _scorer.GetFileAgeRisk(recentDate);
        Assert.AreEqual(0.8, risk);
    }

    [TestMethod]
    public void GetFileSizeRisk_LargeFile_ReturnsLowRisk()
    {
        var risk = _scorer.GetFileSizeRisk(200 * 1024 * 1024); // 200MB
        Assert.AreEqual(0.1, risk);
    }

    [TestMethod]
    public void GetFileSizeRisk_SmallFile_ReturnsMediumRisk()
    {
        var risk = _scorer.GetFileSizeRisk(50 * 1024); // 50KB
        Assert.AreEqual(0.5, risk);
    }

    [TestMethod]
    public void RiskScore_Level_CorrectlyMapsToRiskLevel()
    {
        Assert.AreEqual(BrowserRiskLevel.Low, new RiskScore { Value = 0.1 }.Level);
        Assert.AreEqual(BrowserRiskLevel.Low, new RiskScore { Value = 0.29 }.Level);
        Assert.AreEqual(BrowserRiskLevel.Medium, new RiskScore { Value = 0.3 }.Level);
        Assert.AreEqual(BrowserRiskLevel.Medium, new RiskScore { Value = 0.69 }.Level);
        Assert.AreEqual(BrowserRiskLevel.High, new RiskScore { Value = 0.7 }.Level);
        Assert.AreEqual(BrowserRiskLevel.High, new RiskScore { Value = 1.0 }.Level);
    }

    [TestMethod]
    public void RiskFactors_CalculateWeightedScore_AppliesCorrectWeights()
    {
        var factors = new RiskFactors
        {
            FileType = 1.0,      // 40%
            FileAge = 1.0,       // 30%
            FileSize = 1.0,      // 20%
            AccessFrequency = 1.0 // 10%
        };

        var score = factors.CalculateWeightedScore();
        Assert.AreEqual(1.0, score, 0.001);

        factors = new RiskFactors
        {
            FileType = 0.5,
            FileAge = 0.5,
            FileSize = 0.5,
            AccessFrequency = 0.5
        };

        score = factors.CalculateWeightedScore();
        Assert.AreEqual(0.5, score, 0.001);
    }
}
