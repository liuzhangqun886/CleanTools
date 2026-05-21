# 软件清理插件规范

> 版本: v1.0.0 | 最后更新: 2025-11-26 | 参考: CCleaner

## 📋 插件列表

### 1. WeChatPlugin - 微信

**清理目标:**
```
%Documents%\WeChat Files\{wxid}\
├── FileStorage\Cache\*           - 文件缓存
├── Data\Temp\*                   - 临时文件
├── Video\*                       - 视频缓存
├── Image\*                       - 图片缓存 (可选)
└── Attachment\Temp\*             - 附件临时文件
```

**风险等级:** 低-中
**预计收益:** 1GB - 20GB

**实现要点:**
```csharp
// 微信安装路径检测
var wechatPath = Registry.GetValue(
    @"HKEY_CURRENT_USER\Software\Tencent\WeChat",
    "InstallPath",
    null) as string;

// 用户数据路径
var documentsPath = Environment.GetFolderPath(
    Environment.SpecialFolder.MyDocuments);
var wechatFilesPath = Path.Combine(documentsPath, "WeChat Files");

// 清理选项
- ☑ 文件缓存 (安全)
- ☑ 临时文件 (安全)
- ☑ 视频缓存 (安全)
- ☐ 图片缓存 (可能需要保留)
- ☐ 聊天记录 (危险，默认不清理)
```

---

### 2. QQPlugin - QQ

**清理目标:**
```
%AppData%\Tencent\QQ\{QQ号}\
├── Temp\*                        - 临时文件
├── Image\*                       - 图片缓存
├── FileRecv\*                    - 接收文件缓存
└── CustomFace\*                  - 自定义表情缓存

%Documents%\Tencent Files\{QQ号}\
├── FileRecv\*                    - 接收的文件
├── Image\*                       - 图片
└── Video\*                       - 视频
```

**风险等级:** 低-中
**预计收益:** 500MB - 10GB

**实现要点:**
```csharp
// QQ 安装路径
var qqPath = Registry.GetValue(
    @"HKEY_LOCAL_MACHINE\SOFTWARE\Tencent\QQ",
    "Install",
    null) as string;

// 清理选项
- ☑ 临时文件
- ☑ 图片缓存
- ☐ 接收的文件 (用户可能需要)
- ☐ 聊天记录 (危险)
```

---

### 3. VSCodePlugin - Visual Studio Code

**清理目标:**
```
%AppData%\Code\
├── Cache\*                       - 应用缓存
├── CachedData\*                  - 缓存数据
├── logs\*                        - 日志文件
├── CachedExtensions\*            - 扩展缓存
└── User\workspaceStorage\*\*     - 工作区缓存

%UserProfile%\.vscode\
└── extensions\*\*                - 扩展缓存
```

**风险等级:** 低
**预计收益:** 100MB - 2GB

**实现要点:**
```csharp
var appDataPath = Environment.GetFolderPath(
    Environment.SpecialFolder.ApplicationData);
var vscodePath = Path.Combine(appDataPath, "Code");

// 清理选项
- ☑ 应用缓存
- ☑ 日志文件 (保留最近7天)
- ☑ 扩展缓存
- ☐ 工作区缓存 (可能包含用户数据)
```

---

### 4. OfficePlugin - Microsoft Office

**清理目标:**
```
%LocalAppData%\Microsoft\Office\
├── 16.0\OfficeFileCache\*        - 文件缓存
└── UnsavedFiles\*                - 未保存文件

%AppData%\Microsoft\Office\
└── Recent\*                      - 最近文档列表

%Temp%\
├── Word*.tmp                     - Word 临时文件
├── Excel*.tmp                    - Excel 临时文件
└── PowerPoint*.tmp               - PowerPoint 临时文件
```

**风险等级:** 低
**预计收益:** 100MB - 1GB

