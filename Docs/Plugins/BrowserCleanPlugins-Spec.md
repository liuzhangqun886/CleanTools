# 浏览器清理插件规范

> 版本: v1.0.0 | 最后更新: 2025-11-26 | 参考: CCleaner

## 📋 清理项目分类

### 标准清理项

每个浏览器插件应支持以下清理项：

```
1. 互联网缓存 (Internet Cache)
   - 临时互联网文件
   - 图片、CSS、JS 等静态资源

2. Cookie
   - 会话 Cookie
   - 持久化 Cookie
   - 第三方 Cookie

3. 浏览历史 (History)
   - 访问历史记录
   - URL 历史

4. 下载历史 (Download History)
   - 下载记录（不删除实际文件）

5. 表单数据 (Form Data)
   - 自动填充的表单数据
   - 搜索框历史

6. 密码 (Passwords) ⚠️
   - 保存的密码
   - 默认不清理，需要用户明确选择

7. 会话 (Session)
   - 当前会话数据
   - 标签页状态

8. 站点数据 (Site Data)
   - LocalStorage
   - SessionStorage
   - IndexedDB
   - Web SQL

9. 扩展缓存 (Extension Cache)
   - 浏览器扩展的缓存数据
```

---

## 🌐 Chrome / Chromium 系浏览器

### ChromePlugin

**支持的浏览器:**
- Google Chrome
- Microsoft Edge (Chromium)
- Brave
- Opera
- Vivaldi
- 其他 Chromium 内核浏览器

**用户数据目录:**
```
Chrome:  %LocalAppData%\Google\Chrome\User Data
Edge:    %LocalAppData%\Microsoft\Edge\User Data
Brave:   %LocalAppData%\BraveSoftware\Brave-Browser\User Data
Opera:   %AppData%\Opera Software\Opera Stable
```

**清理路径:**

```csharp
// 1. 缓存
{UserData}\Default\Cache\*
{UserData}\Default\Code Cache\*
{UserData}\Default\GPUCache\*
{UserData}\Default\Service Worker\CacheStorage\*
{UserData}\ShaderCache\*

// 2. Cookie
{UserData}\Default\Cookies
{UserData}\Default\Cookies-journal

// 3. 历史记录
{UserData}\Default\History
{UserData}\Default\History-journal
{UserData}\Default\Visited Links

// 4. 下载历史
{UserData}\Default\History (Downloads 表)

// 5. 表单数据
{UserData}\Default\Web Data (autofill 表)

// 6. 密码 (慎重)
{UserData}\Default\Login Data

// 7. 会话
{UserData}\Default\Sessions\*
{UserData}\Default\Session Storage\*

// 8. 站点数据
{UserData}\Default\Local Storage\*
{UserData}\Default\IndexedDB\*
{UserData}\Default\databases\*

// 9. 扩展缓存
{UserData}\Default\Extensions\*\Cache\*
```

**实现示例:**

```csharp
[CleanerPlugin(
    Id = "chrome",
    Name = "Google Chrome",
    Description = "清理 Chrome 浏览器数据",
    Category = "浏览器清理")]
public class ChromePlugin : BaseCleanerPlugin
{
    private readonly string _userDataPath;

    public ChromePlugin(IPluginContext context) : base(context)
    {
        _userDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Google\Chrome\User Data");
    }

    public override async Task<ScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var items = new List<CleanItem>();

        // 检查 Chrome 是否安装
        if (!Directory.Exists(_userDataPath))
        {
            return new ScanResult { Items = items };
        }

        // 检查 Chrome 是否正在运行
        if (IsBrowserRunning("chrome"))
        {
            _logger.LogWarning("Chrome 正在运行，无法清理");
            return new ScanResult 
            { 
                Items = items,
                Warnings = new[] { "Chrome 正在运行，请关闭后再清理" }
            };
        }

        // 扫描缓存
        if (options.IncludeBrowserCache)
        {
            items.AddRange(await ScanCacheAsync(cancellationToken));
        }

        // 扫描 Cookie
        if (options.IncludeBrowserCookies)
        {
            items.AddRange(await ScanCookiesAsync(cancellationToken));
        }

        // 扫描历史
        if (options.IncludeBrowserHistory)
        {
            items.AddRange(await ScanHistoryAsync(cancellationToken));
        }

        return new ScanResult
        {
            Items = items,
            TotalSize = items.Sum(i => i.Size)
        };
    }

    private async Task<List<CleanItem>> ScanCacheAsync(CancellationToken ct)
    {
        var items = new List<CleanItem>();
        var cachePaths = new[]
        {
            Path.Combine(_userDataPath, @"Default\Cache"),
            Path.Combine(_userDataPath, @"Default\Code Cache"),
            Path.Combine(_userDataPath, @"Default\GPUCache"),
            Path.Combine(_userDataPath, @"ShaderCache")
        };

        foreach (var cachePath in cachePaths)
        {
            if (Directory.Exists(cachePath))
            {
                var size = await CalculateDirectorySizeAsync(cachePath, ct);
                items.Add(new CleanItem
                {
                    Path = cachePath,
                    Size = size,
                    Type = CleanItemType.Directory,
                    Category = "Chrome 缓存",
                    Description = "浏览器缓存文件",
                    Risk = RiskLevel.Low
                });
            }
        }

        return items;
    }

    private bool IsBrowserRunning(string processName)
    {
        return Process.GetProcessesByName(processName).Length > 0;
    }
}
```

