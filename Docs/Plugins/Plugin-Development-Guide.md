# 插件开发指南

> 版本: v2.0.0 | 日期: 2024-12-04
> 
> **重要更新**: 本版本基于 ADR-001: 插件完全自治原则，ScanAsync 现在返回 `PluginScanResult`

## ⚠️ 核心架构原则

### 插件完全自治（ADR-001）

根据 CleanTools 的架构决策，**插件完全自治**：

1. ✅ **插件决定扫描什么** - 不需要UI层告诉你
2. ✅ **插件决定如何分组** - 通过 `PluginScanResult` 返回结构化结果
3. ✅ **插件决定如何显示** - 提供显示名称、图标、描述
4. ✅ **插件根据通用参数调整行为** - 使用 `ScanOptions` 中的 `ScanMode` 等通用参数

### ScanOptions 使用规范

`ScanOptions` 只包含**通用参数**，不包含插件特定的开关：

```csharp
// ✅ ScanOptions 包含的通用参数
public class ScanOptions
{
    public ScanMode ScanMode { get; set; }           // Quick/Deep/Custom
    public long MinFileSize { get; set; }            // 文件大小过滤
    public long MaxFileSize { get; set; }
    public DateTime? ModifiedAfter { get; set; }     // 时间过滤
    public int MaxDepth { get; set; }                // 深度限制
    public List<string> SelectedModuleIds { get; set; }  // 选中的插件ID
}
```

**插件如何使用这些参数**：

```csharp
public async Task<PluginScanResult> ScanAsync(ScanOptions options, ...)
{
    var items = new List<CleanItem>();
    
    // 根据 ScanMode 决定扫描深度
    if (options.ScanMode == ScanMode.Quick)
    {
        // 快速扫描：只扫描常用位置
        items = await QuickScanAsync();
    }
    else if (options.ScanMode == ScanMode.Deep)
    {
        // 深度扫描：扫描所有可能位置
        items = await DeepScanAsync();
    }
    
    // 应用文件大小过滤
    if (options.MinFileSize > 0)
    {
        items = items.Where(i => i.Size >= options.MinFileSize).ToList();
    }
    
    // 返回结构化结果
    return new PluginScanResult
    {
        PluginId = Info.Id,
        DisplayName = Info.Name,
        Success = true,
        Groups = new List<ScanResultGroup>
        {
            new() { Name = "缓存文件", Items = items }
        }
    };
}
```

详见 `Docs/Architecture/ADR-001-PLUGIN-AUTONOMY.md`

---

## 🎯 快速开始

### 1. 创建插件项目

```bash
# 创建类库项目
dotnet new classlib -n CleanTools.Plugins.MyPlugin -f net8.0

# 添加 SDK 引用
dotnet add package CleanTools.SDK
```

### 2. 实现插件类

