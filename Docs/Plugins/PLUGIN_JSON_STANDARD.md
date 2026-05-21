# plugin.json 统一规范

**版本**: 1.0  
**日期**: 2025-12-05  
**状态**: 标准文档  

---

## 概述

所有CleanTools插件的 `plugin.json` 必须遵循本规范，确保格式统一、结构清晰。

---

## 标准格式

### 完整模板

```json
{
  "id": "com.cleantools.builtin.{plugin-name}",
  "name": "插件显示名称",
  "version": "1.0.0",
  "author": "CleanTools Official",
  "description": "简短描述",
  "category": "分类名称",
  "icon": "IconName",
  "enabled": true,
  "source": "BuiltIn",
  "cleanItems": [
    {
      "id": "item-id",
      "name": "清理项名称",
      "description": "清理项描述",
      "icon": "IconName",
      "enabled": true,
      "requiresDetection": false,
      "subItems": [
        {
          "id": "subitem-id",
          "name": "子项名称",
          "description": "子项描述",
          "enabled": true,
          "paths": [
            "%WINDIR%\\Path",
            "%LocalAppData%\\Path"
          ],
          "estimatedSize": "100MB",
          "patterns": ["*.ext", "*.tmp"]
        }
      ]
    }
  ]
}
```

---

## 字段说明

### 顶级字段

| 字段 | 类型 | 必需 | 说明 |
|------|------|------|------|
| `id` | string | ✅ | 插件唯一ID，格式: `com.cleantools.builtin.{name}` |
| `name` | string | ✅ | 插件显示名称（中文） |
| `version` | string | ✅ | 版本号，格式: `1.0.0` |
| `author` | string | ✅ | 作者，官方插件填 `CleanTools Official` |
| `description` | string | ✅ | 简短描述（一句话） |
| `category` | string | ✅ | 分类，如 `浏览器清理`、`系统清理` |
| `icon` | string | ✅ | Material Design图标名称 |
| `enabled` | boolean | ✅ | 默认启用状态 |
| `source` | string | ✅ | 来源，官方插件填 `BuiltIn` |
| `cleanItems` | array | ✅ | 清理项数组 |

### cleanItems 字段

| 字段 | 类型 | 必需 | 说明 |
|------|------|------|------|
| `id` | string | ✅ | 清理项ID |
| `name` | string | ✅ | 清理项名称 |
| `description` | string | ✅ | 清理项描述 |
| `icon` | string | ✅ | 图标名称 |
| `enabled` | boolean | ✅ | 默认启用 |
| `requiresDetection` | boolean | ✅ | 是否需要检测（如检测浏览器是否安装） |
| `subItems` | array | ✅ | 子项数组 |

### subItems 字段

| 字段 | 类型 | 必需 | 说明 |
|------|------|------|------|
| `id` | string | ✅ | 子项ID |
| `name` | string | ✅ | 子项名称 |
| `description` | string | ✅ | 子项描述 |
| `enabled` | boolean | ✅ | 默认启用 |
| `paths` | array | ✅ | 扫描路径数组，支持环境变量 |
| `estimatedSize` | string | ✅ | 预估大小（用于显示） |
| `patterns` | array | ✅ | 文件模式数组，如 `["*.tmp", "*.log"]` |

---

## 命名规范

### ID命名
- 插件ID: `com.cleantools.builtin.{plugin-name}` (全小写，用下划线分隔)
- 清理项ID: `{category}_{type}` (全小写)
- 子项ID: `{category}_{type}_{detail}` (全小写)

### 名称命名
- 使用中文
- 简洁明了
- 不超过20个字符

### 图标命名
- 使用Material Design图标
- 常用图标：Browser、Folder、Trash、Settings、Flash等

---

## 分类标准

### 官方分类
- `浏览器清理` - 浏览器相关清理
- `系统清理` - Windows系统清理
- `自定义` - 用户自定义扫描
- `其他` - 其他功能

---

## 路径规范

### 环境变量
- `%WINDIR%` - Windows目录
- `%TEMP%` - 临时文件目录
- `%LocalAppData%` - 用户本地数据
- `%AppData%` - 用户应用数据
- `%ProgramFiles%` - 程序文件目录

### 路径示例
```json
"paths": [
  "%WINDIR%\\Temp",
  "%LocalAppData%\\Google\\Chrome\\User Data\\Default\\Cache",
  "%TEMP%\\*"
]
```

---

## 模式规范

### 文件模式
- `*` - 所有文件
- `*.ext` - 特定扩展名
- `prefix*` - 前缀匹配
- `*suffix` - 后缀匹配

### 模式示例
```json
"patterns": [
  "*",           // 所有文件
  "*.tmp",       // 临时文件
  "*.log",       // 日志文件
  "Cookies*"     // Cookie文件
]
```

---

## 验证规则

### 必填项检查
- [ ] id 不为空
- [ ] name 不为空
- [ ] version 格式正确 (X.Y.Z)
- [ ] author 不为空
- [ ] description 不为空
- [ ] category 不为空
- [ ] icon 不为空
- [ ] cleanItems 数组不为空

