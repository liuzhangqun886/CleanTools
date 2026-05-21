# 版本号管理

## 版本号位置

版本号统一定义在 `Directory.Build.props` 文件中：

```xml
<PropertyGroup>
  <Version>1.0.0</Version>
</PropertyGroup>
```

所有子项目自动继承此版本号。

## 更新版本号

修改 `Directory.Build.props` 中的 `<Version>` 值即可：

```bash
# 查看当前版本
grep -o '<Version>[^<]*</Version>' Directory.Build.props

# 手动编辑文件更新版本
```

## 版本号规范

采用语义化版本 (SemVer)：`主版本.次版本.修订号`

- **主版本**: 不兼容的 API 变更
- **次版本**: 向后兼容的功能新增
- **修订号**: 向后兼容的问题修复

## 发布流程

```powershell
# 1. 更新版本号 (编辑 Directory.Build.props)

# 2. 执行发布脚本
.\scripts\publish.ps1

# 3. 发布便携版 + 精简版
.\scripts\publish.ps1 -Mode all -Platform x64

# 4. 同时创建自解压包
.\scripts\publish.ps1 -Mode all -CreateSfx
```

## 发布脚本参数

| 参数 | 说明 | 可选值 |
|------|------|--------|
| `-Mode` | 发布模式 | `all`(默认), `portable`, `netreq` |
| `-Platform` | 目标平台 | `x64`(默认), `arm64`, `all` |
| `-CreateSfx` | 创建自解压包 | 开关参数 |
| `-SkipBuild` | 跳过构建 | 开关参数 |

## 输出文件

发布后在 `publish/` 目录生成：

```
publish/
├── CleanTools-v1.0.0-win-x64-portable.zip    # 便携版 (含 .NET 运行时)
├── CleanTools-v1.0.0-win-x64-portable.zip.sha256
├── CleanTools-v1.0.0-win-x64-netreq.zip      # 精简版 (需安装 .NET 8)
├── CleanTools-v1.0.0-win-x64-netreq.zip.sha256
├── CleanTools-v1.0.0-win-x64-portable.exe    # 自解压包 (可选)
└── README.md                                  # 发布说明
```

## 版本号引用

代码中获取版本号：

```csharp
// 方式1: 程序集版本
var version = Assembly.GetExecutingAssembly().GetName().Version;

// 方式2: 文件版本
var fileVersion = FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location);
```
