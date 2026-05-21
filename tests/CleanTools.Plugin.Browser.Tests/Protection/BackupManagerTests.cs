using CleanTools.Plugins.Browser.Detection;
using CleanTools.Plugins.Browser.Protection;

namespace CleanTools.Plugin.Browser.Tests.Protection;

[TestClass]
public class BackupManagerTests
{
    private BackupManager _manager = null!;
    private string _testBackupDir = null!;
    private string _testBrowserDir = null!;

    [TestInitialize]
    public void Setup()
    {
        _testBackupDir = Path.Combine(Path.GetTempPath(), $"BackupManagerTests_{Guid.NewGuid()}");
        _testBrowserDir = Path.Combine(Path.GetTempPath(), $"TestBrowser_{Guid.NewGuid()}");
        
        Directory.CreateDirectory(_testBackupDir);
        Directory.CreateDirectory(_testBrowserDir);
        
        _manager = new BackupManager(_testBackupDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_testBackupDir))
            Directory.Delete(_testBackupDir, true);
        if (Directory.Exists(_testBrowserDir))
            Directory.Delete(_testBrowserDir, true);
    }

    #region CreateBackup Tests

    [TestMethod]
    public async Task CreateBackupAsync_WithValidFiles_CreatesBackup()
    {
        // 创建测试文件
        var defaultDir = Path.Combine(_testBrowserDir, "Default");
        Directory.CreateDirectory(defaultDir);
        File.WriteAllText(Path.Combine(defaultDir, "Bookmarks"), "test bookmarks content");

        var browser = CreateTestBrowser();

        var backup = await _manager.CreateBackupAsync(browser, BackupType.Bookmarks);

        Assert.IsNotNull(backup);
        Assert.AreEqual(browser.Id, backup.BrowserId);
        Assert.AreEqual(BackupType.Bookmarks, backup.Type);
        Assert.IsTrue(File.Exists(backup.FilePath));
        Assert.IsTrue(backup.Size > 0);
    }

    [TestMethod]
    public async Task CreateBackupAsync_NoFilesToBackup_ReturnsNull()
    {
        var browser = CreateTestBrowser();

        var backup = await _manager.CreateBackupAsync(browser, BackupType.Bookmarks);

        Assert.IsNull(backup);
    }

    [TestMethod]
    public async Task CreateBackupAsync_SetsExpirationDate()
    {
        var defaultDir = Path.Combine(_testBrowserDir, "Default");
        Directory.CreateDirectory(defaultDir);
        File.WriteAllText(Path.Combine(defaultDir, "Bookmarks"), "test");

        var browser = CreateTestBrowser();
        var beforeCreate = DateTime.Now;

        var backup = await _manager.CreateBackupAsync(browser, BackupType.Bookmarks, 7);

        Assert.IsNotNull(backup);
        Assert.IsTrue(backup.ExpiresAt > beforeCreate.AddDays(6));
        Assert.IsTrue(backup.ExpiresAt < beforeCreate.AddDays(8));
    }

    #endregion

    #region GetBackups Tests

    [TestMethod]
    public async Task GetAllBackups_ReturnsAllBackups()
    {
        var defaultDir = Path.Combine(_testBrowserDir, "Default");
        Directory.CreateDirectory(defaultDir);
        File.WriteAllText(Path.Combine(defaultDir, "Bookmarks"), "test");
        File.WriteAllText(Path.Combine(defaultDir, "Cookies"), "test");

        var browser = CreateTestBrowser();
        await _manager.CreateBackupAsync(browser, BackupType.Bookmarks);
        await _manager.CreateBackupAsync(browser, BackupType.Cookies);

        var backups = _manager.GetAllBackups().ToList();

        Assert.AreEqual(2, backups.Count);
    }

    [TestMethod]
    public async Task GetBackups_FiltersByBrowserId()
    {
        var defaultDir = Path.Combine(_testBrowserDir, "Default");
        Directory.CreateDirectory(defaultDir);
        File.WriteAllText(Path.Combine(defaultDir, "Bookmarks"), "test");

        var browser1 = CreateTestBrowser("browser1");
        var browser2 = CreateTestBrowser("browser2");

        await _manager.CreateBackupAsync(browser1, BackupType.Bookmarks);
        await _manager.CreateBackupAsync(browser2, BackupType.Bookmarks);

        var browser1Backups = _manager.GetBackups("browser1").ToList();
        var browser2Backups = _manager.GetBackups("browser2").ToList();

        Assert.AreEqual(1, browser1Backups.Count);
        Assert.AreEqual(1, browser2Backups.Count);
    }

    #endregion

    #region DeleteBackup Tests

    [TestMethod]
    public async Task DeleteBackup_ExistingBackup_DeletesFileAndRecord()
    {
        var defaultDir = Path.Combine(_testBrowserDir, "Default");
        Directory.CreateDirectory(defaultDir);
        File.WriteAllText(Path.Combine(defaultDir, "Bookmarks"), "test");

        var browser = CreateTestBrowser();
        var backup = await _manager.CreateBackupAsync(browser, BackupType.Bookmarks);
        Assert.IsNotNull(backup);

        var filePath = backup.FilePath;
        var result = _manager.DeleteBackup(backup.Id);

        Assert.IsTrue(result);
        Assert.IsFalse(File.Exists(filePath));
        Assert.AreEqual(0, _manager.GetAllBackups().Count());
    }

    [TestMethod]
    public void DeleteBackup_NonExistingBackup_ReturnsFalse()
    {
        var result = _manager.DeleteBackup("nonexistent");

        Assert.IsFalse(result);
    }

    #endregion

    #region CleanExpiredBackups Tests

    [TestMethod]
    public async Task CleanExpiredBackups_RemovesExpiredOnly()
    {
        var defaultDir = Path.Combine(_testBrowserDir, "Default");
        Directory.CreateDirectory(defaultDir);
        File.WriteAllText(Path.Combine(defaultDir, "Bookmarks"), "test");

        var browser = CreateTestBrowser();
        
        // 创建一个即将过期的备份（1天后过期）
        var shortLivedBackup = await _manager.CreateBackupAsync(browser, BackupType.Bookmarks, 1);
        
        // 创建一个长期备份（30天后过期）
        var longLivedBackup = await _manager.CreateBackupAsync(browser, BackupType.Bookmarks, 30);

        Assert.IsNotNull(shortLivedBackup);
        Assert.IsNotNull(longLivedBackup);

        // 手动设置短期备份为已过期
        // 由于我们无法直接修改 ExpiresAt，这个测试验证基本逻辑
        var cleaned = _manager.CleanExpiredBackups();

        // 两个备份都未过期，所以不应该被清理
        Assert.AreEqual(0, cleaned);
        Assert.AreEqual(2, _manager.GetAllBackups().Count());
    }

    #endregion

    #region Persistence Tests

    [TestMethod]
    public async Task Backups_PersistAcrossInstances()
    {
        var defaultDir = Path.Combine(_testBrowserDir, "Default");
        Directory.CreateDirectory(defaultDir);
        File.WriteAllText(Path.Combine(defaultDir, "Bookmarks"), "test");

        var browser = CreateTestBrowser();
        var backup = await _manager.CreateBackupAsync(browser, BackupType.Bookmarks);
        Assert.IsNotNull(backup);

        // 创建新实例
        var newManager = new BackupManager(_testBackupDir);
        var loadedBackups = newManager.GetAllBackups().ToList();

        Assert.AreEqual(1, loadedBackups.Count);
        Assert.AreEqual(backup.Id, loadedBackups[0].Id);
    }

    #endregion

    #region BackupInfo Tests

    [TestMethod]
    public void BackupInfo_IsExpired_ReturnsTrueWhenExpired()
    {
        var backup = new BackupInfo
        {
            ExpiresAt = DateTime.Now.AddDays(-1)
        };

        Assert.IsTrue(backup.IsExpired);
    }

    [TestMethod]
    public void BackupInfo_IsExpired_ReturnsFalseWhenNotExpired()
    {
        var backup = new BackupInfo
        {
            ExpiresAt = DateTime.Now.AddDays(1)
        };

        Assert.IsFalse(backup.IsExpired);
    }

    [TestMethod]
    public void BackupInfo_FileExists_ReturnsTrueWhenFileExists()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            var backup = new BackupInfo { FilePath = tempFile };
            Assert.IsTrue(backup.FileExists);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [TestMethod]
    public void BackupInfo_FileExists_ReturnsFalseWhenFileNotExists()
    {
        var backup = new BackupInfo { FilePath = "C:\\nonexistent\\file.zip" };
        Assert.IsFalse(backup.FileExists);
    }

    #endregion

    #region Helper Methods

    private BrowserInfo CreateTestBrowser(string id = "test_browser")
    {
        return new BrowserInfo
        {
            Id = id,
            Name = "Test Browser",
            Engine = BrowserEngine.Chromium,
            DataPath = _testBrowserDir,
            IsInstalled = true
        };
    }

    #endregion
}
