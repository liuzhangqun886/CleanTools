# 插件开发快速开始

> 版本: v1.1.0 | 日期: 2025-12-10 | 预计时间: 15 分钟

## 🚀 5 分钟创建你的第一个插件

### 推荐方式：使用 ExamplePlugin 模板

最快的方式是复制社区插件模板：

```bash
# 复制模板
cp -r plugins/Community/ExamplePlugin plugins/Community/MyPlugin

# 进入目录
cd plugins/Community/MyPlugin

# 编译测试
dotnet build
```

然后修改以下文件：
1. `plugin.json` - 修改 id、name、author 等
2. `ExampleCleanerPlugin.cs` - 重命名类并修改 Info 属性
3. `MyPlugin.csproj` - 修改 RootNamespace 和 AssemblyName

详细说明请参考 [ExamplePlugin README](../../plugins/Community/ExamplePlugin/README.md)

### 手动创建方式

如果你想从头开始：

```bash
# 创建目录
mkdir plugins/Community/MyPlugin
cd plugins/Community/MyPlugin

# 创建项目文件（参考 ExamplePlugin.csproj）
```

### 步骤 2: 创建插件类

创建文件 `HelloCleaner.cs`:

```csharp
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Models;
using CleanTools.SDK.Enums;

namespace CleanTools.Plugins.HelloCleaner
{
    [CleanerPlugin(
        Id = "hello-cleaner",
        Name = "Hello 清理器",
        Description = "我的第一个清理插件",
        Author = "Your Name",
        Version = "1.0.0",
        Category = "示例插件")]
    public class HelloCleaner : BaseCleanerPlugin
    {
        public HelloCleaner(IPluginContext context) : base(context) { }

        public override async Task<ScanResult> ScanAsync(
            CancellationToken cancellationToken = default)
        {
            var result = new ScanResult();
            
            try
            {
                Logger.LogInformation("开始扫描...");
                
                // 扫描 %TEMP% 目录
                var tempPath = Path.GetTempPath();
                var files = Directory.GetFiles(tempPath, "*.tmp", 
                    SearchOption.TopDirectoryOnly);

                foreach (var file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    var info = new FileInfo(file);
                    result.AddFile(new CleanItem
                    {
                        Path = file,
                        Size = info.Length,
                        Category = "临时文件",
                        RiskLevel = RiskLevel.Low,
                        ModifiedTime = info.LastWriteTime
                    });
                }

                Logger.LogInformation($"扫描完成，找到 {result.FileCount} 个文件");
            }
            catch (OperationCanceledException)
            {
                Logger.LogWarning("扫描被取消");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "扫描失败");
            }

            return result;
        }

        public override async Task<CleanResult> CleanAsync(
            IEnumerable<CleanItem> items,
            CleanOptions options,
            IProgress<CleanProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var result = new CleanResult();
            var itemList = items.ToList();

            for (int i = 0; i < itemList.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                var item = itemList[i];
                
                try
                {
                    File.Delete(item.Path);
                    result.SuccessCount++;
                    result.TotalBytesDeleted += item.Size;
                    
                    Logger.LogDebug($"已删除: {item.Path}");
                }
                catch (Exception ex)
                {
                    result.FailureCount++;
                    result.Errors.Add($"{item.Path}: {ex.Message}");
                    Logger.LogWarning($"删除失败: {item.Path}");
                }

                // 报告进度
                progress?.Report(new CleanProgress
                {
                    Current = i + 1,
                    Total = itemList.Count,
                    CurrentFile = item.Path,
                    BytesDeleted = result.TotalBytesDeleted
                });
            }

            return result;
        }
    }
}
```

### 步骤 3: 创建 plugin.json

在项目根目录创建 `plugin.json`:

```json
{
  "id": "hello-cleaner",
  "name": "Hello 清理器",
  "version": "1.0.0",
  "author": "Your Name",
  "description": "我的第一个清理插件示例",
  "category": "示例插件",
  "entryPoint": "CleanTools.Plugins.HelloCleaner.HelloCleaner",
  "dependencies": [
    "CleanTools.SDK >= 1.0.0"
  ],
  "permissions": [
    "FileSystem.Read",
    "FileSystem.Write"
  ],
  "homepage": "https://github.com/yourname/hello-cleaner",
  "license": "MIT",
  "minCleanToolsVersion": "1.0.0"
}
```

### 步骤 4: 编译和打包

```bash
# 编译
dotnet build -c Release

# 创建插件目录
mkdir -p ../../../plugins/HelloCleaner

# 复制文件
cp bin/Release/net8.0/CleanTools.Plugins.HelloCleaner.dll ../../../plugins/HelloCleaner/
cp plugin.json ../../../plugins/HelloCleaner/
```

### 步骤 5: 测试

1. 启动 CleanTools
2. 打开"插件管理"页面
3. 你应该看到"Hello 清理器"已加载
4. 打开"系统扫描"页面
5. 选择"Hello 清理器"并点击"开始扫描"

---

## 📋 完整示例：WeChat 清理插件

### 项目结构

