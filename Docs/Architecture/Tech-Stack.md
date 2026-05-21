# CleanTools 技术栈说明

> 版本: v1.0.0 | 最后更新: 2025-11-25

## 📋 目录

- [核心技术栈](#核心技术栈)
- [开发工具](#开发工具)
- [第三方依赖](#第三方依赖)
- [依赖管理](#依赖管理)
- [构建和部署](#构建和部署)

---

## 🎯 核心技术栈

### 运行时和框架

| 技术 | 版本 | 用途 | 说明 |
|------|------|------|------|
| **.NET** | 8.0 | 运行时 | 最新 LTS 版本，性能优异 |
| **C#** | 12.0 | 编程语言 | 最新语言特性 |
| **WPF** | .NET 8 | UI 框架 | Windows 原生 UI |

### 为什么选择 .NET 8？

✅ **性能提升**: 相比 .NET 6 性能提升 20%+  
✅ **长期支持**: LTS 版本，支持到 2026 年  
✅ **新特性**: 原生 AOT、性能改进、新的 API  
✅ **生态成熟**: 丰富的库和工具支持  

---

## 🏗️ 架构组件

### UI 层

#### WPF + MVVM

```xml
<!-- 项目文件 -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

**核心 NuGet 包**:

| 包名 | 版本 | 用途 |
|------|------|------|
| `CommunityToolkit.Mvvm` | 8.2+ | MVVM 框架 |
| `MaterialDesignThemes` | 5.0+ | Material Design UI |
| `HandyControl` | 3.5+ | 现代化控件库（备选） |
| `LiveCharts.Wpf` | 0.9+ | 图表控件 |
| `Ookii.Dialogs.Wpf` | 5.0+ | 现代对话框 |

**选择理由**:
- **CommunityToolkit.Mvvm**: 微软官方 MVVM 工具包，代码生成器减少样板代码
- **MaterialDesignThemes**: 成熟的 Material Design 实现，UI 美观现代
- **LiveCharts**: 强大的图表库，适合磁盘分析可视化

---

### 核心业务层

#### 依赖注入

```csharp
// Microsoft.Extensions.DependencyInjection
services.AddSingleton<IPluginManager, PluginManager>();
services.AddScoped<IScanService, ScanService>();
services.AddTransient<ICleanService, CleanService>();
```

**核心 NuGet 包**:

| 包名 | 版本 | 用途 |
|------|------|------|
| `Microsoft.Extensions.DependencyInjection` | 8.0+ | 依赖注入容器 |
| `Microsoft.Extensions.Logging` | 8.0+ | 日志框架 |
| `Microsoft.Extensions.Configuration` | 8.0+ | 配置管理 |
| `Microsoft.Extensions.Options` | 8.0+ | 选项模式 |

#### 日志

```csharp
// Serilog - 结构化日志
services.AddLogging(builder =>
{
    builder.AddSerilog(new LoggerConfiguration()
        .WriteTo.File("logs/cleantools-.log", rollingInterval: RollingInterval.Day)
        .WriteTo.Console()
        .CreateLogger());
});
```

**推荐日志库**:

| 包名 | 版本 | 优势 |
|------|------|------|
| `Serilog` | 3.1+ | 结构化日志，性能好 |
| `Serilog.Sinks.File` | 5.0+ | 文件输出 |
| `Serilog.Sinks.Console` | 5.0+ | 控制台输出 |

---

### Everything SDK 集成

#### 选项 1: EverythingNet (推荐)

```xml
<PackageReference Include="EverythingNet" Version="1.0.0" />
```

```csharp
using EverythingNet;

var everything = new Everything();
var results = everything.Search("*.tmp");
```

**优势**:
- ✅ 纯 .NET 实现
- ✅ 易于使用
- ✅ 支持异步

#### 选项 2: 手动 P/Invoke

```csharp
[DllImport("Everything64.dll", CharSet = CharSet.Unicode)]
public static extern uint Everything_SetSearchW(string lpSearchString);

[DllImport("Everything64.dll")]
public static extern bool Everything_QueryW(bool bWait);
```

**优势**:
- ✅ 完全控制
- ✅ 无额外依赖
- ✅ 性能最优

**劣势**:
- ❌ 需要手动封装
- ❌ 代码量大

**推荐**: 使用 EverythingNet，如果性能不足再考虑 P/Invoke

---

### 数据序列化

#### JSON 处理

**选项 1: System.Text.Json (推荐)**

```csharp
// .NET 内置，性能最好
var options = new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

var json = JsonSerializer.Serialize(data, options);
var obj = JsonSerializer.Deserialize<T>(json, options);
```

**优势**:
- ✅ 内置，无需额外依赖
- ✅ 性能最好
- ✅ 源生成器支持

**选项 2: Newtonsoft.Json**

```xml
<PackageReference Include="Newtonsoft.Json" Version="13.0+" />
```

**优势**:
- ✅ 功能最全
- ✅ 生态成熟
- ✅ 兼容性好

**推荐**: 优先使用 System.Text.Json，特殊需求才用 Newtonsoft.Json

---

### 插件系统

#### 程序集加载

```csharp
using System.Runtime.Loader;

var context = new AssemblyLoadContext("PluginContext", isCollectible: true);
var assembly = context.LoadFromAssemblyPath(pluginPath);
```

**核心 API**:
- `AssemblyLoadContext`: 程序集隔离
- `MetadataLoadContext`: 元数据读取（不加载代码）

#### 反射

```csharp
var type = assembly.GetTypes()
    .FirstOrDefault(t => typeof(ICleanerPlugin).IsAssignableFrom(t));

var instance = Activator.CreateInstance(type) as ICleanerPlugin;
```

---

### 文件系统操作

#### 核心 API

```csharp
// System.IO
File.Delete(path);
Directory.GetFiles(path);
Path.Combine(basePath, relativePath);

// 回收站
using Microsoft.VisualBasic.FileIO;
FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
```

**NuGet 包**:

| 包名 | 版本 | 用途 |
|------|------|------|
| `Microsoft.VisualBasic` | 10.3+ | 回收站操作 |

---

### 注册表操作

```csharp
using Microsoft.Win32;

var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion");
var value = key.GetValue("ProgramFilesDir");
```

**NuGet 包**:

| 包名 | 版本 | 用途 |
|------|------|------|
| `Microsoft.Win32.Registry` | 5.0+ | 注册表访问 |

---

### 系统信息

```csharp
using System.Management;

var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_LogicalDisk");
foreach (ManagementObject disk in searcher.Get())
{
    var size = disk["Size"];
    var freeSpace = disk["FreeSpace"];
}
```

**NuGet 包**:

| 包名 | 版本 | 用途 |
|------|------|------|
| `System.Management` | 8.0+ | WMI 访问 |

---

## 🧪 测试框架

### 单元测试

**MSTest (推荐)**

```xml
<PackageReference Include="MSTest.TestFramework" Version="3.2+" />
<PackageReference Include="MSTest.TestAdapter" Version="3.2+" />
```

```csharp
[TestClass]
public class ScanServiceTests
{
    [TestMethod]
    public async Task ScanAsync_ShouldReturnResults()
    {
        // Arrange
        var service = new ScanService();
        
        // Act
        var result = await service.ScanAsync();
        
        // Assert
        Assert.IsNotNull(result);
    }
}
```

**备选: xUnit**

```xml
<PackageReference Include="xunit" Version="2.6+" />
<PackageReference Include="xunit.runner.visualstudio" Version="2.5+" />
```

### Mock 框架

**Moq**

```xml
<PackageReference Include="Moq" Version="4.20+" />
```

```csharp
var mock = new Mock<IEverythingService>();
mock.Setup(x => x.SearchAsync(It.IsAny<string>()))
    .ReturnsAsync(new List<SearchResult>());
```

### 代码覆盖率

```xml
<PackageReference Include="coverlet.collector" Version="6.0+" />
```

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

---

## 🛠️ 开发工具

### IDE

| 工具 | 版本 | 推荐度 | 说明 |
|------|------|--------|------|
| **Visual Studio 2022** | 17.8+ | ⭐⭐⭐⭐⭐ | 最佳 WPF 开发体验 |
| **JetBrains Rider** | 2023.3+ | ⭐⭐⭐⭐ | 强大的重构功能 |
| **VS Code** | 1.85+ | ⭐⭐⭐ | 轻量级，适合编辑 |

### 扩展和工具

#### Visual Studio 扩展

- **ReSharper**: 代码分析和重构
- **CodeMaid**: 代码清理和格式化
- **XAML Styler**: XAML 格式化
- **Productivity Power Tools**: 生产力工具集

#### 命令行工具

```bash
# .NET CLI
dotnet --version

# 代码格式化
dotnet format

# 代码分析
dotnet build /p:TreatWarningsAsErrors=true

# 发布
dotnet publish -c Release -r win-x64 --self-contained
```

---

## 📦 第三方依赖清单

### CleanTools.SDK

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="8.0.0" />
  </ItemGroup>
</Project>
```

### CleanTools.Core

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <!-- 依赖注入 -->
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Configuration" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="8.0.0" />
    
    <!-- 日志 -->
    <PackageReference Include="Serilog" Version="3.1.1" />
    <PackageReference Include="Serilog.Sinks.File" Version="5.0.0" />
    <PackageReference Include="Serilog.Sinks.Console" Version="5.0.1" />
    
    <!-- Everything -->
    <PackageReference Include="EverythingNet" Version="1.0.0" />
    
    <!-- 系统操作 -->
    <PackageReference Include="Microsoft.Win32.Registry" Version="5.0.0" />
    <PackageReference Include="System.Management" Version="8.0.0" />
    
    <!-- JSON -->
    <PackageReference Include="System.Text.Json" Version="8.0.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\CleanTools.SDK\CleanTools.SDK.csproj" />
  </ItemGroup>
</Project>
```

### CleanTools.UI

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>

  <ItemGroup>
    <!-- MVVM -->
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.2.2" />
    
    <!-- UI 库 -->
    <PackageReference Include="MaterialDesignThemes" Version="5.0.0" />
    <PackageReference Include="MaterialDesignColors" Version="3.0.0" />
    
    <!-- 图表 -->
    <PackageReference Include="LiveCharts.Wpf" Version="0.9.7" />
    
    <!-- 对话框 -->
    <PackageReference Include="Ookii.Dialogs.Wpf" Version="5.0.1" />
    
    <!-- 回收站 -->
    <PackageReference Include="Microsoft.VisualBasic" Version="10.3.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\CleanTools.Core\CleanTools.Core.csproj" />
    <ProjectReference Include="..\CleanTools.PluginHost\CleanTools.PluginHost.csproj" />
  </ItemGroup>
</Project>
```

### CleanTools.Tests

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <!-- 测试框架 -->
    <PackageReference Include="MSTest.TestFramework" Version="3.2.0" />
    <PackageReference Include="MSTest.TestAdapter" Version="3.2.0" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    
    <!-- Mock -->
    <PackageReference Include="Moq" Version="4.20.70" />
    
    <!-- 代码覆盖率 -->
    <PackageReference Include="coverlet.collector" Version="6.0.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\CleanTools.Core\CleanTools.Core.csproj" />
  </ItemGroup>
</Project>
```

---

## 🚀 构建和部署

### 构建配置

#### Debug 配置

```xml
<PropertyGroup Condition="'$(Configuration)' == 'Debug'">
  <DebugType>full</DebugType>
  <DebugSymbols>true</DebugSymbols>
  <Optimize>false</Optimize>
  <DefineConstants>DEBUG;TRACE</DefineConstants>
</PropertyGroup>
```

#### Release 配置

```xml
<PropertyGroup Condition="'$(Configuration)' == 'Release'">
  <DebugType>none</DebugType>
  <DebugSymbols>false</DebugSymbols>
  <Optimize>true</Optimize>
  <DefineConstants>TRACE</DefineConstants>
  <PublishTrimmed>false</PublishTrimmed>
  <PublishSingleFile>true</PublishSingleFile>
  <SelfContained>true</SelfContained>
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  <PublishReadyToRun>true</PublishReadyToRun>
</PropertyGroup>
```

### 发布命令

```bash
# 单文件发布（推荐）
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true

# 依赖框架发布（体积小）
dotnet publish -c Release -r win-x64 --self-contained false

# AOT 发布（实验性）
dotnet publish -c Release -r win-x64 -p:PublishAot=true
```

### 安装包制作

**选项 1: WiX Toolset**

```xml
<PackageReference Include="WixSharp" Version="2.0.0" />
```

**选项 2: Inno Setup**

```ini
[Setup]
AppName=CleanTools
AppVersion=1.0.0
DefaultDirName={pf}\CleanTools
```

**选项 3: MSIX**

```xml
<PropertyGroup>
  <GenerateAppInstallerFile>true</GenerateAppInstallerFile>
  <AppxPackageSigningEnabled>true</AppxPackageSigningEnabled>
</PropertyGroup>
```

---

## 📊 性能优化技术

### 编译优化

```xml
<PropertyGroup>
  <!-- 分层编译 -->
  <TieredCompilation>true</TieredCompilation>
  
  <!-- Ready to Run -->
  <PublishReadyToRun>true</PublishReadyToRun>
  
  <!-- 优化级别 -->
  <Optimize>true</Optimize>
</PropertyGroup>
```

### 内存优化

```csharp
// 使用 ArrayPool
var pool = ArrayPool<byte>.Shared;
var buffer = pool.Rent(1024);
try
{
    // 使用 buffer
}
finally
{
    pool.Return(buffer);
}

// 使用 Span<T>
Span<byte> buffer = stackalloc byte[256];
```

### 异步优化

```csharp
// 使用 ValueTask
public async ValueTask<int> GetCountAsync()
{
    if (_cached)
        return _count; // 同步返回
    
    return await LoadCountAsync(); // 异步加载
}

// 使用 IAsyncEnumerable
public async IAsyncEnumerable<Item> GetItemsAsync()
{
    await foreach (var item in _source.GetItemsAsync())
    {
        yield return item;
    }
}
```

---

## 🔒 安全考虑

### 代码签名

```bash
# 使用 SignTool 签名
signtool sign /f certificate.pfx /p password /t http://timestamp.digicert.com CleanTools.exe
```

### 依赖安全

```bash
# 检查漏洞
dotnet list package --vulnerable

# 更新依赖
dotnet outdated
```

---

## 📝 版本兼容性

### .NET 版本支持

| .NET 版本 | 支持状态 | 说明 |
|-----------|---------|------|
| .NET 8 | ✅ 推荐 | LTS，最新特性 |
| .NET 7 | ⚠️ 可用 | STS，2024 年 5 月结束支持 |
| .NET 6 | ✅ 可用 | LTS，2024 年 11 月结束支持 |
| .NET Framework | ❌ 不支持 | 已过时 |

### Windows 版本支持

| Windows 版本 | 支持状态 | 说明 |
|-------------|---------|------|
| Windows 11 | ✅ 完全支持 | 推荐 |
| Windows 10 | ✅ 完全支持 | 1809+ |
| Windows 8.1 | ⚠️ 有限支持 | 部分功能可能不可用 |
| Windows 7 | ❌ 不支持 | 已停止支持 |

---

## 🔄 依赖更新策略

### 更新频率

- **安全更新**: 立即更新
- **主要版本**: 评估后更新
- **次要版本**: 每月检查
- **补丁版本**: 每周检查

### 更新流程

```bash
# 1. 检查过期包
dotnet outdated

# 2. 更新到最新稳定版
dotnet add package PackageName

# 3. 运行测试
dotnet test

# 4. 提交更新
git commit -m "chore(deps): 更新依赖包"
```

---

**最后更新**: 2025-11-25  
**维护者**: CleanTools Team  
**版本**: v1.0.0
