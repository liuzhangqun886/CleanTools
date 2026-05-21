using CleanTools.Core.Services.Everything;
using CleanTools.Core.Services.SmartScan;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace CleanTools.Core.Tests.Services;

/// <summary>
/// 智能扫描服务测试
/// </summary>
[TestClass]
public class SmartScanServiceTests
{
    private SmartScanService _service = null!;
    private Mock<PathDetectionService> _mockPathDetection = null!;
    private Mock<ConfigFileDetectionService> _mockConfigDetection = null!;
    private Mock<IEverythingService> _mockEverything = null!;
    private Mock<HeuristicAnalysisService> _mockHeuristic = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockPathDetection = new Mock<PathDetectionService>(Mock.Of<ILogger<PathDetectionService>>());
        _mockConfigDetection = new Mock<ConfigFileDetectionService>(Mock.Of<ILogger<ConfigFileDetectionService>>());
        _mockEverything = new Mock<IEverythingService>();
        _mockHeuristic = new Mock<HeuristicAnalysisService>(Mock.Of<ILogger<HeuristicAnalysisService>>());

        _service = new SmartScanService(
            _mockPathDetection.Object,
            _mockConfigDetection.Object,
            _mockEverything.Object,
            _mockHeuristic.Object,
            Mock.Of<ILogger<SmartScanService>>());
    }

    [TestMethod]
    public async Task Test_SmartScan_WithBasicSoftwareInfo_ShouldComplete()
    {
        // Arrange
        var software = new SoftwareInfo
        {
            Name = "TestSoftware",
            DefaultCachePath = @"C:\Users\Test\AppData\Local\TestSoftware\Cache"
        };

        // Mock Everything 服务返回未运行状态
        _mockEverything
            .Setup(x => x.IsRunning())
            .Returns(false);

        // Act
        var result = await _service.SmartScanAsync(software);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("TestSoftware", result.SoftwareName);
        Assert.IsNotNull(result.AllPaths);
        Assert.IsNotNull(result.PathSources);
        Assert.IsNotNull(result.AnalysisResults);

        Console.WriteLine($"软件: {result.SoftwareName}");
        Console.WriteLine($"检测到路径: {result.AllPaths.Count} 个");
        Console.WriteLine($"确认路径: {result.ConfirmedPaths.Count} 个");
        Console.WriteLine($"不确定路径: {result.UncertainPaths.Count} 个");
    }

    [TestMethod]
    public async Task Test_SmartScan_ShouldReportProgress()
    {
        // Arrange
        var software = new SoftwareInfo
        {
            Name = "TestSoftware",
            DefaultCachePath = @"C:\Temp\Test"
        };

        var progressMessages = new List<string>();
        var progress = new Progress<ScanProgress>(p =>
        {
            progressMessages.Add(p.Status);
        });

        // Mock Everything 服务
        _mockEverything
            .Setup(x => x.IsRunning())
            .Returns(true);

        // Act
        await _service.SmartScanAsync(software, progress);

        // Assert
        Assert.IsTrue(progressMessages.Count > 0, "应该报告进度");

        Console.WriteLine($"收到 {progressMessages.Count} 个进度消息:");
        foreach (var msg in progressMessages)
        {
            Console.WriteLine($"  - {msg}");
        }

        // 验证关键阶段
        Assert.IsTrue(progressMessages.Any(m => m.Contains("默认路径")), "应该包含默认路径检测");
        Assert.IsTrue(progressMessages.Any(m => m.Contains("注册表")), "应该包含注册表检测");
        Assert.IsTrue(progressMessages.Any(m => m.Contains("配置文件")), "应该包含配置文件检测");
    }

    [TestMethod]
    public async Task Test_SmartScan_WithExistingPath_ShouldAddToResults()
    {
        // Arrange
        var testPath = Path.GetTempPath();
        var software = new SoftwareInfo
        {
            Name = "TestSoftware",
            DefaultCachePath = testPath // 使用存在的路径
        };

        _mockEverything
            .Setup(x => x.IsRunning())
            .Returns(false);

        // Act
        var result = await _service.SmartScanAsync(software);

        // Assert
        Assert.IsTrue(result.AllPaths.Count > 0, "应该至少找到默认路径");
        Assert.IsTrue(result.AllPaths.Contains(testPath), "应该包含默认路径");
        Assert.AreEqual("默认路径", result.PathSources[testPath]);

        Console.WriteLine($"找到的路径:");
        foreach (var path in result.AllPaths)
        {
            Console.WriteLine($"  - {path} (来源: {result.PathSources[path]})");
        }
    }
}
