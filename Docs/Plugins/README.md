# 插件开发文档

> 版本: v1.1.0 | 最后更新: 2025-12-10

## 🎯 插件类型

CleanTools 支持三种类型的插件：

| 类型 | 目录 | Source 值 | UI 标签 | 说明 |
|------|------|-----------|---------|------|
| **内置插件** | `src/Plugins/` | BuiltIn | 🔵 [内置] | 随应用发布，不可卸载 |
| **官方插件** | `plugins/Official/` | Official | 🟢 [官方] | 官方认证的示例插件 |
| **社区插件** | `plugins/Community/` | Community | 🟠 [社区] | 第三方开发者贡献 |

> 💡 **新手提示**: 如果你想开发自己的插件，请使用 `plugins/Community/ExamplePlugin` 作为模板！

## 📚 文档导航

### 🚀 快速开始
- **[快速开始](./Quick-Start.md)** - 5 分钟创建你的第一个插件
  - 使用 ExamplePlugin 模板
  - 项目创建
  - 代码示例
  - 打包和测试

### 📦 插件模板
- **[ExamplePlugin](../../plugins/Community/ExamplePlugin/README.md)** - 社区插件模板
  - 完整的项目结构
  - 详细的代码注释
  - 复制即可使用

### 📖 完整指南
- **[开发指南](./Plugin-Development-Guide.md)** - 详细的插件开发教程
  - 快速开始
  - 完整 API 参考
  - 最佳实践
  - 测试示例

### 📚 API 参考
- **[API 参考](./API-Reference.md)** - 完整的 API 文档
  - 核心接口
  - 基类
  - 数据模型
  - 枚举类型
  - 工具类

### 💡 最佳实践
- **[最佳实践](./Best-Practices.md)** - 编码规范和优化建议
  - 核心原则
  - 编码规范
  - 错误处理
  - 性能优化
  - 测试方法

### 📋 规范文档
- **[plugin.json 规范](./PLUGIN_JSON_STANDARD.md)** - 插件清单文件格式
- **[编码规范](./PLUGIN_CODING_STANDARDS.md)** - 插件代码规范

### 📋 功能规范
- **[系统清理插件规范](./SystemCleanPlugins-Spec.md)** - 系统清理功能规范
- **[浏览器清理插件规范](./BrowserCleanPlugins-Spec.md)** - 浏览器清理功能规范
- **[软件清理插件规范](./SoftwareCleanPlugins-Spec.md)** - 软件清理功能规范
- **[开发环境清理插件规范](./DeveloperCleanPlugins-Spec.md)** - 开发环境清理功能规范

---

## 🎯 学习路径

### 初级开发者
1. 复制 `plugins/Community/ExamplePlugin` 模板
2. 阅读 [快速开始](./Quick-Start.md)
3. 修改 plugin.json 和主类
4. 运行 `dotnet build` 编译测试

### 中级开发者
1. 阅读 [开发指南](./Plugin-Development-Guide.md)
2. 实现一个真实的清理插件（如 WeChat）
3. 编写单元测试
4. 遵循 [最佳实践](./Best-Practices.md) 中的所有建议

### 高级开发者
1. 研究 [功能规范](./SystemCleanPlugins-Spec.md)
2. 开发高性能的清理插件
3. 贡献到官方插件市场
4. 参与插件系统的改进

---

## 📦 插件结构

```
CleanTools.Plugins.MyPlugin/
├── MyPlugin.cs                    # 插件主类
├── plugin.json                    # 插件清单
├── README.md                      # 插件说明
├── CleanTools.Plugins.MyPlugin.csproj
└── Tests/
    └── MyPluginTests.cs          # 单元测试
```

---

## 🔧 开发工具

### 项目模板

```bash
# 使用模板创建新插件
dotnet new classlib -n CleanTools.Plugins.MyPlugin -f net8.0
```

### 调试

```csharp
// 在 Visual Studio 中调试
// 1. 设置断点
// 2. 启动 CleanTools 应用
// 3. 打开插件管理页面
// 4. 执行扫描操作
```

### 测试

```bash
# 运行单元测试
dotnet test

# 运行覆盖率分析
dotnet test /p:CollectCoverage=true
```

---

## 📊 插件生命周期

