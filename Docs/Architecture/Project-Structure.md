# CleanTools 项目结构说明

> 版本: v2.0.0 | 最后更新: 2025-12-10

## 📋 目录

- [解决方案结构](#解决方案结构)
- [项目说明](#项目说明)
- [插件目录](#插件目录)
- [依赖关系](#依赖关系)

---

## 🗂️ 解决方案结构

```
CleanTools/
├── CleanTools.sln                    # 解决方案文件
├── Directory.Build.props             # 全局构建属性
├── appsettings.json                  # 应用配置
│
├── src/                              # 源代码目录
│   ├── CleanTools.SDK/               # 插件开发 SDK
│   ├── CleanTools.Core/              # 核心业务逻辑
│   ├── CleanTools.PluginHost/        # 插件宿主管理
│   ├── CleanTools.UI/                # WPF 用户界面
│   ├── CleanTools.AdminService/      # 管理员权限服务
│   └── Plugins/                      # 内置插件
│       ├── CleanTools.Plugin.Browser/
│       ├── CleanTools.Plugin.Windows/
│       ├── CleanTools.Plugin.RecycleBin/
│       ├── CleanTools.Plugin.LargeFiles/
│       ├── CleanTools.Plugin.CustomDirectory/
│       └── CleanTools.Plugin.RogueSoftware/
│
├── plugins/                          # 外部插件目录
│   ├── Official/                     # 官方插件
│   │   ├── OfficeClean/
│   │   └── WpsClean/
│   └── Community/                    # 社区插件
│
├── tests/                            # 测试项目
│   └── CleanTools.Core.Tests/
│
├── data/                             # 数据文件
│   ├── FileTypes.db                  # 文件类型数据库
│   └── migrations/                   # 数据库迁移
│
├── libs/                             # 第三方库
│   └── Everything/                   # Everything SDK
│
├── Docs/                             # 文档
│
├── tools/                            # 工具脚本
├── scripts/                          # 构建脚本
└── templates/                        # 项目模板
```

---

## 📦 项目说明

### 1. CleanTools.SDK

**职责**: 插件开发 SDK，提供插件开发所需的所有接口和基类

```
CleanTools.SDK/
├── Abstractions/                     # 抽象接口
│   ├── ICleanerPlugin.cs            # 插件主接口
│   ├── ICleanerModule.cs            # 清理模块接口
│   ├── IPluginContext.cs            # 插件上下文
│   ├── IPluginHost.cs               # 宿主接口
│   ├── IPluginConfiguration.cs      # 配置接口
│   ├── IConfigurablePlugin.cs       # 可配置插件
│   ├── IEverythingService.cs        # Everything 服务
│   ├── IFileService.cs              # 文件服务
│   ├── IDatabaseService.cs          # 数据库服务
│   ├── IWhitelistService.cs         # 白名单服务
│   ├── IRegistryService.cs          # 注册表服务
│   └── IUIService.cs                # UI 服务
│
├── Models/                           # 数据模型
│   ├── PluginInfo.cs                # 插件信息
│   ├── PluginManifest.cs            # 插件清单
│   ├── CleanItem.cs                 # 清理项
│   ├── ScanResult.cs                # 扫描结果
│   ├── CleanResult.cs               # 清理结果
│   ├── ScanProgress.cs              # 扫描进度
│   ├── CleanProgress.cs             # 清理进度
│   ├── CleanRule.cs                 # 清理规则
│   └── WhitelistRule.cs             # 白名单规则
│
├── Base/                             # 基类
│   ├── BaseCleanerPlugin.cs         # 插件基类
│   └── RuleBasedPlugin.cs           # 规则驱动插件基类
│
├── Attributes/                       # 特性
│   ├── PluginAttribute.cs           # 插件标记
│   ├── PluginDependencyAttribute.cs # 依赖声明
│   └── PluginPermissionAttribute.cs # 权限声明
│
├── Enums/                            # 枚举
│   ├── CleanItemType.cs
│   ├── CleanStatus.cs
│   ├── PluginPermission.cs
│   ├── PluginSource.cs
│   ├── PluginType.cs
│   ├── RiskLevel.cs
│   └── ScanStatus.cs
│
├── Helpers/                          # 辅助类
│   ├── PathHelper.cs
│   ├── SizeHelper.cs
│   └── ValidationHelper.cs
│
└── Utilities/
    └── PluginTypeDetector.cs
```

---

### 2. CleanTools.Core

**职责**: 核心业务逻辑和服务实现

```
CleanTools.Core/
├── Services/                         # 服务实现
│   ├── Everything/                  # Everything 集成
│   ├── Scan/                        # 扫描服务
│   ├── Clean/                       # 清理服务
│   ├── Delete/                      # 删除服务
│   ├── File/                        # 文件服务
│   ├── FileType/                    # 文件类型服务
│   ├── Config/                      # 配置服务
│   ├── SmartScan/                   # 智能扫描
│   ├── DatabaseService.cs           # 数据库服务
│   └── WhitelistService.cs          # 白名单服务
│
├── Cleaners/                         # 清理器 (旧架构，已迁移到插件)
│   ├── Browser/
│   ├── System/
│   ├── Custom/
│   └── DeepScan/
│
├── Data/                             # 数据层
│   └── Models/                      # 数据模型
│
├── Rules/                            # 规则引擎
│   └── RuleEngine.cs
│
├── Configuration/                    # 配置
│   └── CleanToolsOptions.cs
│
├── Helpers/                          # 辅助类
│   └── RecycleBinHelper.cs
│
└── DependencyInjection/              # DI 扩展
    └── ServiceCollectionExtensions.cs
```

---

### 3. CleanTools.PluginHost

**职责**: 插件管理、加载和生命周期管理

```
CleanTools.PluginHost/
├── PluginManager.cs                  # 插件管理器
├── PluginLoader.cs                   # 插件加载器
├── PluginContext.cs                  # 插件上下文实现
├── PluginHost.cs                     # 插件宿主
│
├── Discovery/                        # 插件发现
│   └── PluginDiscovery.cs
│
├── Services/                         # 宿主服务
│   ├── PluginFileService.cs
│   ├── PluginEverythingService.cs
│   └── PluginUIService.cs
│
└── Configuration/                    # 配置
    └── PluginHostOptions.cs
```

---

### 4. CleanTools.UI

**职责**: WPF 用户界面

```
CleanTools.UI/
├── App.xaml / App.xaml.cs            # 应用程序入口
├── MainWindow.xaml                   # 主窗口
│
├── Views/                            # 视图
│   ├── Pages/                       # 页面
│   │   ├── ScanPage.xaml           # 扫描页面
│   │   ├── CleanPage.xaml          # 清理页面
│   │   ├── PluginsPage.xaml        # 插件管理
│   │   └── SettingsPage.xaml       # 设置页面
│   ├── Dialogs/                     # 对话框
│   ├── Controls/                    # 控件
│   └── Windows/                     # 窗口
│
├── ViewModels/                       # 视图模型
│   ├── MainViewModel.cs
│   ├── ScanViewModel.cs
│   ├── CleanViewModel.cs
│   ├── PluginsViewModel.cs
│   └── SettingsViewModel.cs
│
├── Models/                           # UI 模型
├── Services/                         # UI 服务
├── Converters/                       # 值转换器
├── Behaviors/                        # 行为
├── Controls/                         # 自定义控件
├── Helpers/                          # 辅助类
├── Logging/                          # 日志
│
└── Resources/                        # 资源
    ├── Styles/                      # 样式
    ├── Themes/                      # 主题
    └── Images/                      # 图片
```

---

### 5. CleanTools.AdminService

**职责**: 管理员权限服务，处理需要提升权限的操作

```
CleanTools.AdminService/
├── Program.cs                        # 入口点
├── AdminService.cs                   # 服务实现
└── Commands/                         # 命令处理
```

---

## 🔌 插件目录

### 内置插件 (src/Plugins/)

| 插件 | 说明 | 状态 |
|------|------|------|
| CleanTools.Plugin.Browser | Chrome/Edge 浏览器清理 | ✅ 完成 |
| CleanTools.Plugin.Windows | Windows 临时文件、日志、Prefetch、缩略图 | ✅ 完成 |
| CleanTools.Plugin.RecycleBin | 回收站清理 | ✅ 完成 |
| CleanTools.Plugin.LargeFiles | 大文件扫描 | ✅ 完成 |
| CleanTools.Plugin.CustomDirectory | 自定义目录清理 | ✅ 完成 |
| CleanTools.Plugin.RogueSoftware | 流氓软件检测 | ✅ 完成 |

### 官方插件 (plugins/Official/)

| 插件 | 说明 | 状态 |
|------|------|------|
| OfficeClean | Microsoft Office 清理 | ✅ 完成 |
| WpsClean | WPS Office 清理 | ✅ 完成 |

### 社区插件 (plugins/Community/)

预留给社区开发的插件目录。

---

## 🔗 依赖关系

```
┌─────────────────┐
│  CleanTools.UI  │
└────────┬────────┘
         │
         ↓
┌─────────────────────┐      ┌──────────────────────┐
│ CleanTools.Core     │ ←─── │ CleanTools.PluginHost│
└─────────┬───────────┘      └──────────┬───────────┘
          │                             │
          ↓                             ↓
┌─────────────────────────────────────────────────┐
│              CleanTools.SDK                     │
└─────────────────────────────────────────────────┘
                      ↑
                      │
         ┌────────────┴────────────┐
         │                         │
┌────────┴──────────┐   ┌─────────┴──────────┐
│ 内置插件          │   │ 官方/社区插件       │
│ (src/Plugins/)    │   │ (plugins/)         │
└───────────────────┘   └────────────────────┘
```

### 依赖规则

1. **SDK 无外部依赖** - 只依赖 .NET 标准库
2. **Core 依赖 SDK** - 实现 SDK 定义的接口
3. **PluginHost 依赖 SDK 和 Core** - 管理插件
4. **UI 依赖 Core 和 PluginHost** - 调用服务
5. **插件只依赖 SDK** - 不依赖具体实现

---

## 📝 NuGet 包

### CleanTools.UI
- MaterialDesignThemes 5.0.0
- MaterialDesignColors 3.0.0
- CommunityToolkit.Mvvm 8.2.2
- LiveCharts.Wpf 0.9.7
- Ookii.Dialogs.Wpf 5.0.1
- Microsoft.Extensions.DependencyInjection 8.0.0
- Microsoft.Extensions.Hosting 8.0.0
- Microsoft.Extensions.Logging 8.0.0

### CleanTools.Core
- Microsoft.Data.Sqlite 8.0.0
- Microsoft.Extensions.Logging 8.0.0

---

**最后更新**: 2025-12-10  
**维护者**: CleanTools Team