---

## 🦊 Firefox

### FirefoxPlugin

**用户数据目录:**
```
%AppData%\Mozilla\Firefox\Profiles\{profile-id}.default-release
```

**清理路径:**

```csharp
// 1. 缓存
{Profile}\cache2\*
{Profile}\startupCache\*
{Profile}\thumbnails\*

// 2. Cookie
{Profile}\cookies.sqlite
{Profile}\cookies.sqlite-shm
{Profile}\cookies.sqlite-wal

// 3. 历史记录
{Profile}\places.sqlite (moz_places, moz_historyvisits 表)

// 4. 下载历史
{Profile}\places.sqlite (moz_annos, moz_downloads 表)

// 5. 表单数据
{Profile}\formhistory.sqlite

// 6. 密码 (慎重)
{Profile}\logins.json
{Profile}\key4.db

// 7. 会话
{Profile}\sessionstore.jsonlz4
{Profile}\sessionstore-backups\*

// 8. 站点数据
{Profile}\storage\*
{Profile}\webappsstore.sqlite (localStorage)
```

**特殊处理:**

```csharp
// Firefox 使用 SQLite 数据库
// 需要使用 SQL 清理特定表

using Microsoft.Data.Sqlite;

public async Task CleanHistoryAsync(string profilePath)
{
    var dbPath = Path.Combine(profilePath, "places.sqlite");
    
    using var connection = new SqliteConnection($"Data Source={dbPath}");
    await connection.OpenAsync();

    // 清理历史记录
    using var cmd = connection.CreateCommand();
    cmd.CommandText = @"
        DELETE FROM moz_historyvisits;
        DELETE FROM moz_places WHERE visit_count = 0;
        VACUUM;
    ";
    await cmd.ExecuteNonQueryAsync();
}
```

---

## 🌐 Edge (Legacy)

### EdgeLegacyPlugin

**用户数据目录:**
```
%LocalAppData%\Packages\Microsoft.MicrosoftEdge_8wekyb3d8bbwe\AC\*
```

**注意:** 
- Edge Legacy 已被 Edge Chromium 取代
- 仅在 Windows 10 早期版本中存在
- 建议优先支持 Edge Chromium

---

## 🌐 Internet Explorer 11

### IE11Plugin

**清理路径:**

```csharp
// 1. 临时文件
%LocalAppData%\Microsoft\Windows\INetCache\*
%LocalAppData%\Microsoft\Windows\Temporary Internet Files\*

// 2. Cookie
%AppData%\Microsoft\Windows\Cookies\*
%LocalAppData%\Microsoft\Windows\INetCookies\*

// 3. 历史记录
%LocalAppData%\Microsoft\Windows\History\*
%LocalAppData%\Microsoft\Windows\WebCache\WebCacheV*.dat

// 4. 表单数据 (存储在注册表)
HKEY_CURRENT_USER\Software\Microsoft\Internet Explorer\IntelliForms\Storage2
```

**使用 Windows API:**

```csharp
// 使用 InetCpl.cpl 清理
[DllImport("InetCpl.cpl", SetLastError = true, CharSet = CharSet.Auto)]
private static extern void ClearMyTracksByProcess(
    uint dwFlags,
    IntPtr hwnd,
    IntPtr lpvReserved,
    IntPtr lpvReserved2);

// 清理标志
const uint CLEAR_HISTORY = 0x01;
const uint CLEAR_COOKIES = 0x02;
const uint CLEAR_CACHE = 0x08;
const uint CLEAR_FORM_DATA = 0x10;
const uint CLEAR_PASSWORDS = 0x20;
```

