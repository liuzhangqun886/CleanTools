# CleanTools

> 基于 Everything SDK 的高性能 Windows 系统清理工具，插件化架构。

[English](README.en.md) | 简体中文

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![Platform](https://img.shields.io/badge/platform-Windows-0078D6?logo=windows)
![License](https://img.shields.io/badge/license-MIT-green)
![Status](https://img.shields.io/badge/status-WIP%20%2F%20Alpha-orange)

---

## ⚠️ 项目状态：半成品（Alpha / Work in Progress）

**这是一个尚在开发中的项目，不建议在生产环境使用。** 当前的状态如下：

- 核心架构（SDK / Core / PluginHost / UI）已基本稳定
- 10 个清理插件已实现，但部分功能仍在打磨
- 设置持久化、多语言、报告导出等功能**尚未完成**（见 [PLAN.md](PLAN.md)）
- 安装包、自动更新、签名分发流程**尚未建立**
- 单元测试覆盖率较低，仅 `Core` 和 `Browser` 插件有测试
- 文档仍在整理中，部分内容可能与代码不同步

如果你希望参与开发或试用，欢迎 Fork / Issue / PR。如果你在找开箱即用的清理软件，**请先观望后续 Release**。

---

## 项目简介

CleanTools 旨在为 Windows 提供一个**插件化、可扩展**的系统清理方案：

- **极速搜索**：依赖 [Everything](https://www.voidtools.com/) SDK 实现毫秒级全盘文件检索
- **插件化**：清理规则按模块拆分（浏览器 / 系统 / 注册表 / 重复文件…），各模块独立加载
- **现代化 UI**：WPF + Material Design + MVVM，深色主题
- **安全设计**：路径白名单 + 回收站删除 + 权限声明系统，避免误删系统文件

---

## 功能完成度

| 模块 | 状态 | 备注 |
|------|------|------|
| SDK / Core / PluginHost 架构 | ✅ 基本完成 | 接口稳定 |
| WPF UI（扫描 / 清理 / 设置 / 数据库管理） | 🟡 ~95% | 部分页面仍在迭代 |
| 浏览器清理（Chrome/Edge） | ✅ 已实现 | |
| Windows 临时文件 / 日志 / Prefetch | ✅ 已实现 | |
| 回收站清理 | ✅ 已实现 | |
| 大文件扫描 | ✅ 已实现 | |
| 自定义目录清理 | ✅ 已实现 | |
| 流氓软件检测 | ✅ 已实现 | 规则库待扩充 |
| 启动项管理 | ✅ 已实现 | |
| 软件残留清理 | ✅ 已实现 | |
| 注册表清理 | ✅ 已实现 | 需谨慎测试 |
| 重复文件查找 | ✅ 已实现 | |
| 磁盘分析器 | ✅ 已实现 | |
| **设置持久化（SQLite）** | ⚠️ 进行中 | 见 PLAN.md |
| **中英多语言切换** | ❌ 未实现 | 见 PLAN.md |
| **清理报告导出（HTML/JSON）** | ❌ 未实现 | 见 PLAN.md |
| 插件市场 / 在线安装 | ❌ 未实现 | |
| 自动更新 | ❌ 未实现 | |
| 安装包 / 数字签名 | ❌ 未实现 | |

详细路线图：[PLAN.md](PLAN.md) · [Docs/CURRENT_STATUS.md](Docs/CURRENT_STATUS.md)

---

## 已知问题

- **必须以管理员身份运行**（`app.manifest` 设置为 `requireAdministrator`）
- **Everything 必须先在后台运行**，否则全盘搜索功能不可用
- **未做代码签名**，Windows SmartScreen 会拦截，需要手动放行
- 注册表清理目前为"扫描出来就显示"，建议先在虚拟机或非主力机器上测试
- 部分页面（如清理结果筛选）在大数据量下有性能问题待优化
- 单元测试不完整，回归靠手测

---

## 技术栈

- **运行时**：.NET 8.0
- **语言**：C# 12.0（启用 Nullable、ImplicitUsings）
- **UI**：WPF + [MaterialDesignThemes](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit)
- **MVVM**：[CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)
- **DI**：Microsoft.Extensions.DependencyInjection
- **日志**：Serilog
- **存储**：SQLite
- **测试**：MSTest + Moq + FsCheck
- **核心依赖**：[Everything SDK](https://www.voidtools.com/support/everything/sdk/)

---

## 快速开始

### 环境要求

- Windows 10 / 11（x64）
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Everything](https://www.voidtools.com/) 已安装并运行
- 管理员权限

### 编译运行

```powershell
# 1. 克隆仓库
git clone https://github.com/<your-username>/CleanTools.git
cd CleanTools

# 2. 还原依赖
dotnet restore

# 3. 编译
dotnet build CleanTools.sln

# 4. 运行（管理员）
.\RunUI_Admin.bat
```

### 运行测试

```powershell
dotnet test tests/CleanTools.Core.Tests
dotnet test tests/CleanTools.Plugin.Browser.Tests
```

### 发布

```powershell
# 单文件 self-contained
dotnet publish src/CleanTools.UI -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

---

## 项目结构

```
CleanTools/
├── src/
│   ├── CleanTools.SDK/           # 插件接口与基础抽象
│   ├── CleanTools.Core/          # 核心服务与业务逻辑
│   ├── CleanTools.PluginHost/    # 插件加载与隔离
│   ├── CleanTools.UI/            # WPF 界面 + MVVM
│   ├── CleanTools.AdminService/  # 管理员权限服务
│   └── Plugins/                  # 内置插件（10 个）
├── tests/                        # 单元测试
├── libs/                         # Everything SDK
├── Docs/                         # 开发文档
└── PLAN.md                       # 待办路线图
```

更多架构细节见 [Docs/Architecture/](Docs/Architecture/)。

---

## 开发插件

CleanTools 的核心扩展点是**插件**。新建一个清理插件大致流程：

1. 在 `src/Plugins/` 下创建项目，引用 `CleanTools.SDK`
2. 继承 `BaseCleanerPlugin`，实现 `ScanAsync` / `CleanAsync`
3. 编写 `plugin.json` 清单（含 id、权限声明）
4. 在 `CleanTools.sln` 和 `CleanTools.UI.csproj` 中注册引用

详见 [Docs/Plugins/](Docs/Plugins/) 与 [Docs/Development/Plugin-Specifications.md](Docs/Development/Plugin-Specifications.md)。

---

## 贡献

项目目前是单人开发，欢迎任何形式的贡献：

- 🐛 提 Issue 报告 Bug 或建议新功能
- 🔧 提 PR 修复问题或新增清理规则
- 📝 帮助完善文档或翻译
- 🧪 编写单元测试提高覆盖率

提 PR 前请先阅读 [Docs/Development/](Docs/Development/) 下的编码规范。

---

## 许可证

本项目采用 [MIT License](LICENSE) 开源。

第三方依赖：

- **Everything SDK** © voidtools — 详见 [Everything 官网](https://www.voidtools.com/) 及其许可条款
- **MaterialDesignInXamlToolkit** © MIT
- **Serilog / CommunityToolkit.Mvvm** © 各自开源协议

---

## 联系方式

- Issue Tracker：使用 GitHub Issues
- 邮箱：见 `git log` 中的作者信息
