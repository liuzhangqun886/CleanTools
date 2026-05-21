# CleanTools Git 工作流规范

> 版本: v1.0.0 | 最后更新: 2025-11-25

## 📋 目录

- [分支管理](#分支管理)
- [提交规范](#提交规范)
- [Pull Request 规范](#pull-request-规范)
- [版本发布流程](#版本发布流程)
- [代码审查规范](#代码审查规范)

---

## 🌿 分支管理

### 分支模型

采用 **Git Flow** 模型的简化版本：

```
main (生产)
  ↑
  └── release/* (发布)
        ↑
        └── develop (开发)
              ↑
              ├── feature/* (功能)
              ├── bugfix/* (修复)
              └── hotfix/* (热修复)
```

### 分支说明

#### main 分支
- **用途**: 生产环境代码
- **保护**: 禁止直接提交，只能通过 PR 合并
- **标签**: 每次发布打 tag
- **命名**: `main`

#### develop 分支
- **用途**: 开发主分支
- **保护**: 禁止直接提交，只能通过 PR 合并
- **命名**: `develop`

#### feature 分支
- **用途**: 新功能开发
- **基于**: `develop`
- **合并到**: `develop`
- **命名**: `feature/功能描述`
- **示例**: 
  - `feature/wechat-plugin`
  - `feature/disk-analysis`
  - `feature/ui-dashboard`

#### bugfix 分支
- **用途**: 修复开发分支的 bug
- **基于**: `develop`
- **合并到**: `develop`
- **命名**: `bugfix/问题描述`
- **示例**:
  - `bugfix/scan-crash`
  - `bugfix/memory-leak`

#### hotfix 分支
- **用途**: 紧急修复生产环境问题
- **基于**: `main`
- **合并到**: `main` 和 `develop`
- **命名**: `hotfix/问题描述`
- **示例**:
  - `hotfix/critical-security-fix`
  - `hotfix/data-loss-bug`

#### release 分支
- **用途**: 版本发布准备
- **基于**: `develop`
- **合并到**: `main` 和 `develop`
- **命名**: `release/版本号`
- **示例**:
  - `release/1.0.0`
  - `release/1.1.0`

---

## 📝 提交规范

### Commit Message 格式

采用 **Conventional Commits** 规范：

```
<type>(<scope>): <subject>

<body>

<footer>
```

### Type 类型

| Type | 说明 | 示例 |
|------|------|------|
| `feat` | 新功能 | `feat(plugin): 添加微信清理插件` |
| `fix` | Bug 修复 | `fix(scan): 修复扫描时内存泄漏` |
| `docs` | 文档更新 | `docs(readme): 更新安装说明` |
| `style` | 代码格式（不影响功能） | `style(core): 格式化代码` |
| `refactor` | 重构 | `refactor(service): 重构扫描服务` |
| `perf` | 性能优化 | `perf(everything): 优化搜索性能` |
| `test` | 测试相关 | `test(plugin): 添加插件单元测试` |
| `build` | 构建系统 | `build(deps): 升级依赖包` |
| `ci` | CI/CD 配置 | `ci(github): 添加自动构建` |
| `chore` | 其他杂项 | `chore(gitignore): 更新忽略文件` |
| `revert` | 回滚 | `revert: 回滚 commit abc123` |

### Scope 范围

| Scope | 说明 |
|-------|------|
| `core` | 核心模块 |
| `plugin` | 插件系统 |
| `ui` | 用户界面 |
| `sdk` | SDK |
| `api` | API |
| `everything` | Everything 集成 |
| `config` | 配置 |
| `docs` | 文档 |

### 提交示例

#### ✅ 好的提交

```bash
# 新功能
git commit -m "feat(plugin): 添加微信清理插件

- 支持缓存文件清理
- 支持图片和语音清理
- 添加配置界面

Closes #123"

# Bug 修复
git commit -m "fix(scan): 修复扫描大文件夹时崩溃的问题

当扫描包含超过 10000 个文件的文件夹时，会因内存不足而崩溃。
现在使用流式处理，分批加载文件。

Fixes #456"

# 文档更新
git commit -m "docs(api): 更新插件 API 文档

添加新的权限系统说明和示例代码"

# 性能优化
git commit -m "perf(everything): 优化 Everything 查询性能

- 使用缓存减少重复查询
- 并行处理多个查询
- 性能提升约 50%"
```

#### ❌ 不好的提交

```bash
# 太简单，没有说明
git commit -m "fix bug"

# 没有类型
git commit -m "添加新功能"

# 一次提交做了太多事
git commit -m "feat: 添加微信插件，修复扫描 bug，更新文档，重构代码"
```

### 提交原则

1. **原子性**: 一次提交只做一件事
2. **完整性**: 提交的代码可以编译运行
3. **描述性**: 清晰说明做了什么和为什么
4. **引用**: 关联相关的 Issue 或 PR

---

## 🔀 Pull Request 规范

### PR 标题格式

与 Commit Message 格式一致：

```
<type>(<scope>): <subject>
```

示例：
```
feat(plugin): 添加 QQ 清理插件
fix(ui): 修复仪表盘显示错误
docs(readme): 更新安装文档
```

### PR 描述模板

```markdown
## 变更类型
- [ ] 新功能 (feat)
- [ ] Bug 修复 (fix)
- [ ] 文档更新 (docs)
- [ ] 代码重构 (refactor)
- [ ] 性能优化 (perf)
- [ ] 测试相关 (test)
- [ ] 其他 (chore)

## 变更说明
<!-- 详细描述本次变更的内容 -->

## 相关 Issue
<!-- 关联的 Issue，例如: Closes #123, Fixes #456 -->

## 测试
<!-- 如何测试这些变更 -->
- [ ] 已添加单元测试
- [ ] 已添加集成测试
- [ ] 已手动测试
- [ ] 测试覆盖率 >= 80%

## 截图（如适用）
<!-- 如果是 UI 变更，请提供截图 -->

## 检查清单
- [ ] 代码遵循项目编码规范
- [ ] 已添加必要的注释
- [ ] 已更新相关文档
- [ ] 所有测试通过
- [ ] 没有引入新的警告
- [ ] 已自我审查代码
```

### PR 流程

```
1. 创建分支
   ↓
2. 开发功能
   ↓
3. 本地测试
   ↓
4. 提交代码
   ↓
5. 推送到远程
   ↓
6. 创建 PR
   ↓
7. 代码审查
   ↓
8. 修改反馈
   ↓
9. 审查通过
   ↓
10. 合并到目标分支
```

### PR 合并策略

#### Squash and Merge（推荐）
- **用于**: feature 和 bugfix 分支
- **优点**: 保持主分支历史清晰
- **操作**: 将多个提交合并为一个

#### Merge Commit
- **用于**: release 和 hotfix 分支
- **优点**: 保留完整历史
- **操作**: 创建合并提交

#### Rebase and Merge
- **用于**: 小型改动
- **优点**: 线性历史
- **操作**: 变基后合并

---

## 🚀 版本发布流程

### 发布步骤

#### 1. 创建 release 分支

```bash
# 从 develop 创建 release 分支
git checkout develop
git pull origin develop
git checkout -b release/1.0.0
```

#### 2. 更新版本号

更新以下文件中的版本号：
- `Directory.Build.props`
- `CleanTools.SDK/CleanTools.SDK.csproj`
- `CleanTools.UI/Properties/AssemblyInfo.cs`

```bash
git commit -am "chore(release): 更新版本号为 1.0.0"
```

#### 3. 更新 CHANGELOG

```markdown
# CHANGELOG.md

## [1.0.0] - 2025-11-25

### 新增
- 微信清理插件
- QQ 清理插件
- 磁盘分析功能

### 修复
- 修复扫描大文件夹崩溃问题
- 修复内存泄漏

### 变更
- 优化 Everything 查询性能
- 重构插件加载机制
```

```bash
git commit -am "docs(changelog): 更新 1.0.0 版本日志"
```

#### 4. 测试

```bash
# 运行所有测试
dotnet test

# 构建发布版本
dotnet build -c Release

# 手动测试
```

#### 5. 合并到 main

```bash
# 推送 release 分支
git push origin release/1.0.0

# 创建 PR: release/1.0.0 -> main
# 审查通过后合并
```

#### 6. 打标签

```bash
# 切换到 main
git checkout main
git pull origin main

# 创建标签
git tag -a v1.0.0 -m "Release version 1.0.0"

# 推送标签
git push origin v1.0.0
```

#### 7. 合并回 develop

```bash
# 创建 PR: release/1.0.0 -> develop
# 或直接合并
git checkout develop
git merge release/1.0.0
git push origin develop
```

#### 8. 删除 release 分支

```bash
git branch -d release/1.0.0
git push origin --delete release/1.0.0
```

#### 9. 发布 GitHub Release

在 GitHub 上创建 Release：
- Tag: `v1.0.0`
- Title: `CleanTools v1.0.0`
- Description: 从 CHANGELOG 复制
- 附件: 发布包

---

## 👀 代码审查规范

### 审查者职责

1. **功能性**: 代码是否实现了预期功能
2. **正确性**: 逻辑是否正确，有无 bug
3. **可读性**: 代码是否易于理解
4. **可维护性**: 代码是否易于修改
5. **性能**: 是否有性能问题
6. **安全性**: 是否有安全隐患
7. **测试**: 测试是否充分

### 审查清单

#### 代码质量
- [ ] 遵循编码规范
- [ ] 命名清晰合理
- [ ] 注释充分
- [ ] 没有重复代码
- [ ] 方法长度合理
- [ ] 复杂度可控

#### 功能实现
- [ ] 实现了需求
- [ ] 边界条件处理
- [ ] 错误处理完善
- [ ] 日志记录充分

#### 测试
- [ ] 有单元测试
- [ ] 测试覆盖率达标
- [ ] 测试用例充分
- [ ] 所有测试通过

#### 性能
- [ ] 没有性能问题
- [ ] 资源使用合理
- [ ] 没有内存泄漏

#### 安全
- [ ] 没有安全漏洞
- [ ] 输入验证充分
- [ ] 权限检查正确

### 审查评论规范

#### ✅ 好的评论

```markdown
**建议**: 这里可以使用 LINQ 简化代码

建议将：
​```csharp
var result = new List<Item>();
foreach (var item in items)
{
    if (item.IsValid)
        result.Add(item);
}
​```

改为：
​```csharp
var result = items.Where(i => i.IsValid).ToList();
​```

**问题**: 这里可能导致空引用异常

在第 42 行，`user.Name` 可能为 null，建议添加空检查：
​```csharp
if (user?.Name != null)
{
    // ...
}
​```

**赞**: 这个实现很优雅！

使用策略模式很好地解决了这个问题，代码清晰易懂。
```

#### ❌ 不好的评论

```markdown
# 太简单，没有说明
"这里有问题"

# 太主观
"这段代码写得很烂"

# 没有建设性
"重写这段代码"
```

### 审查优先级

| 优先级 | 说明 | 标签 |
|--------|------|------|
| 🔴 必须修改 | 严重问题，必须修复 | `P0: Critical` |
| 🟡 建议修改 | 重要问题，强烈建议修复 | `P1: Important` |
| 🟢 可选修改 | 小问题，可以考虑修改 | `P2: Nice to have` |
| 💬 讨论 | 需要讨论的问题 | `Discussion` |

---

## 📊 工作流示例

### 开发新功能

```bash
# 1. 更新 develop 分支
git checkout develop
git pull origin develop

# 2. 创建 feature 分支
git checkout -b feature/wechat-plugin

# 3. 开发功能
# ... 编码 ...

# 4. 提交代码
git add .
git commit -m "feat(plugin): 添加微信清理插件

- 支持缓存文件清理
- 支持图片和语音清理
- 添加配置界面"

# 5. 推送到远程
git push origin feature/wechat-plugin

# 6. 创建 PR
# 在 GitHub 上创建 PR: feature/wechat-plugin -> develop

# 7. 代码审查和修改
# ... 根据反馈修改 ...

# 8. PR 合并后删除分支
git checkout develop
git pull origin develop
git branch -d feature/wechat-plugin
```

### 修复 Bug

```bash
# 1. 创建 bugfix 分支
git checkout develop
git checkout -b bugfix/scan-crash

# 2. 修复 bug
# ... 编码 ...

# 3. 提交
git commit -am "fix(scan): 修复扫描大文件夹时崩溃

当扫描包含超过 10000 个文件的文件夹时崩溃。
使用流式处理解决。

Fixes #456"

# 4. 推送并创建 PR
git push origin bugfix/scan-crash
```

### 紧急修复

```bash
# 1. 从 main 创建 hotfix 分支
git checkout main
git pull origin main
git checkout -b hotfix/critical-bug

# 2. 修复问题
# ... 编码 ...

# 3. 提交
git commit -am "fix(security): 修复严重安全漏洞

修复可能导致数据泄露的安全问题。

Fixes #789"

# 4. 合并到 main
git checkout main
git merge hotfix/critical-bug
git push origin main

# 5. 打标签
git tag -a v1.0.1 -m "Hotfix version 1.0.1"
git push origin v1.0.1

# 6. 合并到 develop
git checkout develop
git merge hotfix/critical-bug
git push origin develop

# 7. 删除 hotfix 分支
git branch -d hotfix/critical-bug
```

---

## 🛠️ Git 配置建议

### 全局配置

```bash
# 设置用户信息
git config --global user.name "Your Name"
git config --global user.email "your.email@example.com"

# 设置默认编辑器
git config --global core.editor "code --wait"

# 设置默认分支名
git config --global init.defaultBranch main

# 启用颜色
git config --global color.ui auto

# 设置合并工具
git config --global merge.tool vscode
```

### Git Hooks

#### pre-commit (代码检查)

```bash
#!/bin/sh
# .git/hooks/pre-commit

# 运行代码格式化
dotnet format --verify-no-changes

# 运行代码分析
dotnet build /p:TreatWarningsAsErrors=true

# 运行测试
dotnet test
```

---

**最后更新**: 2025-11-25  
**维护者**: CleanTools Team  
**版本**: v1.0.0
