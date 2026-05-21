# 插件系统完成TODO

**开始时间**: 2025-12-05 20:09  
**目标**: 完成插件系统Phase 1（85% → 100%）  
**优先级**: P0 - 核心功能

---

## 📋 TODO列表

### Phase 1: 插件系统验证与完善

#### 1. 测试插件加载 🔄
- [ ] 编译应用
- [ ] 运行应用，检查插件管理页面
- [ ] 验证浏览器清理插件是否显示
- [ ] 验证插件标识为[官方]
- [ ] 验证启用/禁用功能
- [ ] 验证扫描功能
- [ ] 验证清理功能
- **预期时间**: 30分钟
- **关键日志**: 检查startup_debug.log中的插件加载信息

#### 2. 修复插件加载问题（如有）🔧
- [ ] 分析任何加载错误
- [ ] 修复路径问题
- [ ] 修复依赖问题
- [ ] 修复权限问题
- **预期时间**: 30-60分钟（取决于问题复杂度）

#### 3. 创建Firefox清理插件 🆕
- [ ] 创建项目结构
  - [ ] `plugins/OfficialFirefoxCleaner/`
  - [ ] `FirefoxCleanerPlugin.cs`
  - [ ] `plugin.json`
  - [ ] `README.md`
- [ ] 实现核心功能
  - [ ] 检测Firefox安装
  - [ ] 扫描缓存路径
  - [ ] 实现清理逻辑
- [ ] 编译和部署
- **预期时间**: 1小时
- **参考**: OfficialChromeCleaner

#### 4. 创建Edge清理插件 🆕
- [ ] 创建项目结构
- [ ] 实现核心功能
- [ ] 编译和部署
- **预期时间**: 1小时
- **参考**: OfficialChromeCleaner

#### 5. UI改进 ✨
- [ ] 添加插件来源标签
  - [ ] [内置] - BuiltIn
  - [ ] [官方] - Official
  - [ ] [社区] - Community
- [ ] 调整按钮逻辑
  - [ ] 内置插件不可卸载
  - [ ] 官方插件可卸载
  - [ ] 社区插件可卸载
- [ ] 分组显示插件
  - [ ] 按来源分组
  - [ ] 按分类分组
- **预期时间**: 1.5小时
- **相关文件**: PluginsViewModel.cs, PluginCardView.xaml

#### 6. 集成测试 ✅
- [ ] 测试所有插件加载
- [ ] 测试扫描功能
- [ ] 测试清理功能
- [ ] 测试配置保存
- [ ] 测试插件启用/禁用
- **预期时间**: 1小时

#### 7. 文档更新 📝
- [ ] 更新插件开发指南
- [ ] 更新API文档
- [ ] 创建官方插件列表
- [ ] 更新README
- **预期时间**: 30分钟

---

## 🎯 关键检查点

### 编译检查
```powershell
# 编译所有插件
dotnet build d:\Work\CleanTools\plugins\OfficialChromeCleaner\OfficialChromeCleaner.csproj
dotnet build d:\Work\CleanTools\plugins\OfficialFirefoxCleaner\OfficialFirefoxCleaner.csproj
dotnet build d:\Work\CleanTools\plugins\OfficialEdgeCleaner\OfficialEdgeCleaner.csproj

# 编译主应用
dotnet build d:\Work\CleanTools\src\CleanTools.UI\CleanTools.UI.csproj
```

### 运行检查
```powershell
d:\Work\CleanTools\RunUI_Admin.bat
```

### 日志检查
```
d:\Work\CleanTools\src\CleanTools.UI\bin\Debug\net8.0-windows\startup_debug.log
```

---

## 📊 进度追踪

| 任务 | 状态 | 完成度 | 预期时间 |
|------|------|--------|---------|
| 1. 测试插件加载 | ⏳ 待开始 | 0% | 30分钟 |
| 2. 修复加载问题 | ⏳ 待开始 | 0% | 30-60分钟 |
| 3. Firefox插件 | ⏳ 待开始 | 0% | 1小时 |
| 4. Edge插件 | ⏳ 待开始 | 0% | 1小时 |
| 5. UI改进 | ⏳ 待开始 | 0% | 1.5小时 |
| 6. 集成测试 | ⏳ 待开始 | 0% | 1小时 |
| 7. 文档更新 | ⏳ 待开始 | 0% | 30分钟 |
| **总计** | - | **0%** | **~6小时** |

---

## 🚀 开始执行

**第一步**: 测试插件加载

```powershell
# 1. 编译
dotnet build d:\Work\CleanTools\src\CleanTools.UI\CleanTools.UI.csproj -v q

# 2. 运行
d:\Work\CleanTools\RunUI_Admin.bat

# 3. 检查日志
Get-Content d:\Work\CleanTools\src\CleanTools.UI\bin\Debug\net8.0-windows\startup_debug.log -Tail 50
```

---

**状态**: 🟢 准备就绪，等待开始  
**下一步**: 执行任务1 - 测试插件加载
