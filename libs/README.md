# 第三方库目录

此目录用于存放第三方 DLL 文件。

## Everything SDK

### 下载

1. 访问 [Everything SDK 下载页面](https://www.voidtools.com/support/everything/sdk/)
2. 下载 `Everything SDK` (Everything-SDK.zip)
3. 解压后将 `Everything64.dll` 复制到此目录

### 文件说明

- **Everything64.dll** - Everything 64位 SDK DLL
  - 版本要求: 1.4.1 或更高
  - 用途: 提供极速文件搜索功能

### 目录结构

```
libs/
├── README.md           # 本文件
└── Everything64.dll    # Everything SDK (需要手动下载)
```

### 使用说明

1. **下载 Everything64.dll**
   ```bash
   # 从官网下载 Everything SDK
   # https://www.voidtools.com/support/everything/sdk/
   ```

2. **放置文件**
   ```
   将 Everything64.dll 复制到 d:\Work\CleanTools\libs\ 目录
   ```

3. **配置项目**
   ```xml
   <!-- 已在 CleanTools.Core.csproj 中配置 -->
   <ItemGroup>
     <None Include="..\..\libs\Everything64.dll">
       <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
     </None>
   </ItemGroup>
   ```

### 运行时要求

- **Everything 应用程序必须正在运行**
  - 下载地址: https://www.voidtools.com/
  - 安装并运行 Everything
  - 确保数据库已加载完成

### 许可证

Everything SDK 采用 MIT 许可证，可免费用于商业和非商业用途。

详见: https://www.voidtools.com/License.txt

---

**注意**: Everything64.dll 文件较大（约 1MB），因此不包含在 Git 仓库中。请按照上述说明手动下载。
