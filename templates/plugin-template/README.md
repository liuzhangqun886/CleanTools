# CleanTools 插件模板

这是一个 CleanTools 清理插件的项目模板。

## 快速开始

### 1. 复制模板

将此目录复制到你的工作目录，并重命名：

```bash
cp -r templates/plugin-template MyAwesomePlugin
cd MyAwesomePlugin
```

### 2. 自定义配置

#### 修改 plugin.json

更新以下字段：

- `id`: 插件唯一标识符（格式：`com.yourname.pluginname`）
- `name`: 插件显示名称
- `author`: 你的名字
- `description`: 插件描述
- `assembly.main`: 程序集文件名
- `assembly.entryClass`: 入口类完整名称

#### 修改 .csproj

更新项目名称和程序集名称：

```xml
<RootNamespace>MyAwesomePlugin</RootNamespace>
<AssemblyName>MyAwesomePlugin</AssemblyName>
```

#### 修改插件类

1. 重命名 `MyCleanerPlugin.cs` 为你的插件名
2. 更新命名空间和类名
3. 更新 `PluginInfo` 属性
4. 实现 `ScanAsync` 和 `CleanAsync` 方法

### 3. 编译

```bash
dotnet build -c Release
```

### 4. 部署

将编译输出复制到 CleanTools 插件目录：

```bash
# 社区插件
cp -r bin/Release/net8.0-windows/* /path/to/CleanTools/plugins/Community/MyAwesomePlugin/
```

## 项目结构

```
MyAwesomePlugin/
├── MyCleanerPlugin.csproj    # 项目文件
├── MyCleanerPlugin.cs        # 插件主类
├── plugin.json               # 插件清单
└── README.md                 # 说明文档
```

## 开发指南

### 扫描逻辑

在 `ScanAsync` 方法中实现文件扫描逻辑：

```csharp
public override async Task<PluginScanResult> ScanAsync(...)
{
    var items = new List<CleanItem>();
    
    // 你的扫描逻辑
    foreach (var file in GetFilesToScan())
    {
        items.Add(new CleanItem
        {
            Path = file,
            Name = Path.GetFileName(file),
            Size = new FileInfo(file).Length,
            Type = CleanItemType.File
        });
    }
    
    return new PluginScanResult { Items = items };
}
```

### 清理逻辑

在 `CleanAsync` 方法中实现文件清理逻辑：

```csharp
public override async Task<CleanResult> CleanAsync(...)
{
    foreach (var item in items)
    {
        File.Delete(item.Path);
    }
    
    return new CleanResult { Success = true };
}
```

### 使用配置

```csharp
// 读取配置
var value = Context?.Configuration.Get<string>("key", "default");

// 保存配置
Context?.Configuration.Set("key", "value");
await Context?.Configuration.SaveAsync();
```

### 日志记录

```csharp
Context?.Logger.LogInformation("信息");
Context?.Logger.LogWarning("警告");
Context?.Logger.LogError(ex, "错误");
```

## 测试

1. 编译插件
2. 复制到 `plugins/Community/` 目录
3. 启动 CleanTools
4. 在插件页面查看你的插件
5. 运行扫描和清理测试

## 发布

### 社区发布

1. 在 GitHub 创建仓库
2. 添加 `cleantools-plugin` 标签
3. 创建 Release 并上传编译后的文件

### 官方认证

如果你希望插件获得官方认证：

1. 确保代码质量和安全性
2. 提交 Pull Request 到官方仓库
3. 等待审核

## 资源

- [插件开发文档](../../Docs/Development/Plugin-Development/)
- [API 参考](../../Docs/Development/Plugin-Development/API-Reference.md)
- [最佳实践](../../Docs/Development/Plugin-Development/Best-Practices.md)

## 许可证

MIT License
