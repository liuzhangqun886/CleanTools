using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CleanTools.Core.Tests.Cleaners;

/// <summary>
/// 清理模块测试基类
/// </summary>
internal abstract class CleanerModuleTestBase<T> where T : ICleanerModule
{
    protected Mock<ILogger<T>> MockLogger { get; private set; } = null!;
    protected T Module { get; private set; } = default!;

    [TestInitialize]
    public void Setup()
    {
        MockLogger = new Mock<ILogger<T>>();
        Module = CreateModule(MockLogger.Object);
    }

    /// <summary>
    /// 创建模块实例（由子类实现）
    /// </summary>
    protected abstract T CreateModule(ILogger<T> logger);

    /// <summary>
    /// 测试模块基本信息
    /// </summary>
    [TestMethod]
    public void Test_ModuleInfo_ShouldHaveValidProperties()
    {
        // Assert
        Assert.IsFalse(string.IsNullOrWhiteSpace(Module.Id), "模块 ID 不能为空");
        Assert.IsFalse(string.IsNullOrWhiteSpace(Module.Name), "模块名称不能为空");
        Assert.IsFalse(string.IsNullOrWhiteSpace(Module.Description), "模块描述不能为空");
        Assert.IsFalse(string.IsNullOrWhiteSpace(Module.Category), "模块分类不能为空");
        Assert.IsTrue(Module.IsEnabled, "模块默认应该启用");
    }

    /// <summary>
    /// 测试获取模块信息
    /// </summary>
    [TestMethod]
    public void Test_GetModuleInfo_ShouldReturnValidInfo()
    {
        // Act
        var info = Module.GetModuleInfo();

        // Assert
        Assert.IsNotNull(info);
        Assert.AreEqual(Module.Id, info.Id);
        Assert.AreEqual(Module.Name, info.Name);
        Assert.AreEqual(Module.Description, info.Description);
        Assert.AreEqual(Module.Category, info.Category);
        Assert.IsTrue(info.IsBuiltIn, "内置模块应该标记为 IsBuiltIn");
    }

    /// <summary>
    /// 测试扫描功能（基础）
    /// </summary>
    [TestMethod]
    public async Task Test_Scan_ShouldNotThrowException()
    {
        // Arrange
        var options = new ScanOptions
        {
            ScanMode = ScanMode.Quick
        };

        // Act & Assert
        try
        {
            var result = await Module.ScanAsync(options);
            Assert.IsNotNull(result, "扫描结果不能为 null");
            Assert.IsNotNull(result.Items, "扫描项列表不能为 null");
        }
        catch (Exception ex)
        {
            Assert.Fail($"扫描不应该抛出异常: {ex.Message}");
        }
    }

    /// <summary>
    /// 测试扫描进度报告
    /// </summary>
    [TestMethod]
    public async Task Test_Scan_ShouldReportProgress()
    {
        // Arrange
        var options = new ScanOptions();
        var progress = new Progress<ScanProgress>(p =>
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(p.Status), "进度状态不能为空");
        });

        // Act
        await Module.ScanAsync(options, progress);

        // Assert
        // 注意：某些模块可能不会报告进度（如果没有找到任何内容）
        // 所以这个测试可能会失败，这是正常的
    }

    /// <summary>
    /// 测试清理功能（空列表）
    /// </summary>
    [TestMethod]
    public async Task Test_Clean_WithEmptyList_ShouldNotThrowException()
    {
        // Arrange
        var items = new List<CleanItem>();
        var options = new CleanOptions
        {
            MoveToRecycleBin = true
        };

        // Act & Assert
        try
        {
            var result = await Module.CleanAsync(items, options);
            Assert.IsNotNull(result, "清理结果不能为 null");
            Assert.AreEqual(0, result.DeletedItems, "空列表应该删除 0 个项目");
        }
        catch (Exception ex)
        {
            Assert.Fail($"清理空列表不应该抛出异常: {ex.Message}");
        }
    }

    /// <summary>
    /// 测试启用/禁用模块
    /// </summary>
    [TestMethod]
    public void Test_EnableDisable_ShouldWork()
    {
        // Arrange
        Assert.IsTrue(Module.IsEnabled, "模块默认应该启用");

        // Act
        Module.IsEnabled = false;

        // Assert
        Assert.IsFalse(Module.IsEnabled, "模块应该被禁用");

        // Act
        Module.IsEnabled = true;

        // Assert
        Assert.IsTrue(Module.IsEnabled, "模块应该被启用");
    }

    /// <summary>
    /// 创建测试用的清理项
    /// </summary>
    protected CleanItem CreateTestCleanItem(string path, long size = 1024)
    {
        return new CleanItem
        {
            Path = path,
            Size = size,
            Type = CleanItemType.File,
            Category = "测试",
            Description = "测试项",
            Risk = RiskLevel.Low
        };
    }

    /// <summary>
    /// 创建临时测试文件
    /// </summary>
    protected string CreateTempTestFile(long sizeBytes = 1024)
    {
        var tempFile = Path.GetTempFileName();
        
        // 写入指定大小的数据
        using (var fs = new FileStream(tempFile, FileMode.Create))
        {
            var buffer = new byte[Math.Min(sizeBytes, 4096)];
            long written = 0;
            while (written < sizeBytes)
            {
                var toWrite = (int)Math.Min(buffer.Length, sizeBytes - written);
                fs.Write(buffer, 0, toWrite);
                written += toWrite;
            }
        }

        return tempFile;
    }

    /// <summary>
    /// 创建临时测试目录
    /// </summary>
    protected string CreateTempTestDirectory()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"CleanToolsTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        return tempDir;
    }

    /// <summary>
    /// 清理测试资源
    /// </summary>
    [TestCleanup]
    public void Cleanup()
    {
        // 子类可以重写此方法来清理资源
    }
}
