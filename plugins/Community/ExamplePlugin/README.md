# 示例清理插件 (ExamplePlugin)

这是一个 CleanTools 社区插件模板，演示如何创建自己的清理插件。

## 快速开始

### 1. 复制模板

```bash
# 复制整个 ExamplePlugin 目录
cp -r plugins/Community/ExamplePlugin plugins/Community/MyPlugin
```

### 2. 修改插件标识

编辑以下文件中的插件信息：

**plugin.json:**
```json
{
  "id": "com.yourname.myplugin",  // 修改为你的插件ID
  "name": "我的清理插件",
  "author": "Your Name",
  ...
}
```

**ExampleCleanerPlugin.cs:**
```csharp
public override PluginInfo Info { get; } = new()
{
    Id = "com.yourname.myplugin",  // 与 plugin.json 保持一致
    Name = "我的清理插件",
    ...
};
```

**MyPlugin.csproj:**
```xml
<RootNamespace>CleanTools.Plugins.Community.MyPlugin</RootNamespace>
<AssemblyName>MyPlugin</AssemblyName>
```

### 3. 定义清理项

在 `plugin.json` 的 `cleanItems` 数组中定义要清理的内容：

```json
"cleanItems": [
  {
    "id": "my-cache",
    "name": "我的缓存",
    "description": "应用程序缓存文件",
    "category": "缓存",
    "riskLevel": "Low",
    "paths": [
      "%LOCALAPPDATA%\\MyApp\\Cache"
    ],
    "patterns": ["*.tmp", "*.cache"],
    "enabled": true
  }
]
```

### 4. 编译插件

```bash
cd plugins/Community/MyPlugin
dotnet build
```

编译输出位于 `bin/Debug/net8.0-windows/` 目录。

### 5. 测试插件

启动 CleanTools 应用，你的插件应该会自动加载并显示在插件列表中，带有 [社区] 标签。

## 项目结构

```
ExamplePlugin/
├── ExamplePlugin.csproj      # 项目文件 - 定义依赖和编译选项
├── ExampleCleanerPlugin.cs   # 插件主类 - 实现扫描和清理逻辑
├── plugin.json               # 插件清单 - 定义元数据和清理项
└── README.md                 # 说明文档
```

## 核心概念

### 插件主类

继承 `BaseCleanerPlugin` 并实现两个核心方法：

- `ScanAsync()` - 扫描可清理的文件
- `CleanAsync()` - 执行清理操作

### plugin.json

定义插件的元数据和清理项：

| 字段 | 说明 |
|------|------|
| `id` | 插件唯一标识符，格式：`com.author.pluginname` |
| `source` | 必须设置为 `"Community"` |
| `assembly.main` | 编译后的 DLL 文件名 |
| `assembly.entryClass` | 插件主类的完整类型名 |
| `cleanItems` | 清理项定义数组 |

### 清理项定义

| 字段 | 说明 |
|------|------|
| `id` | 清理项唯一标识 |
| `paths` | 要扫描的目录路径（支持环境变量） |
| `patterns` | 文件匹配模式（如 `*.tmp`） |
| `riskLevel` | 风险等级：`Low`, `Medium`, `High` |

## 常见问题

### 插件未加载

1. 检查 `plugin.json` 格式是否正确
2. 确认 `assembly.entryClass` 与实际类名匹配
3. 查看应用日志获取详细错误信息

### 编译错误

1. 确保 SDK 引用路径正确
2. 检查 .NET 版本是否为 8.0

### 扫描结果为空

1. 确认 `cleanItems.paths` 中的目录存在
2. 检查 `patterns` 是否匹配目标文件

## 许可证

MIT License
