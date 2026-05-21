# 构建问题修复清单

> 创建时间: 2025-11-26

## 🔧 已修复的问题

### 1. ICleanerModule.cs - 缺少 RiskLevel 引用
**状态**: ✅ 已修复

**问题**: 
```
error CS0246: 未能找到类型或命名空间名"RiskLevel"
```

**修复**:
```csharp
// 添加命名空间引用
using CleanTools.SDK.Enums;
```

### 2. SmartScanResult.cs - XML 注释格式错误
**状态**: ✅ 已修复

**问题**:
```
warning CS1570: XML 注释出现 XML 格式错误 --"应为标识符。"
```

**修复**:
```csharp
// 将 XML 特殊字符转义
/// <summary>
/// 需要用户确认的路径（30 &lt;= 评分 &lt; 50）
/// </summary>
```

### 3. CleanTools.Core.csproj - 缺少 NuGet 包
**状态**: ✅ 已修复

**问题**:
```
error CS0234: 命名空间"Microsoft.Extensions"中不存在类型或命名空间名"Configuration"
error CS0234: 命名空间"Microsoft.Extensions"中不存在类型或命名空间名"Hosting"
```

**修复**:
```xml
<PackageReference Include="Microsoft.Extensions.Configuration" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Hosting" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Options" Version="8.0.0" />
```

---

## ⚠️ 待修复的问题

### 4. 清理模块缺少命名空间引用
**状态**: 🔄 进行中

**影响文件**:
- `PrefetchCleaner.cs` ✅ 已修复
- `WindowsLogCleaner.cs` ✅ 已修复
- `WindowsTempCleaner.cs` ⚠️ 待修复
- `RecycleBinCleaner.cs` ⚠️ 待修复
- `ThumbnailCacheCleaner.cs` ⚠️ 待修复
- `ChromeCleaner.cs` ⚠️ 待修复
- `EdgeCleaner.cs` ⚠️ 待修复
- `BaseCleanerModule.cs` ⚠️ 待修复

**需要添加**:
```csharp
using CleanTools.SDK.Enums;
```

### 5. ConfigFileDetectionService.cs - 错误的方法调用
**状态**: ⚠️ 待修复

**问题**:
```csharp
// 错误的代码
var json = File.ReadAllText(jsonFile);  // ❌ File 不是服务

// 应该改为
var json = System.IO.File.ReadAllText(jsonFile);  // ✅
```

### 6. CleanItem 模型缺少 LastModified 属性
**状态**: ⚠️ 待修复

**问题**:
```
error CS0117: "CleanItem"未包含"LastModified"的定义
```

**需要在 CleanItem.cs 中添加**:
```csharp
public DateTime? LastModified { get; set; }
```

### 7. ScanResult 和 CleanResult 缺少属性
**状态**: ⚠️ 待修复

**问题**:
```
error CS0117: "ScanResult"未包含"Errors"的定义
error CS1501: "CreateSuccess"方法没有采用 3 个参数的重载
```

**需要添加**:
```csharp
// ScanResult
public IEnumerable<string> Errors { get; set; } = Array.Empty<string>();

// CleanResult
public static CleanResult CreateSuccess(int deletedCount, long freedSpace, string message)
{
    return new CleanResult
    {
        Success = true,
        DeletedItems = deletedCount,
        FreedSpace = freedSpace,
        Message = message
    };
}
```

### 8. ScanProgress 缺少 CurrentPath 属性
**状态**: ⚠️ 待修复

**问题**:
```
error CS0117: "ScanProgress"未包含"CurrentPath"的定义
```

**需要添加**:
```csharp
public string? CurrentPath { get; set; }
```

---

## 🚀 快速修复方案

### 方案 1: 批量添加 using 语句

创建 PowerShell 脚本批量修复：

```powershell
$files = Get-ChildItem -Path "src\CleanTools.Core\Cleaners" -Filter "*.cs" -Recurse

foreach ($file in $files) {
    $content = Get-Content $file.FullName -Raw
    
    if ($content -match "using CleanTools.SDK.Models;" -and 
        $content -notmatch "using CleanTools.SDK.Enums;") {
        
        $newContent = $content -replace 
            "(using CleanTools.SDK.Models;)", 
            "using CleanTools.SDK.Enums;`n`$1"
        
        Set-Content -Path $file.FullName -Value $newContent
        Write-Host "Fixed: $($file.Name)" -ForegroundColor Green
    }
}
```

### 方案 2: 修复模型类

1. 修复 `CleanItem.cs`
2. 修复 `ScanResult.cs`
3. 修复 `CleanResult.cs`
4. 修复 `ScanProgress.cs`

### 方案 3: 修复服务类

1. 修复 `ConfigFileDetectionService.cs` 中的 File 调用
2. 修复 `HeuristicAnalysisService.cs` 中的 File 调用

---

## 📊 修复进度

| 类别 | 总数 | 已修复 | 待修复 | 进度 |
|------|------|--------|--------|------|
| **SDK 项目** | 3 | 3 | 0 | 100% ✅ |
| **清理模块** | 8 | 2 | 6 | 25% 🔄 |
| **模型类** | 4 | 0 | 4 | 0% ⚠️ |
| **服务类** | 2 | 0 | 2 | 0% ⚠️ |
| **总计** | 17 | 5 | 12 | 29% |

---

## 📝 下一步行动

1. ✅ 修复 SDK 项目（已完成）
2. 🔄 批量修复清理模块的 using 语句
3. ⚠️ 修复模型类缺少的属性
4. ⚠️ 修复服务类的方法调用
5. ⚠️ 重新构建并运行测试

---

**最后更新**: 2025-11-26