```
启动
  ↓
发现 (Discovery)
  ├─ 扫描 plugins/ 目录
  ├─ 读取 plugin.json
  └─ 验证清单
  ↓
加载 (Loading)
  ├─ 加载 DLL
  ├─ 创建实例
  └─ 调用 OnLoadAsync()
  ↓
启用 (Enabling)
  ├─ 检查权限
  ├─ 初始化资源
  └─ 调用 OnEnableAsync()
  ↓
运行 (Running)
  ├─ ScanAsync()
  └─ CleanAsync()
  ↓
禁用 (Disabling)
  ├─ 释放资源
  └─ 调用 OnDisableAsync()
  ↓
卸载 (Unloading)
  ├─ 清理状态
  └─ 调用 OnUnloadAsync()
```

---

## 🔐 权限系统

### 权限类型

| 权限 | 描述 | 风险 |
|------|------|------|
| `FileSystem.Read` | 读取文件系统 | 低 |
| `FileSystem.Write` | 写入文件系统 | 高 |
| `Registry.Read` | 读取注册表 | 低 |
| `Registry.Write` | 写入注册表 | 高 |
| `Network` | 网络访问 | 中 |
| `Process` | 进程操作 | 高 |

### 声明权限

```json
{
  "permissions": [
    "FileSystem.Read",
    "FileSystem.Write",
    "Registry.Read"
  ]
}
```

---

## 🔧 故障排除

### 编译错误

| 错误 | 原因 | 解决方案 |
|------|------|----------|
| 找不到 CleanTools.SDK | SDK 引用路径错误 | 检查 .csproj 中的 ProjectReference 路径 |
| 类型不匹配 | API 版本不兼容 | 更新 SDK 引用，参考最新 API |
| 缺少命名空间 | using 语句缺失 | 添加 `using CleanTools.SDK.*` |

### 加载错误

| 错误 | 原因 | 解决方案 |
|------|------|----------|
| 插件未显示 | plugin.json 格式错误 | 使用 JSON 验证工具检查格式 |
| 入口类找不到 | entryClass 配置错误 | 确保类名与 assembly.entryClass 一致 |
| DLL 加载失败 | 依赖缺失 | 检查 bin 目录是否包含所有依赖 |

### 运行时错误

| 错误 | 原因 | 解决方案 |
|------|------|----------|
| 扫描结果为空 | 路径不存在 | 检查 cleanItems.paths 中的目录 |
| 权限拒绝 | 需要管理员权限 | 使用 DeleteWithAdminAsync 方法 |
| 文件被占用 | 进程锁定文件 | 跳过或提示用户关闭相关程序 |

---

## 🐛 常见问题

### Q: 插件编译成功但未加载？
A:
1. 检查 plugin.json 是否复制到输出目录
2. 确认 assembly.main 和 assembly.entryClass 正确
3. 查看应用日志获取详细错误

### Q: 如何调试插件？
A: 
1. 在 Visual Studio 中打开插件项目
2. 设置断点
3. 启动 CleanTools 应用
4. 执行相关操作触发断点

### Q: 扫描结果为空？
A:
1. 确认目标目录存在
2. 检查 patterns 是否匹配目标文件
3. 添加日志输出调试扫描过程

### Q: 如何处理文件被占用？
A:
```csharp
// 使用 try-catch 跳过被占用的文件
try {
    // 删除操作
} catch (IOException) {
    // 记录并跳过
}
```

---

## 📞 获取帮助

- 📖 查看 [API 参考](./API-Reference.md)
- 💬 在 GitHub Issues 中提问
- 🐛 报告 Bug
- 💡 提交功能建议

---

## 📋 检查清单

发布插件前，请确保：

- [ ] 代码符合编码规范
- [ ] 所有方法都有 XML 注释
- [ ] 单元测试覆盖率 > 80%
- [ ] plugin.json 完整且正确
- [ ] README.md 详细且清晰
- [ ] 在本地测试通过
- [ ] 没有硬编码的路径
- [ ] 支持取消操作
- [ ] 正确的错误处理
- [ ] 版本号符合语义版本规范

---

## 🎓 示例插件

### 官方示例 (`plugins/Official/`)

- **[OfficeClean](../../plugins/Official/OfficeClean/README.md)** - Microsoft Office 清理插件
- **[WpsClean](../../plugins/Official/WpsClean/README.md)** - WPS Office 清理插件

### 社区模板 (`plugins/Community/`)

- **[ExamplePlugin](../../plugins/Community/ExamplePlugin/README.md)** - 社区插件开发模板
  - 完整的项目结构
  - 详细的代码注释
  - 复制即可使用

### 如何贡献

1. Fork 项目仓库
2. 复制 ExamplePlugin 模板
3. 开发你的插件
4. 提交 Pull Request

---

**机帅不出BUG！** 💪

最后更新: 2025-12-10
