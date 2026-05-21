# CleanTools 项目统一计划

**日期**: 2025-12-05  
**目标**: 统一插件架构、代码质量、项目结构  
**优先级**: 🔴 高  

---

## 📋 当前状态

### 插件现状
- ✅ 9个插件项目存在
- ✅ 8个插件能编译加载
- ❌ 1个插件编译失败（Prefetch）
- ❌ 代码质量不统一
- ❌ 架构设计不一致

### 问题清单
1. **架构混乱** - 有旧插件、新插件、示例插件混在一起
2. **代码质量参差不齐** - 没有统一的编码规范
3. **文档不完整** - 插件开发文档不清晰
4. **测试缺失** - 没有插件单元测试
5. **配置混乱** - plugin.json 格式不统一

---

## 🎯 统一目标

### 第一阶段：清理现有插件（本周）
- [ ] 修复Prefetch编译问题
- [ ] 统一所有插件的plugin.json格式
- [ ] 统一所有插件的代码结构
- [ ] 建立插件编码规范

### 第二阶段：重构核心插件（下周）
- [ ] 重构Browser插件（优先级最高）
- [ ] 重构Chrome插件
- [ ] 重构Edge插件
- [ ] 重构WindowsTemp插件

### 第三阶段：重构其他插件（后续）
- [ ] 重构RecycleBin插件
- [ ] 重构WindowsLogs插件
- [ ] 重构ThumbnailCache插件
- [ ] 重构LargeFiles插件
- [ ] 重构Prefetch插件

### 第四阶段：完整测试和文档（最后）
- [ ] 单元测试覆盖
- [ ] 集成测试
- [ ] 文档完善

---

## 📐 统一标准

### 1. 项目结构
```
CleanTools.Plugin.{Name}/
├── plugin.json                 # 统一格式
├── {Name}Plugin.cs            # 主类
├── Models/                     # 数据模型
├── Services/                   # 业务逻辑
├── README.md                   # 开发文档
└── bin/Debug/net8.0/
    ├── {Name}.dll
    └── plugin.json (复制)
```

### 2. plugin.json 统一格式
```json
{
  "id": "com.cleantools.builtin.{name}",
  "name": "插件名称",
  "version": "1.0.0",
  "description": "描述",
  "author": "CleanTools Official",
  "category": "分类",
  "icon": "IconName",
  "enabled": true,
  "source": "BuiltIn",
  "cleanItems": [...]
}
```

### 3. 代码规范
- 方法长度 ≤ 50行
- 参数数量 ≤ 3-4个
- 使用依赖注入
- 遵循SOLID原则
- 完善的异常处理
- 清晰的日志记录

### 4. 命名规范
- 类名：`{Name}Plugin` (如 BrowserPlugin)
- 接口：`I{Name}Service`
- 方法：PascalCase
- 变量：camelCase

---

## 🚀 执行步骤

### 步骤1：修复编译问题
**目标**: 所有插件都能编译成功

```powershell
# 1. 检查Prefetch项目
cd d:\Work\CleanTools\src\Plugins\CleanTools.Plugin.Prefetch
dotnet build

# 2. 如果失败，查看错误
# 3. 修复或删除该项目
```

### 步骤2：统一plugin.json
**目标**: 所有plugin.json格式一致

- [ ] 查看每个plugin.json
- [ ] 按统一格式重写
- [ ] 验证JSON有效性

### 步骤3：统一代码结构
**目标**: 所有插件代码结构一致

- [ ] 检查每个插件的主类
- [ ] 提取公共代码到基类
- [ ] 统一命名规范

### 步骤4：添加单元测试
**目标**: 每个插件都有基本测试

- [ ] 创建Tests项目
- [ ] 为每个插件添加测试
- [ ] 测试覆盖率 ≥ 60%

### 步骤5：完善文档
**目标**: 每个插件都有完整文档

- [ ] 更新README.md
- [ ] 添加开发指南
- [ ] 添加API文档

---

## 📊 优先级排序

### 🔴 高优先级（必须做）
1. Browser插件 - 浏览器缓存扫描（已修复）
2. Chrome插件 - Chrome清理
3. Edge插件 - Edge清理
4. WindowsTemp插件 - 系统临时文件

### 🟡 中优先级（应该做）
5. RecycleBin插件 - 回收站清理
6. WindowsLogs插件 - 日志清理
7. CustomDirectory插件 - 自定义扫描

### 🟢 低优先级（可以延后）
8. ThumbnailCache插件 - 缩略图缓存
9. LargeFiles插件 - 大文件查找
10. Prefetch插件 - Prefetch清理

---

## ✅ 验收标准

### 编译
- [ ] 所有插件编译无错误
- [ ] 所有插件编译无警告（或仅有必要的警告）

### 加载
- [ ] 所有插件能正常加载
- [ ] 日志显示"插件加载成功"
- [ ] 没有加载失败的插件

### 功能
- [ ] 每个插件都能执行扫描
- [ ] 扫描结果正确
- [ ] 清理功能正常

### 代码质量
- [ ] 遵循编码规范
- [ ] 代码可读性高
- [ ] 异常处理完善

### 文档
- [ ] 每个插件都有README
- [ ] 文档清晰完整
- [ ] 示例代码可用

---

## 🎯 最终目标

完成后的项目应该是：
- ✅ 架构统一清晰
- ✅ 代码质量高
- ✅ 文档完整
- ✅ 易于维护和扩展
- ✅ 符合"机帅不出BUG"的精神

---

**状态**: 待执行  
**下一步**: 确认计划，开始执行第一步