**实现要点:**
```csharp
// Office 版本检测
var officeVersions = new[] { "16.0", "15.0", "14.0" }; // 2016+, 2013, 2010

// 清理选项
- ☑ 文件缓存
- ☑ 临时文件
- ☐ 最近文档列表 (用户可能需要)
- ☐ 未保存文件 (危险)
```

---

### 5. AdobePlugin - Adobe 系列

**清理目标:**
```
%LocalAppData%\Adobe\
├── Acrobat\*\Cache\*             - Acrobat 缓存
├── Photoshop\*\*\Temp\*          - Photoshop 临时文件
└── Common\Media Cache Files\*    - 媒体缓存

%AppData%\Adobe\
└── Common\Media Cache\*          - 媒体缓存
```

**风险等级:** 低
**预计收益:** 500MB - 10GB

**实现要点:**
```csharp
// Adobe 产品众多，需要分别处理
var adobeProducts = new[]
{
    "Acrobat",
    "Photoshop",
    "Premiere Pro",
    "After Effects",
    "Illustrator"
};

// 清理选项
- ☑ 应用缓存
- ☑ 媒体缓存
- ☑ 临时文件
- ☐ 预设和设置 (用户配置)
```

---

### 6. SteamPlugin - Steam

**清理目标:**
```
{Steam安装目录}\
├── appcache\*                    - 应用缓存
├── depotcache\*                  - 下载缓存
├── logs\*                        - 日志文件
└── shadercache\*                 - 着色器缓存

%LocalAppData%\Steam\
└── htmlcache\*                   - HTML 缓存
```

**风险等级:** 低
**预计收益:** 1GB - 20GB

**实现要点:**
```csharp
// Steam 安装路径检测
var steamPath = Registry.GetValue(
    @"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam",
    "InstallPath",
    null) as string;

// 清理选项
- ☑ 下载缓存 (安全，会重新下载)
- ☑ 着色器缓存 (安全，会重新生成)
- ☑ 日志文件
- ☐ 应用缓存 (可能影响启动速度)
```

---

### 7. SpotifyPlugin - Spotify

**清理目标:**
```
%AppData%\Spotify\
├── Data\*                        - 数据缓存
├── PersistentCache\*             - 持久化缓存
└── Browser\Cache\*               - 浏览器缓存

%LocalAppData%\Spotify\
└── Storage\*                     - 存储缓存
```

**风险等级:** 低
**预计收益:** 500MB - 5GB

**实现要点:**
```csharp
// Spotify 使用 Chromium 内核
// 缓存结构类似浏览器

// 清理选项
- ☑ 音乐缓存
- ☑ 图片缓存
- ☑ 浏览器缓存
- ☐ 离线音乐 (用户下载的)
```

---

### 8. DiscordPlugin - Discord

**清理目标:**
```
%AppData%\discord\
├── Cache\*                       - 应用缓存
├── Code Cache\*                  - 代码缓存
├── GPUCache\*                    - GPU 缓存
└── logs\*                        - 日志文件

%LocalAppData%\Discord\
└── Cache\*                       - 本地缓存
```

**风险等级:** 低
**预计收益:** 100MB - 2GB

**实现要点:**
```csharp
// Discord 也是基于 Electron (Chromium)
// 缓存结构类似

// 清理选项
- ☑ 应用缓存
- ☑ 图片/视频缓存
- ☑ 日志文件
```

---

### 9. CustomDirectoryPlugin - 自定义清理

**功能:** 用户自定义清理规则

详见: [CustomDirectoryClean-Design.md](../UI/CustomDirectoryClean-Design.md)

---

## 🎯 通用软件插件模式

### 基类设计

