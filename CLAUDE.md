# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 项目概述

CleanTools 是基于 Everything SDK 的高性能 Windows 系统清理工具，采用插件化架构设计。

**核心特性**:
- 基于 Everything SDK 的极速文件搜索（毫秒级全盘搜索）
- 插件化清理模块（浏览器、系统、回收站等）
- WPF + MVVM 架构的现代化 UI
- 依赖注入和分层架构设计

## 开发规则

详细规则参见 [.claude/skills/development-rules.md](.claude/skills/development-rules.md)（基于项目实际代码分析）

**关键模式**:
- 异步方法签名: `...IProgress<T>? progress = null, CancellationToken cancellationToken = default`
- 参数验证: `ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path))`
- 日志: 使用模板参数 `_logger.LogInformation("操作: {Path}", path)`
- DI: Singleton（核心服务）、Scoped（业务服务）、Transient（ViewModel）

## 技术栈

- **运行时**: .NET 8.0
- **语言**: C# 12.0 (启用 Nullable 和 ImplicitUsings)
- **UI 框架**: WPF + MaterialDesignThemes
- **MVVM**: CommunityToolkit.Mvvm
- **依赖注入**: Microsoft.Extensions.DependencyInjection
- **日志**: Serilog
- **测试**: MSTest + Moq + FsCheck
- **核心依赖**: Everything SDK (Everything64.dll)

## 项目结构

```
CleanTools/
├── src/
│   ├── CleanTools.SDK/           # 插件接口定义和基础抽象
│   ├── CleanTools.Core/          # 核心业务逻辑、服务实现
│   ├── CleanTools.PluginHost/    # 插件加载、管理、隔离
│   ├── CleanTools.UI/            # WPF 界面、MVVM ViewModels
│   ├── CleanTools.AdminService/  # 管理员权限服务
│   └── Plugins/                  # 内置插件
│       ├── CleanTools.Plugin.Browser/
│       ├── CleanTools.Plugin.Windows/
│       ├── CleanTools.Plugin.CustomDirectory/
│       ├── CleanTools.Plugin.RecycleBin/
│       ├── CleanTools.Plugin.RogueSoftware/
│       ├── CleanTools.Plugin.LargeFiles/
│       ├── CleanTools.Plugin.Startup/         # 启动项管理
│       ├── CleanTools.Plugin.Uninstaller/     # 软件残留清理
│       ├── CleanTools.Plugin.Registry/        # 注册表清理
│       └── CleanTools.Plugin.DuplicateFinder/ # 重复文件查找
├── tests/
│   ├── CleanTools.Core.Tests/
│   └── CleanTools.Plugin.Browser.Tests/
├── libs/                         # 第三方库（Everything SDK）
├── Docs/                         # 完整开发文档
└── Directory.Build.props         # 全局构建配置
```

## 架构设计

### 分层架构（从上到下）

1. **Presentation Layer** (CleanTools.UI)
   - WPF + MVVM 模式
   - ViewModels 使用 CommunityToolkit.Mvvm 的 `[ObservableProperty]` 和 `[RelayCommand]`
   - 严禁 ViewModel 直接操作文件系统或包含业务逻辑

2. **Application Layer** (CleanTools.Core)
   - 核心服务: `IScanService`, `ICleanService`, `IAnalysisService`
   - Everything 集成: `IEverythingService`
   - 所有服务必须定义接口并通过依赖注入注册

3. **Plugin Layer** (CleanTools.PluginHost)
   - 插件管理: `IPluginManager`, `IPluginLoader`
   - 使用 `AssemblyLoadContext` 实现插件隔离
   - 基于 Attribute 的权限系统

4. **Infrastructure Layer** (CleanTools.SDK)
   - 接口定义: `ICleanerPlugin`, `IPluginContext`
   - 基础模型: `PluginInfo`, `ScanResult`, `CleanItem`

### 插件系统

- **基类**: 所有插件继承 `BaseCleanerPlugin`
- **必须实现**: `InitializeAsync`, `IsSupportedAsync`, `ScanAsync`, `CleanAsync`
- **权限声明**: 通过 `[PluginPermission]` Attribute
- **配置文件**: plugin.json (清单) + rules.json (规则)

## 常用开发命令

### 构建和运行

```bash
# 构建整个解决方案
dotnet build

# 构建 Release 版本
dotnet build -c Release

# 运行主程序
dotnet run --project src/CleanTools.UI

# 清理构建产物
dotnet clean
```

### 测试

```bash
# 运行所有测试
dotnet test

# 运行指定项目的测试
dotnet test tests/CleanTools.Core.Tests

# 运行测试并生成覆盖率报告
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover

# 运行单个测试
dotnet test --filter "FullyQualifiedName~TestMethodName"
```

### 发布

```bash
# 单文件发布（推荐）
dotnet publish src/CleanTools.UI -c Release -r win-x64 --self-contained -p:PublishSingleFile=true

# 依赖框架发布（体积小）
dotnet publish src/CleanTools.UI -c Release -r win-x64 --self-contained false
```

### 代码质量

```bash
# 代码格式化
dotnet format

# 代码分析（将警告视为错误）
dotnet build /p:TreatWarningsAsErrors=true
```

## Everything SDK 集成

### 运行时要求

