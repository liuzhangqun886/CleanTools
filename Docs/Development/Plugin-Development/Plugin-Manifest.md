# plugin.json 规范

## 完整示例

```json
{
  "id": "com.cleantools.official.browser",
  "name": "浏览器清理",
  "version": "1.0.0",
  "author": "CleanTools Team",
  "description": "清理浏览器缓存、历史记录和 Cookies",
  "website": "https://github.com/cleantools",
  "license": "MIT",
  "source": "Official",
  "category": "browser",
  "icon": "browser.png",
  "tags": ["browser", "cache", "privacy"],
  
  "assembly": {
    "main": "BrowserCleaner.dll",
    "entryClass": "BrowserCleaner.BrowserCleanerPlugin"
  },
  
  "compatibility": {
    "minHostVersion": "1.0.0",
    "maxHostVersion": "2.0.0"
  },
  
  "dependencies": [
    {
      "name": "com.cleantools.core",
      "version": "1.0.0"
    }
  ],
  
  "permissions": {
    "filesystem": {
      "read": true,
      "write": true,
      "delete": true,
      "paths": [
        "%LOCALAPPDATA%\\Google\\Chrome",
        "%LOCALAPPDATA%\\Microsoft\\Edge"
      ]
    },
    "registry": {
      "read": true,
      "write": false,
      "keys": []
    },
    "network": {
      "enabled": false
    },
    "system": {
      "processInfo": true,
      "serviceControl": false,
      "environmentVariables": true
    }
  },
  
  "cleanItems": [
    {
      "id": "chrome-cache",
      "name": "Chrome 缓存",
      "description": "浏览器缓存文件",
      "icon": "chrome",
      "enabled": true,
      "subItems": [
        {
          "id": "chrome-cache-files",
          "name": "缓存文件",
          "path": "%LOCALAPPDATA%\\Google\\Chrome\\User Data\\Default\\Cache",
          "enabled": true
        }
      ]
    }
  ],
  
  "settings": {
    "configFile": "config.json",
    "settingsPage": "SettingsPage.xaml"
  }
}
```

## 字段说明

### 必填字段

| 字段 | 类型 | 说明 |
|------|------|------|
| `id` | string | 插件唯一标识符，格式：`com.{author}.{type}.{name}` |
| `name` | string | 插件显示名称 |
| `version` | string | 版本号，遵循 SemVer（如 `1.0.0`） |
| `author` | string | 作者名称 |
| `assembly.main` | string | 主程序集文件名 |
| `assembly.entryClass` | string | 入口类完整名称 |

### 可选字段

| 字段 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `description` | string | "" | 插件描述 |
| `website` | string | null | 项目网站 |
| `license` | string | "MIT" | 许可证 |
| `source` | string | "Community" | 来源：BuiltIn/Official/Community |
| `category` | string | "cleaner" | 分类 |
| `icon` | string | null | 图标文件 |
| `tags` | string[] | [] | 标签列表 |

### compatibility

| 字段 | 类型 | 说明 |
|------|------|------|
| `minHostVersion` | string | 最低宿主版本要求 |
| `maxHostVersion` | string | 最高宿主版本（可选） |

### dependencies

依赖其他插件：

```json
{
  "name": "com.other.plugin",
  "version": "1.0.0"
}
```

### permissions

权限声明，用于安全审计：

- `filesystem`: 文件系统访问权限
- `registry`: 注册表访问权限
- `network`: 网络访问权限
- `system`: 系统权限

### cleanItems

预定义的清理项，可在 UI 中显示和配置。

## ID 命名规范

- 内置插件：`com.cleantools.builtin.{name}`
- 官方插件：`com.cleantools.official.{name}`
- 社区插件：`com.{author}.{name}`

## 版本规范

遵循语义化版本（SemVer）：

- `MAJOR.MINOR.PATCH`
- 例如：`1.0.0`、`2.1.3`