```csharp
public abstract class BaseSoftwarePlugin : BaseCleanerPlugin
{
    protected abstract string SoftwareName { get; }
    protected abstract string[] ProcessNames { get; }
    
    /// <summary>
    /// 检测软件是否安装
    /// </summary>
    protected abstract bool IsSoftwareInstalled();
    
    /// <summary>
    /// 获取软件安装路径
    /// </summary>
    protected abstract string? GetInstallPath();
    
    /// <summary>
    /// 获取软件数据路径
    /// </summary>
    protected abstract string? GetDataPath();
    
    /// <summary>
    /// 检查软件是否正在运行
    /// </summary>
    protected bool IsSoftwareRunning()
    {
        return ProcessNames.Any(name => 
            Process.GetProcessesByName(name).Length > 0);
    }
    
    public override async Task<ScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        // 1. 检查是否安装
        if (!IsSoftwareInstalled())
        {
            return new ScanResult { Items = new List<CleanItem>() };
        }
        
        // 2. 检查是否运行
        if (IsSoftwareRunning())
        {
            return new ScanResult
            {
                Items = new List<CleanItem>(),
                Warnings = new[] { $"{SoftwareName} 正在运行，请关闭后再清理" }
            };
        }
        
        // 3. 执行扫描
        return await ScanCacheAsync(options, progress, cancellationToken);
    }
    
    protected abstract Task<ScanResult> ScanCacheAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken);
}
```

### 实现示例: WeChatPlugin

```csharp
[CleanerPlugin(
    Id = "wechat",
    Name = "微信",
    Description = "清理微信缓存文件",
    Category = "软件清理")]
public class WeChatPlugin : BaseSoftwarePlugin
{
    protected override string SoftwareName => "微信";
    protected override string[] ProcessNames => new[] { "WeChat", "WeChatApp" };
    
    protected override bool IsSoftwareInstalled()
    {
        var installPath = Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Tencent\WeChat",
            "InstallPath",
            null) as string;
            
        return !string.IsNullOrEmpty(installPath) && 
               Directory.Exists(installPath);
    }
    
    protected override string? GetInstallPath()
    {
        return Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Tencent\WeChat",
            "InstallPath",
            null) as string;
    }
    
    protected override string? GetDataPath()
    {
        var documentsPath = Environment.GetFolderPath(
            Environment.SpecialFolder.MyDocuments);
        return Path.Combine(documentsPath, "WeChat Files");
    }
    
    protected override async Task<ScanResult> ScanCacheAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();
        var dataPath = GetDataPath();
        
        if (string.IsNullOrEmpty(dataPath) || !Directory.Exists(dataPath))
        {
            return new ScanResult { Items = items };
        }
        
        // 扫描所有微信账号
        var wxidDirs = Directory.GetDirectories(dataPath)
            .Where(d => !d.EndsWith("All Users") && !d.EndsWith("Applet"));
        
        foreach (var wxidDir in wxidDirs)
        {
            if (cancellationToken.IsCancellationRequested)
                break;
                
            // 文件缓存
            var cacheDir = Path.Combine(wxidDir, "FileStorage", "Cache");
            if (Directory.Exists(cacheDir))
            {
                var size = await CalculateDirectorySizeAsync(cacheDir, cancellationToken);
                items.Add(new CleanItem
                {
                    Path = cacheDir,
                    Size = size,
                    Type = CleanItemType.Directory,
                    Category = "微信文件缓存",
                    Description = $"账号: {Path.GetFileName(wxidDir)}",
                    Risk = RiskLevel.Low
                });
            }
            
            // 临时文件
            var tempDir = Path.Combine(wxidDir, "Data", "Temp");
            if (Directory.Exists(tempDir))
            {
                var size = await CalculateDirectorySizeAsync(tempDir, cancellationToken);
                items.Add(new CleanItem
                {
                    Path = tempDir,
                    Size = size,
                    Type = CleanItemType.Directory,
                    Category = "微信临时文件",
                    Description = $"账号: {Path.GetFileName(wxidDir)}",
                    Risk = RiskLevel.Low
                });
            }
            
            // 视频缓存
            var videoDir = Path.Combine(wxidDir, "Video");
            if (Directory.Exists(videoDir))
            {
                var size = await CalculateDirectorySizeAsync(videoDir, cancellationToken);
                items.Add(new CleanItem
                {
                    Path = videoDir,
                    Size = size,
                    Type = CleanItemType.Directory,
                    Category = "微信视频缓存",
                    Description = $"账号: {Path.GetFileName(wxidDir)}",
                    Risk = RiskLevel.Medium
                });
            }
        }
        
        return new ScanResult
        {
            Items = items,
            TotalSize = items.Sum(i => i.Size)
        };
    }
}
```