1. **Everything 应用必须运行**: 下载安装 Everything (https://www.voidtools.com/) 并启动
2. **Everything64.dll 必须存在**: 位于 `libs/Everything-SDK/` 目录，编译时自动复制

### 常用 API

```csharp
// 注入服务
private readonly IEverythingService _everythingService;

// 基础搜索
var results = await _everythingService.SearchAsync("*.tmp");

// 按路径搜索
var tempFiles = await _everythingService.SearchByPathAsync(@"C:\Windows\Temp");

// 按大小搜索（大于 100MB）
var largeFiles = await _everythingService.SearchBySizeAsync(minSize: 100 * 1024 * 1024);

// 查询构建器
var results = await _everythingService.CreateQuery()
    .Path(@"C:\Users")
    .Extension("tmp")
    .Size(minSize: 1024 * 1024)
    .Date(from: DateTime.Now.AddDays(-30))
    .ExecuteAsync();
```

### Everything 未运行时的处理

程序会检测 Everything 状态并引导用户安装配置，相关文档参见 `Docs/User/Everything-Setup-Guide.md`。

## 编码规范

### 命名约定

- **接口**: `I` 前缀 + PascalCase (如 `ICleanService`)
- **私有字段**: `_` 前缀 + camelCase (如 `_logger`)
- **公共成员**: PascalCase
- **异步方法**: `Async` 后缀 (如 `ScanAsync`)

### 代码风格（根据 .editorconfig）

- 缩进: 4 空格
- 大括号: Allman 风格（新行）
- Nullable: 启用
- 使用 `var` 仅在类型明显时

### SOLID 原则

- **单一职责**: 每个类只负责一个功能领域
- **开闭原则**: 通过插件扩展功能，不修改核心代码
- **依赖倒置**: 依赖接口而非具体实现，使用依赖注入

### 异步和性能

- 所有 I/O 操作必须异步
- 插件扫描并行执行使用 `Task.WhenAll`
- 支持 `CancellationToken` 和 `IProgress<T>`

## 插件开发

### 创建新插件

1. 在 `src/Plugins/` 下创建新项目
2. 引用 `CleanTools.SDK`
3. 继承 `BaseCleanerPlugin`
4. 实现必需方法
5. 创建 `plugin.json` 清单文件
6. （可选）创建 `rules.json` 规则配置
7. **注册插件项目**：在 `CleanTools.sln`（Project + GlobalSection + NestedProjects）和 `src/CleanTools.UI/CleanTools.UI.csproj`（ProjectReference + post-build copy 任务）中添加引用，否则插件不会被加载

### 插件清单示例

```json
{
  "id": "com.example.myplugin",
  "name": "我的清理插件",
  "version": "1.0.0",
  "apiVersion": "1.0",
  "category": "custom",
  "permissions": [
    "filesystem.read",
    "filesystem.delete",
    "everything.search"
  ]
}
```

详细插件开发指南参见 `Docs/Development/Plugin-Specifications.md`。

## 依赖注入

服务注册位于 `CleanTools.UI/App.xaml.cs`:

```csharp
// 单例服务
services.AddSingleton<IPluginManager, PluginManager>();

// 作用域服务
services.AddScoped<IScanService, ScanService>();

// 瞬时服务
services.AddTransient<ICleanService, CleanService>();
```

## 日志

使用 Serilog 进行结构化日志:

```csharp
_logger.LogDebug("调试信息: {Parameter}", value);
_logger.LogInformation("操作完成，处理了 {Count} 项", count);
_logger.LogWarning("警告: {Message}", message);
_logger.LogError(exception, "操作失败: {Operation}", operationName);
```

## 测试策略

- **单元测试**: 70% 覆盖率目标
- **集成测试**: 20%
- **E2E 测试**: 10%
- 使用 Moq 模拟依赖
- 使用 FsCheck 进行属性测试

## 文档

详细文档位于 `Docs/` 目录:

- `Docs/Architecture/` - 架构设计文档
- `Docs/Development/` - 开发规范
- `Docs/Plugins/` - 插件 API 参考
- `Docs/Features/` - 功能说明
- `Docs/Troubleshooting/` - 问题排查

## 关键注意事项

1. **Everything 依赖**: 所有文件搜索必须通过 `IEverythingService`，不要直接使用 `Directory.GetFiles`
2. **插件隔离**: 插件运行在独立的 `AssemblyLoadContext` 中，避免相互影响
3. **路径安全**: 使用 `IFileService.IsSafePath()` 检查路径安全性，避免误删系统文件
4. **异步优先**: 避免阻塞 UI 线程，所有耗时操作必须异步
5. **权限系统**: 插件操作受权限系统约束，必须声明所需权限

## 常见问题

**Q: Everything 相关错误**
- 确认 Everything 应用正在运行
- 检查 `libs/Everything-SDK/Everything64.dll` 是否存在
- 查看 `Docs/User/Everything-Setup-Guide.md`

**Q: 插件加载失败**
- 检查 plugin.json 格式是否正确
- 确认权限声明完整
- 查看日志文件定位具体错误

**Q: 测试失败**
- 确保 Everything 服务可用或正确 Mock
- 检查异步操作的 `await` 使用

## 额外资源

- [详细开发文档](Docs/) - 架构设计、插件开发、API 参考
- [项目规格](.kiro/specs/) - 功能需求和设计文档