```
CleanTools.Plugins.WeChatCleaner/
├── WeChatCleaner.cs
├── plugin.json
├── README.md
└── CleanTools.Plugins.WeChatCleaner.csproj
```

### 实现代码

```csharp
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Models;
using CleanTools.SDK.Enums;

namespace CleanTools.Plugins.WeChatCleaner
{
    [CleanerPlugin(
        Id = "wechat-cleaner",
        Name = "WeChat 清理器",
        Description = "清理 WeChat 的缓存和临时文件",
        Author = "CleanTools Team",
        Version = "1.0.0",
        Category = "软件清理")]
    public class WeChatCleaner : BaseCleanerPlugin
    {
        private readonly string[] _targetPaths = new[]
        {
            "WeChat Files",
            "WeChat Cache",
            "WeChat Temp"
        };

        public WeChatCleaner(IPluginContext context) : base(context) { }

        public override async Task<ScanResult> ScanAsync(
            CancellationToken cancellationToken = default)
        {
            var result = new ScanResult();
            var appDataPath = GetAppDataPath("Tencent");

            if (!Directory.Exists(appDataPath))
            {
                Logger.LogInformation("WeChat 未安装");
                return result;
            }

            try
            {
                foreach (var targetPath in _targetPaths)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    var fullPath = Path.Combine(appDataPath, targetPath);
                    if (Directory.Exists(fullPath))
                    {
                        await ScanDirectoryAsync(fullPath, result, cancellationToken);
                    }
                }

                Logger.LogInformation($"扫描完成: {result.FileCount} 个文件, {result.TotalSize} 字节");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "扫描失败");
            }

            return result;
        }

        public override async Task<CleanResult> CleanAsync(
            IEnumerable<CleanItem> items,
            CleanOptions options,
            IProgress<CleanProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var result = new CleanResult();
            var itemList = items.ToList();

            for (int i = 0; i < itemList.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                var item = itemList[i];
                
                try
                {
                    if (File.Exists(item.Path))
                    {
                        File.Delete(item.Path);
                    }
                    else if (Directory.Exists(item.Path))
                    {
                        Directory.Delete(item.Path, true);
                    }

                    result.SuccessCount++;
                    result.TotalBytesDeleted += item.Size;
                }
                catch (Exception ex)
                {
                    result.FailureCount++;
                    result.Errors.Add($"{item.Path}: {ex.Message}");
                }

                progress?.Report(new CleanProgress
                {
                    Current = i + 1,
                    Total = itemList.Count,
                    CurrentFile = item.Path,
                    BytesDeleted = result.TotalBytesDeleted
                });
            }

            return result;
        }

        private async Task ScanDirectoryAsync(
            string directoryPath,
            ScanResult result,
            CancellationToken cancellationToken)
        {
            try
            {
                var files = Directory.GetFiles(directoryPath, "*", 
                    SearchOption.AllDirectories);

                foreach (var file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    var info = new FileInfo(file);
                    result.AddFile(new CleanItem
                    {
                        Path = file,
                        Size = info.Length,
                        Category = "WeChat 缓存",
                        RiskLevel = RiskLevel.Low,
                        ModifiedTime = info.LastWriteTime
                    });
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Logger.LogWarning($"访问被拒绝: {directoryPath}");
            }
        }
    }
}
```

---

## 🧪 测试你的插件

### 单元测试

```csharp
using Microsoft.VisualStudio.TestTools.UnitTesting;
using CleanTools.Plugins.HelloCleaner;

[TestClass]
public class HelloCleanerTests
{
    private HelloCleaner _cleaner;

    [TestInitialize]
    public void Setup()
    {
        var context = new MockPluginContext();
        _cleaner = new HelloCleaner(context);
    }

    [TestMethod]
    public async Task ScanAsync_ShouldReturnResults()
    {
        // Act
        var result = await _cleaner.ScanAsync();

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.FileCount >= 0);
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
        var result = await _cleaner.CleanAsync(items, new CleanOptions());

        // Assert
        Assert.IsNotNull(result);
    }
}
```

---

## 📦 发布到插件市场

1. 在 GitHub 创建仓库
2. 上传你的插件代码
3. 创建 Release
4. 提交到 CleanTools 插件市场

---

## 🆘 常见问题

### Q: 如何访问应用配置？
A: 使用 `Context.Config` 获取配置信息。

### Q: 如何记录日志？
A: 使用 `Logger.LogInformation()`, `Logger.LogError()` 等方法。

### Q: 如何处理权限问题？
A: 在 `plugin.json` 中声明权限，使用 `Context.HasPermission()` 检查。

### Q: 如何支持取消操作？
A: 在循环中检查 `cancellationToken.ThrowIfCancellationRequested()`。

---

---

## 📦 插件目录结构

社区插件应放在 `plugins/Community/` 目录下：

```
plugins/
├── Official/           # 官方示例插件
│   ├── OfficeClean/
│   └── WpsClean/
└── Community/          # 社区插件（你的插件放这里）
    ├── ExamplePlugin/  # 模板
    └── MyPlugin/       # 你的插件
```

---

**现在就开始创建你的第一个插件吧！** 🚀

机帅不出BUG！💪
