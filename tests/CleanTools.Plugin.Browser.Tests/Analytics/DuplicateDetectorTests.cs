using CleanTools.Plugins.Browser.Analytics;
using CleanTools.SDK.Models;
using FsCheck;

namespace CleanTools.Plugin.Browser.Tests.Analytics;

[TestClass]
public class DuplicateDetectorTests
{
    private DuplicateDetector _detector = null!;
    private string _testDir = null!;

    [TestInitialize]
    public void Setup()
    {
        _detector = new DuplicateDetector();
        _testDir = Path.Combine(Path.GetTempPath(), "DuplicateDetectorTests_" + Guid.NewGuid());
        Directory.CreateDirectory(_testDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_testDir))
        {
            Directory.Delete(_testDir, true);
        }
    }

    #region Basic Tests

    [TestMethod]
    public async Task FindDuplicates_EmptyItems_ReturnsEmpty()
    {
        var result = await _detector.FindDuplicatesAsync(Array.Empty<CleanItem>());

        Assert.AreEqual(0, result.Count());
    }

    [TestMethod]
    public async Task FindDuplicates_NoDuplicates_ReturnsEmpty()
    {
        // 创建不同内容的文件
        var file1 = CreateTestFile("file1.txt", "content1");
        var file2 = CreateTestFile("file2.txt", "content2");

        var items = new[]
        {
            new CleanItem { Path = file1, Size = new FileInfo(file1).Length },
            new CleanItem { Path = file2, Size = new FileInfo(file2).Length }
        };

        var result = await _detector.FindDuplicatesAsync(items);

        Assert.AreEqual(0, result.Count());
    }

    [TestMethod]
    public async Task FindDuplicates_WithDuplicates_FindsThem()
    {
        // 创建相同内容的文件（需要超过1KB阈值）
        var content = new string('x', 2000);
        var file1 = CreateTestFile("dup1.txt", content);
        var file2 = CreateTestFile("dup2.txt", content);

        var items = new[]
        {
            new CleanItem { Path = file1, Size = new FileInfo(file1).Length },
            new CleanItem { Path = file2, Size = new FileInfo(file2).Length }
        };

        var result = (await _detector.FindDuplicatesAsync(items)).ToList();

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(2, result[0].DuplicateCount);
        Assert.IsTrue(result[0].HasDuplicates);
    }

    [TestMethod]
    public async Task FindDuplicates_SmallFiles_Skipped()
    {
        // 创建小于阈值的文件
        var file1 = CreateTestFile("small1.txt", "a");
        var file2 = CreateTestFile("small2.txt", "a");

        var items = new[]
        {
            new CleanItem { Path = file1, Size = 1 },
            new CleanItem { Path = file2, Size = 1 }
        };

        var result = await _detector.FindDuplicatesAsync(items);

        Assert.AreEqual(0, result.Count());
    }

    [TestMethod]
    public async Task FindDuplicates_NonExistentFiles_Skipped()
    {
        var items = new[]
        {
            new CleanItem { Path = "C:\\nonexistent1.txt", Size = 5000 },
            new CleanItem { Path = "C:\\nonexistent2.txt", Size = 5000 }
        };

        var result = await _detector.FindDuplicatesAsync(items);

        Assert.AreEqual(0, result.Count());
    }

    #endregion

    #region Wasted Space Tests

    [TestMethod]
    public async Task WastedSpace_TwoDuplicates_CalculatesCorrectly()
    {
        var content = new string('x', 2000); // 2KB content
        var file1 = CreateTestFile("dup1.txt", content);
        var file2 = CreateTestFile("dup2.txt", content);
        var fileSize = new FileInfo(file1).Length;

        var items = new[]
        {
            new CleanItem { Path = file1, Size = fileSize },
            new CleanItem { Path = file2, Size = fileSize }
        };

        var result = (await _detector.FindDuplicatesAsync(items)).ToList();

        Assert.AreEqual(1, result.Count);
        // Wasted = (2 - 1) * fileSize = fileSize
        Assert.AreEqual(fileSize, result[0].WastedSpace);
    }

    [TestMethod]
    public async Task WastedSpace_ThreeDuplicates_CalculatesCorrectly()
    {
        var content = new string('y', 3000); // 3KB content
        var file1 = CreateTestFile("dup1.txt", content);
        var file2 = CreateTestFile("dup2.txt", content);
        var file3 = CreateTestFile("dup3.txt", content);
        var fileSize = new FileInfo(file1).Length;

        var items = new[]
        {
            new CleanItem { Path = file1, Size = fileSize },
            new CleanItem { Path = file2, Size = fileSize },
            new CleanItem { Path = file3, Size = fileSize }
        };

        var result = (await _detector.FindDuplicatesAsync(items)).ToList();

        Assert.AreEqual(1, result.Count);
        // Wasted = (3 - 1) * fileSize = 2 * fileSize
        Assert.AreEqual(2 * fileSize, result[0].WastedSpace);
    }

    [TestMethod]
    public void CalculateTotalWastedSpace_MultipleGroups()
    {
        var groups = new[]
        {
            new DuplicateGroup { FileSize = 1000, Items = new List<CleanItem> { new(), new() } },
            new DuplicateGroup { FileSize = 2000, Items = new List<CleanItem> { new(), new(), new() } }
        };

        var total = DuplicateDetector.CalculateTotalWastedSpace(groups);

        // (2-1)*1000 + (3-1)*2000 = 1000 + 4000 = 5000
        Assert.AreEqual(5000, total);
    }

    #endregion

    #region Property-Based Tests

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 4: Duplicate detection accuracy
    /// For any set of files with identical content, wasted space = (count - 1) * file_size.
    /// </summary>
    [TestMethod]
    public void Property4_WastedSpace_Formula_IsCorrect()
    {
        Prop.ForAll(
            Arb.From(Gen.Choose(2, 10)),
            Arb.From(Gen.Choose(1024, 10000)),
            (duplicateCount, fileSize) =>
            {
                var group = new DuplicateGroup
                {
                    FileSize = fileSize,
                    Items = Enumerable.Range(0, duplicateCount)
                        .Select(_ => new CleanItem())
                        .ToList()
                };

                var expectedWasted = (duplicateCount - 1) * (long)fileSize;
                return group.WastedSpace == expectedWasted;
            }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 4: Duplicate detection accuracy
    /// Single file should have zero wasted space.
    /// </summary>
    [TestMethod]
    public void Property4_SingleFile_HasNoWastedSpace()
    {
        Prop.ForAll(
            Arb.From(Gen.Choose(1024, 100000)),
            fileSize =>
            {
                var group = new DuplicateGroup
                {
                    FileSize = fileSize,
                    Items = new List<CleanItem> { new CleanItem() }
                };

                return group.WastedSpace == 0 && !group.HasDuplicates;
            }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 4: Duplicate detection accuracy
    /// HasDuplicates should be true only when count > 1.
    /// </summary>
    [TestMethod]
    public void Property4_HasDuplicates_OnlyWhenMultipleItems()
    {
        Prop.ForAll(
            Arb.From(Gen.Choose(0, 10)),
            count =>
            {
                var group = new DuplicateGroup
                {
                    Items = Enumerable.Range(0, count)
                        .Select(_ => new CleanItem())
                        .ToList()
                };

                return group.HasDuplicates == (count > 1);
            }).QuickCheckThrowOnFailure();
    }

    #endregion

    #region Helper Methods

    private string CreateTestFile(string name, string content)
    {
        var path = Path.Combine(_testDir, name);
        File.WriteAllText(path, content);
        return path;
    }

    #endregion
}