```csharp
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;

namespace CleanTools.Plugins.MyPlugin
{
    /// <summary>
    /// 我的自定义清理插件
    /// </summary>
    [CleanerPlugin(
        Id = "my-company-my-plugin",
        Name = "我的清理插件",
        Description = "清理特定软件的缓存",
        Author = "My Company",
        Version = "1.0.0",
        Category = "第三方插件")]
    public class MyPlugin : BaseCleanerPlugin
    {
        public MyPlugin(IPluginContext context) : base(context) { }

        public override async Task<PluginScanResult> ScanAsync(
            ScanOptions options,
            IProgress<ScanProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var items = new List<CleanItem>();
            
            try
            {
                // 插件自己决定扫描什么
                var targetPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MyApp");

                if (Directory.Exists(targetPath))
                {
                    var files = Directory.GetFiles(targetPath, "*.cache", 
                        SearchOption.AllDirectories);
                    
                    foreach (var file in files)
                    {
                        var info = new FileInfo(file);
                        items.Add(new CleanItem
                        {
                            PluginId = Info.Id,
                            Path = file,
                            Size = info.Length,
                            Type = CleanItemType.File,
                            Category = "缓存文件",
                            Risk = RiskLevel.Low
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"扫描失败: {ex.Message}");
                return new PluginScanResult
                {
                    PluginId = Info.Id,
                    DisplayName = Info.Name,
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }

            // 返回结构化结果
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Success = true,
                Groups = new List<ScanResultGroup>
                {
                    new() 
                    { 
                        Name = "MyApp 缓存文件", 
                        Description = "MyApp 应用程序缓存",
                        Items = items 
                    }
                }
            };
        }

        public override async Task<CleanResult> CleanAsync(
            IEnumerable<CleanItem> items,
            CleanOptions options,
            IProgress<CleanProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var result = new CleanResult();
            var itemList = items.ToList();
            var totalSize = itemList.Sum(x => x.Size);
            var deletedSize = 0L;

            for (int i = 0; i < itemList.Count; i++)
            {
                var item = itemList[i];
                
                try
                {
                    File.Delete(item.Path);
                    deletedSize += item.Size;
                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    Logger.LogError($"删除失败 {item.Path}: {ex.Message}");
                    result.FailureCount++;
                }

                // 报告进度
                progress?.Report(new CleanProgress
                {
                    Current = i + 1,
                    Total = itemList.Count,
                    CurrentFile = item.Path,
                    BytesDeleted = deletedSize
                });
            }

            result.TotalBytesDeleted = deletedSize;
            return result;
        }
    }
}
```

### 3. 创建 plugin.json

```json
{
  "id": "my-company-my-plugin",
  "name": "我的清理插件",
  "version": "1.0.0",
  "author": "My Company",
  "description": "清理特定软件的缓存和临时文件",
  "category": "第三方插件",
  "entryPoint": "CleanTools.Plugins.MyPlugin.MyPlugin",
  "dependencies": [
    "CleanTools.SDK >= 1.0.0"
  ],
  "permissions": [
    "FileSystem.Read",
    "FileSystem.Write"
  ],
  "homepage": "https://mycompany.com/plugins/my-plugin",
  "license": "MIT",
  "minCleanToolsVersion": "1.0.0"
}
```

### 4. 打包和发布

```bash
# 编译
dotnet build -c Release

# 创建插件目录
mkdir -p plugins/MyPlugin

# 复制文件
cp bin/Release/net8.0/CleanTools.Plugins.MyPlugin.dll plugins/MyPlugin/
cp plugin.json plugins/MyPlugin/
cp README.md plugins/MyPlugin/

# 用户将 MyPlugin 目录放到 CleanTools 的 plugins/ 目录下
```

---

## 📚 完整 API 参考

### BaseCleanerPlugin 基类

```csharp
public abstract class BaseCleanerPlugin : ICleanerPlugin
{
    // 属性
    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public string Author { get; }
    public string Version { get; }
    public IPluginContext Context { get; }
    public ILogger Logger { get; }

    // 必须实现的方法
    public abstract Task<ScanResult> ScanAsync(
        CancellationToken cancellationToken = default);
    
    public abstract Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    // 可选的生命周期方法
    public virtual Task OnLoadAsync() { }
    public virtual Task OnUnloadAsync() { }
    public virtual Task OnEnableAsync() { }
    public virtual Task OnDisableAsync() { }
}
```

### 数据模型

#### ScanResult
```csharp
public class ScanResult
{
    public List<CleanItem> Items { get; set; }
    public long TotalSize { get; set; }
    public int FileCount { get; set; }
    
    public void AddFile(CleanItem item) { }
    public void AddFiles(IEnumerable<CleanItem> items) { }
}
```

#### CleanItem
```csharp
public class CleanItem
{
    public string Path { get; set; }
    public long Size { get; set; }
    public string Category { get; set; }
    public RiskLevel RiskLevel { get; set; }
    public DateTime ModifiedTime { get; set; }
}
```

#### CleanResult
```csharp
public class CleanResult
{
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public long TotalBytesDeleted { get; set; }
    public List<string> Errors { get; set; }
}
```