### 格式检查
- [ ] JSON格式有效
- [ ] 所有字符串使用双引号
- [ ] 没有尾部逗号
- [ ] 缩进使用2个空格

### 逻辑检查
- [ ] id 唯一性
- [ ] 路径使用环境变量
- [ ] 模式格式正确
- [ ] 图标名称有效

---

## 插件类型与 source 字段

| 类型 | source 值 | ID 格式 | 目录位置 |
|------|-----------|---------|----------|
| 内置插件 | `BuiltIn` | `com.cleantools.builtin.{name}` | `src/Plugins/` |
| 官方插件 | `Official` | `com.cleantools.official.{name}` | `plugins/Official/` |
| 社区插件 | `Community` | `com.{author}.{name}` | `plugins/Community/` |

---

## 示例

### 示例1：内置插件（BuiltIn）

```json
{
  "id": "com.cleantools.builtin.browser",
  "name": "浏览器清理",
  "version": "1.0.0",
  "author": "CleanTools Official",
  "description": "清理主流浏览器的缓存、Cookie等数据",
  "category": "浏览器清理",
  "icon": "Browser",
  "enabled": true,
  "source": "BuiltIn",
  "cleanItems": [
    {
      "id": "chrome",
      "name": "Google Chrome",
      "description": "清理Chrome浏览器数据",
      "icon": "GoogleChrome",
      "enabled": true,
      "requiresDetection": true,
      "subItems": [
        {
          "id": "chrome_cache",
          "name": "缓存文件",
          "description": "浏览器缓存的网页资源",
          "enabled": true,
          "paths": [
            "%LocalAppData%\\Google\\Chrome\\User Data\\Default\\Cache"
          ],
          "estimatedSize": "500MB",
          "patterns": ["*"]
        }
      ]
    }
  ]
}
```

### 示例2：官方插件（Official）

```json
{
  "id": "com.cleantools.official.officeclean",
  "name": "Office 专清",
  "version": "1.0.0",
  "author": "CleanTools Official",
  "description": "清理 Microsoft Office 临时文件和缓存",
  "category": "软件清理",
  "icon": "FileDocument",
  "enabled": true,
  "source": "Official",
  "assembly": {
    "main": "OfficeCleanPlugin.dll",
    "entryClass": "CleanTools.Plugins.Official.OfficeClean.OfficeCleanPlugin"
  },
  "cleanItems": []
}
```

### 示例3：社区插件（Community）

```json
{
  "id": "com.example.cleaner",
  "name": "示例清理插件",
  "version": "1.0.0",
  "author": "Your Name",
  "description": "这是一个示例社区插件",
  "category": "示例",
  "icon": "Broom",
  "enabled": true,
  "source": "Community",
  "assembly": {
    "main": "ExamplePlugin.dll",
    "entryClass": "CleanTools.Plugins.Community.ExamplePlugin.ExampleCleanerPlugin"
  },
  "cleanItems": [
    {
      "id": "example-cache",
      "name": "示例缓存",
      "description": "ExampleApp 的缓存文件",
      "icon": "Folder",
      "enabled": true,
      "requiresDetection": false,
      "subItems": [
        {
          "id": "example_cache_files",
          "name": "缓存文件",
          "description": "应用缓存",
          "enabled": true,
          "paths": ["%LOCALAPPDATA%\\ExampleApp\\Cache"],
          "estimatedSize": "100MB",
          "patterns": ["*.tmp", "*.cache"]
        }
      ]
    }
  ]
}
```

---

## 检查清单

在提交plugin.json前，请检查：

- [ ] JSON格式有效（可用在线工具验证）
- [ ] 所有必填字段都有值
- [ ] ID格式正确
- [ ] 版本号格式正确 (X.Y.Z)
- [ ] 路径使用环境变量
- [ ] 图标名称有效
- [ ] 中文描述清晰
- [ ] 没有多余的字段

---

## 常见错误

### ❌ 错误1：ID格式不对
```json
"id": "browser"  // 错误
"id": "com.cleantools.builtin.browser"  // 正确
```

### ❌ 错误2：版本号格式不对
```json
"version": "1"  // 错误
"version": "1.0.0"  // 正确
```

### ❌ 错误3：路径没有使用环境变量
```json
"paths": ["C:\\Windows\\Temp"]  // 错误
"paths": ["%WINDIR%\\Temp"]  // 正确
```

### ❌ 错误4：JSON格式错误
```json
{
  "id": "com.cleantools.builtin.test",
  "name": "测试",  // 尾部逗号
}
```

---

## 更新历史

| 版本 | 日期 | 说明 |
|------|------|------|
| 1.0 | 2025-12-05 | 初始版本 |
| 1.1 | 2025-12-10 | 添加三种插件类型示例 |

---

**维护者**: CleanTools Team  
**最后更新**: 2025-12-10
