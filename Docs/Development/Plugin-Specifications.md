# CleanTools 插件开发规范

> 版本: v1.0.0 | 最后更新: 2025-11-25

## 📋 目录

- [插件规范总览](#插件规范总览)
- [插件清单规范](#插件清单规范)
- [插件接口规范](#插件接口规范)
- [规则配置规范](#规则配置规范)
- [权限系统规范](#权限系统规范)
- [本地化规范](#本地化规范)
- [打包发布规范](#打包发布规范)
- [版本管理规范](#版本管理规范)

---

## 🎯 插件规范总览

### 插件必须满足的要求

1. ✅ **实现 ICleanerPlugin 接口**
2. ✅ **提供 plugin.json 清单文件**
3. ✅ **声明所需权限**
4. ✅ **遵循命名规范**
5. ✅ **提供完整的 XML 文档注释**
6. ✅ **通过插件验证器检查**
7. ✅ **包含 README.md 说明文档**

### 插件目录结构

```
MyPlugin/
├── MyPlugin.dll                    # 主程序集（必需）
├── plugin.json                     # 插件清单（必需）
├── rules.json                      # 规则配置（可选）
├── icon.png                        # 插件图标（推荐）
├── README.md                       # 说明文档（推荐）
├── LICENSE                         # 许可证（推荐）
├── CHANGELOG.md                    # 更新日志（推荐）
│
├── Localization/                   # 本地化（可选）
│   ├── zh-CN.json
│   └── en-US.json
│
└── Assets/                         # 资源文件（可选）
    ├── images/
    └── templates/
```

---

## 📄 插件清单规范

### plugin.json 完整示例

```json
{
  "$schema": "https://cleantools.com/schemas/plugin-v1.json",
  
  "id": "com.example.myplugin",
  "name": "我的清理插件",
  "version": "1.0.0",
  "author": "Your Name",
  "email": "your.email@example.com",
  "homepage": "https://github.com/yourname/myplugin",
  "repository": "https://github.com/yourname/myplugin.git",
  "license": "MIT",
  "description": "清理特定软件的缓存和临时文件",
  "tags": ["cache", "temp", "custom"],
  
  "apiVersion": "1.0",
  "minHostVersion": "1.0.0",
  "maxHostVersion": "2.0.0",
  
  "category": "custom",
  "priority": 50,
  "icon": "icon.png",
  
  "entry": {
    "assembly": "MyPlugin.dll",
    "type": "MyCompany.MyPlugin.MyCleanerPlugin",
    "method": "CreateInstance"
  },
  
  "permissions": [
    "filesystem.read",
    "filesystem.delete",
    "everything.search",
    "registry.read"
  ],
  
  "dependencies": [
    {
      "id": "com.cleantools.core",
      "version": ">=1.0.0 <2.0.0"
    }
  ],
  
  "configuration": {
    "schema": "config-schema.json",
    "defaults": {
      "enableCache": true,
      "retentionDays": 30,
      "maxSize": 1073741824
    }
  },
  
  "rules": "rules.json",
  
  "localization": {
    "zh-CN": "Localization/zh-CN.json",
    "en-US": "Localization/en-US.json"
  },
  
  "metadata": {
    "screenshots": [
      "screenshots/1.png",
      "screenshots/2.png"
    ],
    "documentation": "README.md",
    "changelog": "CHANGELOG.md"
  }
}
```

### 字段说明

#### 基本信息（必需）

| 字段 | 类型 | 必需 | 说明 | 示例 |
|------|------|------|------|------|
| `id` | string | ✅ | 插件唯一标识，反向域名格式 | `com.example.myplugin` |
| `name` | string | ✅ | 插件显示名称 | `我的清理插件` |
| `version` | string | ✅ | 语义化版本号 | `1.0.0` |
| `author` | string | ✅ | 作者名称 | `Your Name` |
| `description` | string | ✅ | 插件描述（< 200 字符） | `清理特定软件...` |

#### API 兼容性（必需）

| 字段 | 类型 | 必需 | 说明 |
|------|------|------|------|
| `apiVersion` | string | ✅ | 使用的 SDK API 版本 |
| `minHostVersion` | string | ✅ | 最低宿主版本 |
| `maxHostVersion` | string | ❌ | 最高宿主版本 |

#### 分类和优先级

| 字段 | 类型 | 必需 | 说明 | 可选值 |
|------|------|------|------|--------|
| `category` | string | ✅ | 插件分类 | `system`, `browser`, `social`, `office`, `development`, `media`, `gaming`, `custom` |
| `priority` | int | ❌ | 执行优先级（0-100，默认 50） | `0-100` |

#### 入口点（必需）

```json
"entry": {
  "assembly": "MyPlugin.dll",           // 程序集文件名
  "type": "Namespace.ClassName",        // 完整类型名
  "method": "CreateInstance"            // 可选：工厂方法
}
```

#### 权限声明（必需）

```json
"permissions": [
  "filesystem.read",        // 读取文件系统
  "filesystem.write",       // 写入文件系统
  "filesystem.delete",      // 删除文件
  "registry.read",          // 读取注册表
  "registry.write",         // 写入注册表
  "everything.search",      // 使用 Everything 搜索
  "network.access",         // 网络访问
  "process.access",         // 进程访问
  "system.info"            // 系统信息
]
```

---

## 🔌 插件接口规范

### 必须实现的接口

```csharp
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;

namespace MyCompany.MyPlugin
{
    /// <summary>
    /// 我的清理插件
    /// </summary>
    [Plugin(
        Id = "com.example.myplugin",
        Name = "我的清理插件",
        Category = "custom"
    )]
    [PluginPermission(PluginPermission.FileSystemRead)]
    [PluginPermission(PluginPermission.FileSystemDelete)]
    [PluginPermission(PluginPermission.EverythingSearch)]
    public class MyCleanerPlugin : BaseCleanerPlugin
    {
        private IPluginContext _context;
        
        /// <summary>
        /// 插件信息（必需）
        /// </summary>
        public override PluginInfo Info => new()
        {
            Id = "com.example.myplugin",
            Name = "我的清理插件",
            Version = new Version(1, 0, 0),
            Author = "Your Name",
            Description = "清理特定软件的缓存和临时文件",
            Category = "custom",
            Icon = "pack://application:,,,/MyPlugin;component/Assets/icon.png"
        };
        
        /// <summary>
        /// 初始化插件（必需）
        /// </summary>
        public override async Task InitializeAsync(IPluginContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            
            // 初始化逻辑
            _context.Logger.Info($"插件 {Info.Name} 初始化成功");
            
            await Task.CompletedTask;
        }
        
        /// <summary>
        /// 检查是否支持当前环境（必需）
        /// </summary>
        public override async Task<bool> IsSupportedAsync()
        {
            // 检查软件是否安装
            var appPath = GetApplicationPath();
            var isInstalled = Directory.Exists(appPath);
            
            _context.Logger.Debug($"应用程序路径: {appPath}, 已安装: {isInstalled}");
            
            return await Task.FromResult(isInstalled);
        }
        
        /// <summary>
        /// 扫描可清理项（必需）
        /// </summary>
        public override async Task<ScanResult> ScanAsync(
            ScanOptions options,
            IProgress<ScanProgress> progress,
            CancellationToken cancellationToken)
        {
            var items = new List<CleanItem>();
            
            try
            {
                // 报告进度
                progress?.Report(new ScanProgress
                {
                    Status = "正在扫描缓存文件...",
                    Percentage = 0
                });
                
                // 使用 Everything 搜索
                var cacheFiles = await _context.EverythingService
                    .SearchAsync("path:MyApp *.cache");
                
                foreach (var file in cacheFiles)
                {
                    // 检查取消
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    // 检查路径安全性
                    if (!_context.FileService.IsSafePath(file.FullPath))
                        continue;
                    
                    items.Add(new CleanItem
                    {
                        Name = file.Name,
                        Path = file.FullPath,
                        Size = file.Size,
                        Type = CleanItemType.File,
                        Category = "缓存文件",
                        Description = "应用程序缓存",
                        CanClean = true,
                        Risk = RiskLevel.Low
                    });
                }
                
                // 报告完成
                progress?.Report(new ScanProgress
                {
                    Status = "扫描完成",
                    Percentage = 100,
                    ItemsFound = items.Count
                });
                
                return new ScanResult
                {
                    Items = items,
                    TotalSize = items.Sum(i => i.Size),
                    Success = true,
                    Message = $"找到 {items.Count} 个可清理项"
                };
            }
            catch (Exception ex)
            {
                _context.Logger.Error("扫描失败", ex);
                
                return new ScanResult
                {
                    Success = false,
                    Message = $"扫描失败: {ex.Message}"
                };
            }
        }
        
        /// <summary>
        /// 执行清理（必需）
        /// </summary>
        public override async Task<CleanResult> CleanAsync(
            IEnumerable<CleanItem> items,
            CleanOptions options,
            IProgress<CleanProgress> progress,
            CancellationToken cancellationToken)
        {
            var result = new CleanResult();
            var itemList = items.ToList();
            
            for (int i = 0; i < itemList.Count; i++)
            {
                var item = itemList[i];
                
                try
                {
                    // 检查取消
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    // 报告进度
                    progress?.Report(new CleanProgress
                    {
                        CurrentFile = item.Path,
                        ProcessedItems = i,
                        TotalItems = itemList.Count,
                        Percentage = (int)((double)i / itemList.Count * 100)
                    });
                    
                    // 执行删除
                    var deleted = await _context.FileService.DeleteFileAsync(
                        item.Path,
                        options.MoveToRecycleBin
                    );
                    
                    if (deleted)
                    {
                        result.CleanedItems++;
                        result.FreedSpace += item.Size;
                        _context.Logger.Info($"已删除: {item.Path}");
                    }
                    else
                    {
                        result.FailedItems.Add(item);
                        _context.Logger.Warning($"删除失败: {item.Path}");
                    }
                }
                catch (Exception ex)
                {
                    result.FailedItems.Add(item);
                    _context.Logger.Error($"删除文件时出错: {item.Path}", ex);
                }
            }
            
            result.Success = result.FailedItems.Count == 0;
            result.Message = $"成功清理 {result.CleanedItems} 项，释放 {FormatSize(result.FreedSpace)}";
            
            return result;
        }
        
        /// <summary>
        /// 获取配置界面（可选）
        /// </summary>
        public override object GetConfigurationUI()
        {
            // 返回 WPF UserControl 或 null
            return null;
        }
        
        /// <summary>
        /// 插件卸载时调用（可选）
        /// </summary>
        public override async Task DisposeAsync()
        {
            _context.Logger.Info($"插件 {Info.Name} 已卸载");
            await Task.CompletedTask;
        }
        
        // 私有辅助方法
        private string GetApplicationPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MyApp"
            );
        }
        
        private string FormatSize(long bytes)
        {
            return _context.FileService.FormatSize(bytes);
        }
    }
}
```

---

## 📋 规则配置规范

### rules.json 格式

```json
{
  "$schema": "https://cleantools.com/schemas/rules-v1.json",
  "version": "1.0",
  "rules": [
    {
      "id": "cache-files",
      "name": "缓存文件",
      "description": "应用程序缓存文件",
      "enabled": true,
      "type": "EverythingQuery",
      "pattern": "path:MyApp *.cache",
      "category": "缓存",
      "risk": "low",
      "minSize": 0,
      "daysOld": null,
      "excludes": [
        "*important.cache"
      ],
      "requireConfirm": false
    },
    {
      "id": "temp-files",
      "name": "临时文件",
      "description": "临时文件（超过 7 天）",
      "enabled": true,
      "type": "FilePath",
      "pattern": "%LOCALAPPDATA%\\MyApp\\Temp\\*",
      "category": "临时文件",
      "risk": "low",
      "minSize": 1048576,
      "daysOld": 7,
      "excludes": [],
      "requireConfirm": false
    },
    {
      "id": "log-files",
      "name": "日志文件",
      "description": "旧的日志文件",
      "enabled": true,
      "type": "EverythingQuery",
      "pattern": "path:MyApp\\Logs *.log",
      "category": "日志",
      "risk": "low",
      "minSize": 0,
      "daysOld": 30,
      "excludes": [],
      "requireConfirm": false
    },
    {
      "id": "user-data",
      "name": "用户数据备份",
      "description": "用户数据备份文件（谨慎删除）",
      "enabled": false,
      "type": "FilePath",
      "pattern": "%APPDATA%\\MyApp\\Backup\\*",
      "category": "备份",
      "risk": "high",
      "minSize": 0,
      "daysOld": 90,
      "excludes": [],
      "requireConfirm": true
    }
  ]
}
```

### 规则字段说明

| 字段 | 类型 | 必需 | 说明 |
|------|------|------|------|
| `id` | string | ✅ | 规则唯一标识 |
| `name` | string | ✅ | 规则显示名称 |
| `description` | string | ✅ | 规则描述 |
| `enabled` | bool | ✅ | 是否启用 |
| `type` | string | ✅ | 规则类型：`EverythingQuery`, `FilePath`, `Registry`, `Custom` |
| `pattern` | string | ✅ | 匹配模式 |
| `category` | string | ✅ | 分类 |
| `risk` | string | ✅ | 风险级别：`low`, `medium`, `high` |
| `minSize` | long | ❌ | 最小文件大小（字节） |
| `daysOld` | int | ❌ | 文件天数（超过此天数才清理） |
| `excludes` | array | ❌ | 排除模式 |
| `requireConfirm` | bool | ❌ | 是否需要用户确认 |

---

## 🔒 权限系统规范

### 权限级别

| 权限 | 说明 | 风险 |
|------|------|------|
| `filesystem.read` | 读取文件系统 | 低 |
| `filesystem.write` | 写入文件系统 | 中 |
| `filesystem.delete` | 删除文件 | 高 |
| `registry.read` | 读取注册表 | 低 |
| `registry.write` | 写入注册表 | 高 |
| `everything.search` | 使用 Everything 搜索 | 低 |
| `network.access` | 网络访问 | 中 |
| `process.access` | 进程访问 | 中 |
| `system.info` | 系统信息 | 低 |

### 权限声明方式

#### 方式 1: Attribute 声明

```csharp
[PluginPermission(PluginPermission.FileSystemRead)]
[PluginPermission(PluginPermission.FileSystemDelete)]
[PluginPermission(PluginPermission.EverythingSearch)]
public class MyPlugin : BaseCleanerPlugin
{
    // ...
}
```

#### 方式 2: plugin.json 声明

```json
{
  "permissions": [
    "filesystem.read",
    "filesystem.delete",
    "everything.search"
  ]
}
```

### 权限检查

```csharp
// 插件代码中检查权限
if (!_context.HasPermission(PluginPermission.FileSystemDelete))
{
    throw new UnauthorizedAccessException("没有删除文件的权限");
}
```

---

## 🌍 本地化规范

### 本地化文件格式

**zh-CN.json**:
```json
{
  "plugin": {
    "name": "我的清理插件",
    "description": "清理特定软件的缓存和临时文件"
  },
  "categories": {
    "cache": "缓存文件",
    "temp": "临时文件",
    "logs": "日志文件"
  },
  "messages": {
    "scanning": "正在扫描...",
    "cleaning": "正在清理...",
    "completed": "清理完成",
    "failed": "清理失败"
  },
  "errors": {
    "notInstalled": "未检测到应用程序",
    "noPermission": "权限不足"
  }
}
```

**en-US.json**:
```json
{
  "plugin": {
    "name": "My Cleaner Plugin",
    "description": "Clean cache and temporary files"
  },
  "categories": {
    "cache": "Cache Files",
    "temp": "Temporary Files",
    "logs": "Log Files"
  },
  "messages": {
    "scanning": "Scanning...",
    "cleaning": "Cleaning...",
    "completed": "Completed",
    "failed": "Failed"
  },
  "errors": {
    "notInstalled": "Application not detected",
    "noPermission": "Permission denied"
  }
}
```

### 使用本地化

```csharp
// 获取本地化字符串
var message = _context.GetLocalizedString("messages.scanning");
```

---

## 📦 打包发布规范

### 打包结构

```
MyPlugin-1.0.0.zip
├── MyPlugin.dll
├── plugin.json
├── rules.json
├── icon.png
├── README.md
├── LICENSE
├── CHANGELOG.md
├── Localization/
│   ├── zh-CN.json
│   └── en-US.json
└── Assets/
    └── images/
```

### README.md 模板

```markdown
# 我的清理插件

## 简介
清理特定软件的缓存和临时文件。

## 功能
- 清理缓存文件
- 清理临时文件
- 清理日志文件

## 安装
1. 下载插件包
2. 解压到 CleanTools/Plugins 目录
3. 重启 CleanTools

## 配置
...

## 许可证
MIT License
```

### CHANGELOG.md 模板

```markdown
# 更新日志

## [1.0.0] - 2025-11-25
### 新增
- 初始版本
- 支持缓存文件清理
- 支持临时文件清理

### 修复
- 无

### 变更
- 无
```

---

## 🔢 版本管理规范

### 语义化版本

格式: `MAJOR.MINOR.PATCH`

- **MAJOR**: 不兼容的 API 变更
- **MINOR**: 向后兼容的功能新增
- **PATCH**: 向后兼容的问题修正

### 版本兼容性

```json
{
  "version": "1.2.3",
  "minHostVersion": "1.0.0",
  "maxHostVersion": "2.0.0",
  "dependencies": [
    {
      "id": "com.cleantools.core",
      "version": ">=1.0.0 <2.0.0"
    }
  ]
}
```

---

## ✅ 插件检查清单

发布前检查：

- [ ] 实现所有必需接口
- [ ] 提供完整的 plugin.json
- [ ] 声明所有需要的权限
- [ ] 通过插件验证器
- [ ] 添加 XML 文档注释
- [ ] 提供 README.md
- [ ] 提供 CHANGELOG.md
- [ ] 支持多语言
- [ ] 测试所有功能
- [ ] 处理所有异常
- [ ] 遵循编码规范
- [ ] 通过单元测试

---

**最后更新**: 2025-11-25  
**维护者**: CleanTools Team  
**版本**: v1.0.0