---

## 📊 清理选项 UI 设计

### 浏览器清理选项

```
┌─────────────────────────────────────────┐
│ 浏览器清理 (3/6 启用)                   │
│                                         │
│ ☑ Google Chrome                         │
│   ┌─────────────────────────────────┐   │
│   │ ☑ 互联网缓存      ~500MB        │   │
│   │ ☑ Cookie          ~5MB          │   │
│   │ ☑ 浏览历史        ~10MB         │   │
│   │ ☑ 下载历史        ~1MB          │   │
│   │ ☑ 表单数据        ~2MB          │   │
│   │ ☐ 密码 ⚠️         ~1MB          │   │
│   │ ☑ 会话            ~5MB          │   │
│   │ ☑ 站点数据        ~50MB         │   │
│   └─────────────────────────────────┘   │
│   [全选] [全不选] [仅缓存]             │
│                                         │
│ ☑ Microsoft Edge                        │
│   [展开选项...]                         │
│                                         │
│ ☐ Firefox                               │
│   [展开选项...]                         │
│                                         │
└─────────────────────────────────────────┘
```

---

## 🛡️ 安全注意事项

### 1. 进程检测

```csharp
// 必须在浏览器关闭时清理
private bool IsBrowserSafeToClean(string browserName)
{
    var processes = new[] { browserName, $"{browserName}.exe" };
    return !processes.Any(p => 
        Process.GetProcessesByName(p).Length > 0);
}
```

### 2. 数据库锁定

```csharp
// SQLite 数据库可能被锁定
private async Task<bool> TryCleanDatabaseAsync(string dbPath)
{
    try
    {
        using var connection = new SqliteConnection($"Data Source={dbPath}");
        await connection.OpenAsync();
        // 执行清理
        return true;
    }
    catch (SqliteException ex) when (ex.SqliteErrorCode == 5) // SQLITE_BUSY
    {
        _logger.LogWarning("数据库被锁定: {Path}", dbPath);
        return false;
    }
}
```

### 3. 用户配置文件

```csharp
// 支持多个用户配置文件
private IEnumerable<string> GetChromeProfiles(string userDataPath)
{
    yield return Path.Combine(userDataPath, "Default");
    
    // Profile 1, Profile 2, etc.
    var profileDirs = Directory.GetDirectories(userDataPath, "Profile *");
    foreach (var dir in profileDirs)
    {
        yield return dir;
    }
}
```

### 4. 密码清理警告

```csharp
// 密码清理需要特别警告
if (options.IncludePasswords)
{
    var confirmed = await _dialogService.ShowConfirmationAsync(
        "警告",
        "您确定要清理保存的密码吗？此操作不可恢复！",
        "清理密码",
        "取消");
        
    if (!confirmed)
    {
        options.IncludePasswords = false;
    }
}
```

---

## 🔧 通用浏览器插件基类

```csharp
public abstract class BaseBrowserPlugin : BaseCleanerPlugin
{
    protected abstract string BrowserName { get; }
    protected abstract string UserDataPath { get; }
    protected abstract string ProcessName { get; }

    protected bool IsBrowserRunning()
    {
        return Process.GetProcessesByName(ProcessName).Length > 0;
    }

    protected async Task<long> CalculateDirectorySizeAsync(
        string path, 
        CancellationToken ct)
    {
        if (!Directory.Exists(path))
            return 0;

        var files = Directory.GetFiles(path, "*", SearchOption.AllDirectories);
        long totalSize = 0;

        foreach (var file in files)
        {
            if (ct.IsCancellationRequested)
                break;

            try
            {
                totalSize += new FileInfo(file).Length;
            }
            catch
            {
                // 忽略无法访问的文件
            }
        }

        return totalSize;
    }

    protected CleanItem CreateCacheItem(string path, long size)
    {
        return new CleanItem
        {
            Path = path,
            Size = size,
            Type = CleanItemType.Directory,
            Category = $"{BrowserName} 缓存",
            Description = "浏览器缓存文件",
            Risk = RiskLevel.Low
        };
    }
}
```

---

## 📈 实现优先级

### 第一阶段
1. ✅ ChromePlugin (Chrome + Edge Chromium)
2. ✅ FirefoxPlugin

### 第二阶段
3. BravePlugin (基于 ChromePlugin)
4. OperaPlugin (基于 ChromePlugin)
5. IE11Plugin

### 第三阶段
6. 其他 Chromium 系浏览器
7. 其他小众浏览器

---

**最后更新**: 2025-11-26
