# 插件开发快速入门

本指南将帮助你创建第一个 CleanTools 插件。

## 环境准备

### 必需工具
- .NET 8.0 SDK
- Visual Studio 2022 或 VS Code
- CleanTools.SDK NuGet 包

### 创建项目

```bash
# 创建新的类库项目
dotnet new classlib -n MyCleanerPlugin -f net8.0

# 添加 SDK 引用
cd MyCleanerPlugin
dotnet add reference ../CleanTools.SDK/CleanTools.SDK.csproj
```

## 创建第一个插件

### 1. 创建 plugin.json

在项目根目录创建 `plugin.json`：

```json
{
  "id": "com.yourname.myplugin",
  "name": "我的清理插件",
  "version": "1.0.0",
  "author": "Your Name",
  "description": "这是我的第一个清理插件",
  "category": "cleaner",
  "source": "Community",
  "assembly": {
    "main": "MyCleanerPlugin.dll",
    "entryClass": "MyCleanerPlugin.MyPlugin"
  },
  "compatibility": {
    "minHostVersion": "1.0.0"
  }
}
```

### 2. 实现插件类

```csharp
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Models;

namespace MyCleanerPlugin;

public class MyPlugin : BaseCleanerPlugin
{
    public override PluginInfo Info => new()
    {
        Id = "com.yourname.myplugin",
        Name = "我的清理插件",
        Description = "这是我的第一个清理插件",
        Version = new Version(1, 0, 0),
        Author = "Your Name",
        Category = "cleaner"
    };

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var items = new List<CleanItem>();
        
        // 扫描逻辑
        var tempPath = Path.GetTempPath();
        var files = Directory.GetFiles(tempPath, "*.tmp");
        
        foreach (var file in files)
        {
            if (cancellationToken.IsCancellationRequested) break;
            
            var info = new FileInfo(file);
            items.Add(new CleanItem
            {
                Path = file,
                Name = info.Name,
                Size = info.Length,
                Type = CleanItemType.File
            });
        }

        return new PluginScanResult
        {
            PluginId = Info.Id,
            Success = true,
            Items = items
        };
    }

    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var cleaned = 0;
        var freedSpace = 0L;

        foreach (var item in items)
        {
            if (cancellationToken.IsCancellationRequested) break;
            
            try
            {
                if (File.Exists(item.Path))
                {
                    File.Delete(item.Path);
                    cleaned++;
                    freedSpace += item.Size;
                }
            }
            catch (Exception ex)
            {
                Context?.Logger.LogWarning(ex, "删除文件失败: {Path}", item.Path);
            }
        }

        return new CleanResult
        {
            Success = true,
            CleanedItems = cleaned,
            FreedSpace = freedSpace
        };
    }
}
```

### 3. 配置项目文件

编辑 `.csproj` 文件：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <None Update="plugin.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
  </ItemGroup>
</Project>
```

## 编译和部署

### 编译

```bash
dotnet build -c Release
```

### 部署

将编译输出复制到 CleanTools 的插件目录：

- **社区插件**: `plugins/Community/MyCleanerPlugin/`
- **官方插件**: `plugins/Official/MyCleanerPlugin/`

目录结构：
```
plugins/Community/MyCleanerPlugin/
├── MyCleanerPlugin.dll
├── plugin.json
└── (其他依赖)
```

## 调试

### 开发模式

在 DEBUG 模式下，CleanTools 会自动监视插件目录的变化并触发热重载。

### 日志

使用 `Context.Logger` 记录日志：

```csharp
Context?.Logger.LogInformation("扫描开始");
Context?.Logger.LogWarning("警告信息");
Context?.Logger.LogError(ex, "错误信息");
```

## 下一步

- 阅读 [API 参考](API-Reference.md) 了解完整 API
- 阅读 [plugin.json 规范](Plugin-Manifest.md) 了解配置选项
- 阅读 [最佳实践](Best-Practices.md) 了解开发建议
