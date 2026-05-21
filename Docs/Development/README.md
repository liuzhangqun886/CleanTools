# 📚 Development 开发指南

**最后更新**: 2025-12-10

---

## 📋 核心文档

### 必读
| 文档 | 说明 |
|------|------|
| [Coding-Standards.md](Coding-Standards.md) | ⭐ 编码规范 |
| [Git-Workflow.md](Git-Workflow.md) | Git 工作流 |
| [Testing-Guide.md](Testing-Guide.md) | 测试指南 |

### 参考
| 文档 | 说明 |
|------|------|
| [Dependency-Injection.md](Dependency-Injection.md) | 依赖注入 |
| [Plugin-Specifications.md](Plugin-Specifications.md) | 插件规范 |
| [Build-Issues.md](Build-Issues.md) | 构建问题 |
| [PluginMigrationGuide.md](PluginMigrationGuide.md) | 插件迁移指南 |
| [WINDOW_MANAGEMENT_BEST_PRACTICES.md](WINDOW_MANAGEMENT_BEST_PRACTICES.md) | 窗口管理最佳实践 |

### 插件开发
| 文档 | 说明 |
|------|------|
| [Plugin-Development/Getting-Started.md](Plugin-Development/Getting-Started.md) | 快速开始 |
| [Plugin-Development/API-Reference.md](Plugin-Development/API-Reference.md) | API 参考 |
| [Plugin-Development/Best-Practices.md](Plugin-Development/Best-Practices.md) | 最佳实践 |
| [Plugin-Development/Plugin-Manifest.md](Plugin-Development/Plugin-Manifest.md) | 插件清单 |

---

## 🚀 快速开始

### 环境要求
- .NET 8.0 SDK
- Visual Studio 2022 或 VS Code
- Windows 10/11

### 编译运行
```powershell
# 编译
dotnet build CleanTools.sln

# 运行 (需要管理员权限)
.\RunUI_Admin.bat

# 运行测试
dotnet test tests/CleanTools.Core.Tests
```

### 项目结构
```
src/
├── CleanTools.SDK/           # 插件开发 SDK
├── CleanTools.Core/          # 核心业务逻辑
├── CleanTools.PluginHost/    # 插件宿主
├── CleanTools.UI/            # WPF 界面
├── CleanTools.AdminService/  # 管理员服务
└── Plugins/                  # 内置插件
```

---

## 🎯 当前开发重点

1. **文档整理** - 清理过时文档，更新核心文档
2. **测试完善** - 补充单元测试
3. **功能测试** - 全面测试清理功能
4. **代码优化** - 修复警告

详见: [CURRENT_STATUS.md](../CURRENT_STATUS.md)

---

## 💡 开发指南

### 新开发者
1. 阅读 [Coding-Standards.md](Coding-Standards.md)
2. 阅读 [Plugin-Specifications.md](Plugin-Specifications.md)
3. 阅读 [Git-Workflow.md](Git-Workflow.md)

### 插件开发
1. 阅读 [Plugin-Development/Getting-Started.md](Plugin-Development/Getting-Started.md)
2. 参考 [../Plugins/README.md](../Plugins/README.md)

### 问题排查
1. [Build-Issues.md](Build-Issues.md) - 编译问题
2. [Testing-Guide.md](Testing-Guide.md) - 测试问题
3. [Dependency-Injection.md](Dependency-Injection.md) - DI 问题

---

## 📦 归档说明

历史计划和进度报告已归档到 `Archive/Plans/` 和 `Archive/Progress/`：
- P0_REVISED_PLAN.md (已完成)
- P1_PLAN.md (已完成)
- 各种 PROGRESS_*.md 文件

---

**维护者**: CleanTools Team
