# Office 专清插件

清理 Microsoft Office 临时文件和缓存的官方示例插件。

## 功能

- 清理 Word 自动恢复文件 (*.asd, *.wbk)
- 清理 Excel 临时文件 (*.xlk, *.xlb)
- 清理 Office 缓存目录
- 清理最近文件记录

## 编译

```bash
cd plugins/Official/OfficeClean
dotnet build
```

编译输出位于 `bin/Debug/net8.0-windows/` 目录。

## 插件结构

```
OfficeClean/
├── OfficeClean.csproj      # 项目文件
├── OfficeCleanPlugin.cs    # 插件主类
├── plugin.json             # 插件清单
└── README.md               # 说明文档
```

## 作为开发参考

此插件可作为第三方插件开发的参考示例：

1. **项目文件** - 展示如何引用 CleanTools.SDK
2. **插件主类** - 展示如何继承 BaseCleanerPlugin 并实现扫描/清理逻辑
3. **plugin.json** - 展示清单文件的完整格式

## 许可证

MIT License