---

## 📊 清理选项 UI 设计

```
┌─────────────────────────────────────────┐
│ 软件清理 (4/9 启用)                     │
│                                         │
│ ☑ 微信                                  │
│   ┌─────────────────────────────────┐   │
│   │ ☑ 文件缓存        ~2GB          │   │
│   │ ☑ 临时文件        ~500MB        │   │
│   │ ☑ 视频缓存        ~5GB          │   │
│   │ ☐ 图片缓存        ~3GB          │   │
│   └─────────────────────────────────┘   │
│                                         │
│ ☑ QQ                                    │
│   [展开选项...] ~1.5GB                  │
│                                         │
│ ☑ Visual Studio Code                   │
│   [展开选项...] ~500MB                  │
│                                         │
│ ☐ Microsoft Office                      │
│   [展开选项...] ~300MB                  │
│                                         │
│ ☐ Adobe 系列                            │
│   [展开选项...] ~8GB                    │
│                                         │
│ ☑ Steam                                 │
│   [展开选项...] ~15GB                   │
│                                         │
│ ☐ Spotify                               │
│   [展开选项...] ~2GB                    │
│                                         │
│ ☐ Discord                               │
│   [展开选项...] ~800MB                  │
│                                         │
│ ☑ 自定义清理 (2 个规则)                │
│   [管理规则...]                         │
│                                         │
└─────────────────────────────────────────┘
```

---

## 🛡️ 安全注意事项

### 1. 进程检测
```csharp
// 必须在软件关闭时清理
protected bool IsSoftwareRunning()
{
    return ProcessNames.Any(name => 
        Process.GetProcessesByName(name).Length > 0);
}
```

### 2. 注册表检测
```csharp
// 检测软件是否安装
protected bool CheckRegistryInstallation(string keyPath, string valueName)
{
    try
    {
        var value = Registry.GetValue(keyPath, valueName, null);
        return value != null;
    }
    catch
    {
        return false;
    }
}
```

### 3. 多账号支持
```csharp
// 某些软件支持多账号
protected IEnumerable<string> GetUserProfiles(string basePath)
{
    if (!Directory.Exists(basePath))
        yield break;
        
    foreach (var dir in Directory.GetDirectories(basePath))
    {
        // 排除系统目录
        var dirName = Path.GetFileName(dir);
        if (!dirName.StartsWith(".") && 
            !dirName.Equals("All Users", StringComparison.OrdinalIgnoreCase))
        {
            yield return dir;
        }
    }
}
```

### 4. 用户数据保护
```csharp
// 某些目录可能包含用户重要数据
protected bool IsUserDataDirectory(string path)
{
    var protectedNames = new[]
    {
        "Documents", "Downloads", "Pictures", 
        "Videos", "Music", "Desktop"
    };
    
    return protectedNames.Any(name => 
        path.Contains(name, StringComparison.OrdinalIgnoreCase));
}
```

---

## 📈 实现优先级

### 第一阶段 (常用软件)
1. ✅ WeChatPlugin
2. ✅ QQPlugin
3. ✅ VSCodePlugin

### 第二阶段 (办公软件)
4. OfficePlugin
5. AdobePlugin

### 第三阶段 (娱乐软件)
6. SteamPlugin
7. SpotifyPlugin
8. DiscordPlugin

### 第四阶段 (扩展)
9. 更多常用软件插件
10. CustomDirectoryPlugin (已完成)

---

**最后更新**: 2025-11-26