#### CleanProgress
```csharp
public class CleanProgress
{
    public int Current { get; set; }
    public int Total { get; set; }
    public string CurrentFile { get; set; }
    public long BytesDeleted { get; set; }
}
```

---

## 🛠️ 最佳实践

### 1. 错误处理
```csharp
try
{
    // 你的代码
}
catch (UnauthorizedAccessException ex)
{
    Logger.LogWarning($"访问被拒绝: {ex.Message}");
    // 继续处理其他文件
}
catch (Exception ex)
{
    Logger.LogError($"意外错误: {ex.Message}");
    // 记录错误但不中断
}
```

### 2. 性能优化
```csharp
// ✅ 好 - 使用异步操作
public override async Task<ScanResult> ScanAsync(...)
{
    var tasks = directories.Select(async dir => 
        await ScanDirectoryAsync(dir));
    await Task.WhenAll(tasks);
}

// ❌ 差 - 阻塞操作
foreach (var dir in directories)
{
    ScanDirectory(dir); // 同步，很慢
}
```

### 3. 日志记录
```csharp
Logger.LogInformation("开始扫描...");
Logger.LogDebug($"扫描目录: {path}");
Logger.LogWarning($"跳过文件: {file}");
Logger.LogError($"扫描失败: {ex.Message}");
```

### 4. 权限检查
```csharp
// 在 plugin.json 中声明权限
"permissions": [
    "FileSystem.Read",
    "FileSystem.Write",
    "Registry.Read"
]

// 在代码中检查权限
if (!Context.HasPermission("FileSystem.Write"))
{
    throw new UnauthorizedAccessException("没有文件写入权限");
}
```

### 5. 取消令牌支持
```csharp
public override async Task<ScanResult> ScanAsync(
    CancellationToken cancellationToken = default)
{
    foreach (var file in files)
    {
        // 检查取消请求
        cancellationToken.ThrowIfCancellationRequested();
        
        // 处理文件
        await ProcessFileAsync(file);
    }
}
```

---

## 📋 检查清单

发布插件前，请检查：

- [ ] 插件类继承自 `BaseCleanerPlugin`
- [ ] 实现了 `ScanAsync` 和 `CleanAsync` 方法
- [ ] 创建了 `plugin.json` 清单文件
- [ ] 声明了所有需要的权限
- [ ] 添加了适当的错误处理
- [ ] 编写了 README.md 文档
- [ ] 测试了扫描和清理功能
- [ ] 测试了取消操作
- [ ] 测试了异常情况

---

## 🧪 测试插件

### 单元测试示例

```csharp
[TestClass]
public class MyPluginTests
{
    private MyPlugin _plugin;

    [TestInitialize]
    public void Setup()
    {
        var context = new MockPluginContext();
        _plugin = new MyPlugin(context);
    }

    [TestMethod]
    public async Task ScanAsync_ShouldFindCacheFiles()
    {
        // Arrange
        var testDir = Path.Combine(Path.GetTempPath(), "TestApp");
        Directory.CreateDirectory(testDir);
        File.WriteAllText(Path.Combine(testDir, "cache.tmp"), "test");

        // Act
        var result = await _plugin.ScanAsync();

        // Assert
        Assert.IsTrue(result.Items.Count > 0);
        Assert.IsTrue(result.TotalSize > 0);
    }

    [TestMethod]
    public async Task CleanAsync_ShouldDeleteFiles()
    {
        // Arrange
        var items = new List<CleanItem>
        {
            new CleanItem { Path = "test.tmp", Size = 100 }
        };

        // Act
        var result = await _plugin.CleanAsync(items, new CleanOptions());

        // Assert
        Assert.AreEqual(1, result.SuccessCount);
    }
}
```

---

## 📞 获取帮助

- 📖 查看 API 文档: `Docs/Plugins/API-Reference.md`
- 💬 提问: 在 GitHub Issues 中提问
- 🐛 报告 Bug: 提交 Bug 报告
- 💡 功能建议: 提交功能请求

---

**机帅不出BUG！** 💪
