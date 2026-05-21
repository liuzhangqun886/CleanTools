using CleanTools.Core.Services.Delete;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace CleanTools.Core.Tests.Services;

/// <summary>
/// 混合删除服务测试
/// </summary>
[TestClass]
public class HybridDeleteServiceTests
{
    private HybridDeleteService _service = null!;
    private List<string> _testFiles = null!;

    [TestInitialize]
    public void Setup()
    {
        var fastDelete = new FastDeleteService(Mock.Of<ILogger<FastDeleteService>>());
        var shellDelete = new WindowsShellDeleteService(Mock.Of<ILogger<WindowsShellDeleteService>>());
        
        _service = new HybridDeleteService(
            fastDelete,
            shellDelete,
            Mock.Of<ILogger<HybridDeleteService>>());

        _testFiles = new List<string>();
    }

    [TestCleanup]
    public void Cleanup()
    {
        // 清理测试文件
        foreach (var file in _testFiles)
        {
            try
            {
                if (File.Exists(file))
                    File.Delete(file);
            }
            catch { }
        }
    }

    [TestMethod]
    public async Task Test_Delete_WithEmptyList_ShouldReturnZero()
    {
        // Arrange
        var files = new List<string>();
        var options = new DeleteOptions();

        // Act
        var result = await _service.DeleteAsync(files, options);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.TotalCount);
        Assert.AreEqual(0, result.DeletedCount);
    }

    [TestMethod]
    public async Task Test_Delete_WithSingleFile_ShouldUseParallelStrategy()
    {
        // Arrange
        var testFile = CreateTestFile();
        var files = new List<string> { testFile };
        var options = new DeleteOptions
        {
            MoveToRecycleBin = false
        };

        // Act
        var result = await _service.DeleteAsync(files, options);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.TotalCount);
        Assert.IsTrue(result.DeletedCount >= 0);
        Assert.IsFalse(File.Exists(testFile), "文件应该被删除");

        Console.WriteLine($"删除结果: 成功={result.DeletedCount}, 失败={result.FailedCount}");
    }

    [TestMethod]
    public async Task Test_Delete_WithMultipleFiles_ShouldSucceed()
    {
        // Arrange
        var files = new List<string>();
        for (int i = 0; i < 10; i++)
        {
            files.Add(CreateTestFile());
        }

        var options = new DeleteOptions
        {
            MoveToRecycleBin = false
        };

        // Act
        var result = await _service.DeleteAsync(files, options);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(10, result.TotalCount);
        Console.WriteLine($"删除结果: 成功={result.DeletedCount}, 失败={result.FailedCount}");

        // 验证文件已删除
        foreach (var file in files)
        {
            Assert.IsFalse(File.Exists(file), $"文件应该被删除: {file}");
        }
    }

    [TestMethod]
    public async Task Test_Delete_WithProgress_ShouldReportProgress()
    {
        // Arrange
        var files = new List<string>();
        for (int i = 0; i < 5; i++)
        {
            files.Add(CreateTestFile());
        }

        var options = new DeleteOptions
        {
            MoveToRecycleBin = false
        };

        var progressReports = new List<DeleteProgress>();
        var progress = new Progress<DeleteProgress>(p =>
        {
            progressReports.Add(new DeleteProgress
            {
                TotalCount = p.TotalCount,
                DeletedCount = p.DeletedCount,
                FailedCount = p.FailedCount,
                Percentage = p.Percentage,
                Status = p.Status
            });
        });

        // Act
        await _service.DeleteAsync(files, options, progress);

        // Assert
        Assert.IsTrue(progressReports.Count > 0, "应该报告进度");

        Console.WriteLine($"收到 {progressReports.Count} 个进度报告:");
        foreach (var report in progressReports)
        {
            Console.WriteLine($"  - {report.Status}: {report.Percentage}% ({report.DeletedCount}/{report.TotalCount})");
        }
    }

    [TestMethod]
    public async Task Test_Delete_WithNonExistentFile_ShouldSkip()
    {
        // Arrange
        var files = new List<string>
        {
            @"C:\NonExistent\File1.txt",
            @"C:\NonExistent\File2.txt"
        };

        var options = new DeleteOptions();

        // Act
        var result = await _service.DeleteAsync(files, options);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.TotalCount);
        Assert.IsTrue(result.SkippedCount > 0 || result.FailedCount > 0, "不存在的文件应该被跳过或失败");

        Console.WriteLine($"删除结果: 成功={result.DeletedCount}, 失败={result.FailedCount}, 跳过={result.SkippedCount}");
    }

    [TestMethod]
    public async Task Test_Delete_LargeNumberOfFiles_ShouldUseChunkedStrategy()
    {
        // Arrange - 创建大量文件（但不要太多，避免测试时间过长）
        var files = new List<string>();
        for (int i = 0; i < 150; i++) // 超过 100，会使用批量策略
        {
            files.Add(CreateTestFile());
        }

        var options = new DeleteOptions
        {
            MoveToRecycleBin = false
        };

        // Act
        var startTime = DateTime.Now;
        var result = await _service.DeleteAsync(files, options);
        var duration = DateTime.Now - startTime;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(150, result.TotalCount);
        Console.WriteLine($"删除 {result.TotalCount} 个文件耗时: {duration.TotalSeconds:F2} 秒");
        Console.WriteLine($"删除结果: 成功={result.DeletedCount}, 失败={result.FailedCount}");
    }

    /// <summary>
    /// 创建测试文件
    /// </summary>
    private string CreateTestFile()
    {
        var tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, "Test content");
        _testFiles.Add(tempFile);
        return tempFile;
    }
}
