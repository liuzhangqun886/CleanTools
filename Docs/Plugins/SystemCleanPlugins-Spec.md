# 系统清理插件规范

> 版本: v1.0.0 | 最后更新: 2025-11-26 | 参考: Dism++

## 📋 插件列表

### 1. WindowsTempPlugin - Windows 临时文件

**清理目标:**
- `C:\Windows\Temp\*`
- 系统临时文件

**风险等级:** 低
**预计收益:** 100MB - 2GB

**实现要点:**
```csharp
- 路径: C:\Windows\Temp
- 模式: *.*
- 排除: 正在使用的文件
- 权限: 需要管理员权限
```

---

### 2. UserTempPlugin - 用户临时文件

**清理目标:**
- `%TEMP%\*` (通常是 `C:\Users\{User}\AppData\Local\Temp`)
- 用户临时文件

**风险等级:** 低
**预计收益:** 500MB - 5GB

**实现要点:**
```csharp
- 路径: Environment.GetFolderPath(SpecialFolder.LocalApplicationData) + "\Temp"
- 模式: *.*
- 排除: 正在使用的文件、最近24小时的文件
- 权限: 用户权限
```

---

### 3. RecycleBinPlugin - 回收站

**清理目标:**
- 回收站中的所有文件

**风险等级:** 中
**预计收益:** 1GB - 20GB

**实现要点:**
```csharp
// 使用 Shell API
[DllImport("shell32.dll")]
static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

// 或使用 PowerShell
Clear-RecycleBin -Force
```

---

### 4. ThumbnailCachePlugin - 缩略图缓存

**清理目标:**
- `%LocalAppData%\Microsoft\Windows\Explorer\thumbcache_*.db`
- 缩略图数据库

**风险等级:** 低
**预计收益:** 100MB - 1GB

**实现要点:**
```csharp
- 路径: %LocalAppData%\Microsoft\Windows\Explorer
- 模式: thumbcache_*.db, iconcache_*.db
- 注意: 需要重启 Explorer.exe 或在安全模式下清理
```

---

### 5. IconCachePlugin - 图标缓存

**清理目标:**
- `%LocalAppData%\IconCache.db`
- `%LocalAppData%\Microsoft\Windows\Explorer\iconcache_*.db`

**风险等级:** 低
**预计收益:** 10MB - 100MB

**实现要点:**
```csharp
- 清理后需要重建缓存
- 建议重启 Explorer.exe
```

---

### 6. PrefetchPlugin - 预读取文件

**清理目标:**
- `C:\Windows\Prefetch\*.pf`
- 应用程序预读取文件

**风险等级:** 中
**预计收益:** 50MB - 200MB

**注意事项:**
- 清理后会影响程序启动速度（短期）
- 系统会自动重建
- 默认禁用此插件

**实现要点:**
```csharp
- 路径: C:\Windows\Prefetch
- 模式: *.pf
- 排除: ReadyBoot (系统启动优化)
- 权限: 需要管理员权限
```

---

### 7. WindowsUpdatePlugin - Windows 更新缓存

**清理目标:**
- `C:\Windows\SoftwareDistribution\Download\*`
- 已下载但未安装的更新文件

**风险等级:** 低
**预计收益:** 1GB - 10GB

**实现要点:**
```csharp
// 需要停止 Windows Update 服务
Stop-Service wuauserv
// 清理
Remove-Item C:\Windows\SoftwareDistribution\Download\* -Recurse
// 重启服务
Start-Service wuauserv
```

---

### 8. WindowsLogPlugin - Windows 日志文件

**清理目标:**
- `C:\Windows\Logs\*`
- `C:\Windows\System32\LogFiles\*`
- `C:\Windows\Panther\*`
- 各种系统日志

**风险等级:** 低
**预计收益:** 100MB - 2GB

**实现要点:**
```csharp
- 保留最近7天的日志
- 排除正在写入的日志
- 权限: 需要管理员权限
```

---

### 9. ErrorReportPlugin - Windows 错误报告

**清理目标:**
- `C:\ProgramData\Microsoft\Windows\WER\*`
- `%LocalAppData%\Microsoft\Windows\WER\*`
- 错误报告和转储文件

**风险等级:** 低
**预计收益:** 100MB - 5GB

**实现要点:**
```csharp
- 路径: 
  - C:\ProgramData\Microsoft\Windows\WER
  - %LocalAppData%\Microsoft\Windows\WER
- 模式: *.*
- 权限: 管理员权限（系统级）
```

---

### 10. DeliveryOptimizationPlugin - 传递优化文件

**清理目标:**
- `C:\Windows\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache\*`
- Windows 更新 P2P 共享缓存

**风险等级:** 低
**预计收益:** 1GB - 20GB

**实现要点:**
```csharp
// 使用 PowerShell
Delete-DeliveryOptimizationCache -Force

// 或直接清理目录
- 路径: %SystemRoot%\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache
- 权限: 需要管理员权限
```

---

### 11. DownloadedInstallersPlugin - 已下载的安装程序

**清理目标:**
- `C:\Windows\Downloaded Program Files\*`
- `C:\Windows\Installer\$PatchCache$\*`
- 已下载的 ActiveX 和安装程序缓存

**风险等级:** 中
**预计收益:** 100MB - 2GB

**注意事项:**
- 可能影响软件修复和卸载
- 建议保留最近安装的程序缓存

---

### 12. MemoryDumpPlugin - 内存转储文件

**清理目标:**
- `C:\Windows\MEMORY.DMP`
- `C:\Windows\Minidump\*.dmp`
- `%LocalAppData%\CrashDumps\*.dmp`
- 系统崩溃转储文件

**风险等级:** 低
**预计收益:** 100MB - 10GB

**实现要点:**
```csharp
- 完整转储: C:\Windows\MEMORY.DMP (可能很大)
- 小型转储: C:\Windows\Minidump\*.dmp
- 应用转储: %LocalAppData%\CrashDumps\*.dmp
- 权限: 需要管理员权限
```

---

### 13. SystemRestorePlugin - 系统还原点（旧）

**清理目标:**
- 旧的系统还原点
- 保留最新的 1-2 个还原点

**风险等级:** 高
**预计收益:** 5GB - 50GB

**注意事项:**
- ⚠️ 清理后无法恢复到旧的还原点
- 默认禁用此插件
- 需要用户明确确认

**实现要点:**
```csharp
// 使用 WMI
using System.Management;

ManagementScope scope = new ManagementScope("\\\\localhost\\root\\default");
ManagementObject classInstance = new ManagementObject(scope, 
    new ManagementPath("SystemRestore"), null);

// 删除旧还原点
classInstance.InvokeMethod("Delete", null);
```

---

### 14. OldWindowsPlugin - Windows.old 文件夹

**清理目标:**
- `C:\Windows.old\*`
- 系统升级后的旧版本文件

**风险等级:** 高
**预计收益:** 10GB - 30GB

**注意事项:**
- ⚠️ 清理后无法回退到旧版本 Windows
- 需要用户明确确认
- 默认禁用此插件

**实现要点:**
```csharp
// 使用 Disk Cleanup API
[DllImport("cleanmgr.dll")]
static extern int CleanupOldWindows();

// 或使用命令
rd /s /q C:\Windows.old

// 权限: 需要管理员权限和 TrustedInstaller 权限
```

---

### 15. SoftwareDistributionPlugin - 软件分发缓存

**清理目标:**
- `C:\Windows\SoftwareDistribution\*`
- Windows 更新完整缓存

**风险等级:** 中
**预计收益:** 2GB - 15GB

**注意事项:**
- 需要停止 Windows Update 服务
- 清理后会重新下载更新

**实现要点:**
```csharp
// 停止服务
Stop-Service wuauserv
Stop-Service bits

// 清理
Remove-Item C:\Windows\SoftwareDistribution\* -Recurse -Force

// 重启服务
Start-Service bits
Start-Service wuauserv
```

---

### 16. ComponentStorePlugin - 组件存储清理 (WinSxS)

**清理目标:**
- `C:\Windows\WinSxS\*`
- Windows 组件存储中的过时组件

**风险等级:** 低
**预计收益:** 1GB - 10GB

**注意事项:**
- 使用 DISM 工具进行安全清理
- 不直接删除文件

**实现要点:**
```csharp
// 使用 DISM 命令
Dism.exe /Online /Cleanup-Image /StartComponentCleanup /ResetBase

// 或使用 DISM API
using Microsoft.Dism;

DismApi.Initialize(DismLogLevel.LogErrors);
using (DismSession session = DismApi.OpenOnlineSession())
{
    DismApi.CleanupImage(session, DismCleanupImageOptions.StartComponentCleanup);
}
DismApi.Shutdown();
```

---

## 🎯 插件实现优先级

### 第一阶段 (基础清理)
1. ✅ WindowsTempPlugin
2. ✅ UserTempPlugin
3. ✅ RecycleBinPlugin
4. ✅ ThumbnailCachePlugin
5. ✅ WindowsUpdatePlugin

### 第二阶段 (进阶清理)
6. IconCachePlugin
7. WindowsLogPlugin
8. ErrorReportPlugin
9. DeliveryOptimizationPlugin
10. MemoryDumpPlugin

### 第三阶段 (高级清理)
11. PrefetchPlugin
12. DownloadedInstallersPlugin
13. SoftwareDistributionPlugin
14. ComponentStorePlugin

### 第四阶段 (危险清理 - 需要特别警告)
15. SystemRestorePlugin
16. OldWindowsPlugin

---

## 🛡️ 安全等级定义

### 低风险 (绿色)
- 可以安全清理
- 不影响系统功能
- 系统会自动重建

### 中风险 (黄色)
- 可能影响某些功能
- 需要用户了解后果
- 默认启用但提示用户

### 高风险 (红色)
- 可能导致系统问题
- 清理后无法恢复
- 默认禁用，需要用户明确确认

---

## 📊 UI 显示建议

```
系统清理 (8/16 启用)

基础清理 ✅
  ☑ Windows 临时文件      [低风险] ~500MB
  ☑ 用户临时文件          [低风险] ~2GB
  ☑ 回收站                [中风险] ~5GB
  ☑ 缩略图缓存            [低风险] ~200MB
  ☑ Windows 更新缓存      [低风险] ~3GB

进阶清理 🔧
  ☐ 图标缓存              [低风险] ~50MB
  ☐ Windows 日志          [低风险] ~500MB
  ☐ 错误报告              [低风险] ~1GB
  ☐ 传递优化文件          [低风险] ~10GB
  ☐ 内存转储文件          [低风险] ~2GB

高级清理 ⚙️
  ☐ 预读取文件            [中风险] ~100MB
  ☐ 已下载的安装程序      [中风险] ~500MB
  ☐ 软件分发缓存          [中风险] ~5GB
  ☐ 组件存储清理          [低风险] ~5GB

危险清理 ⚠️ (默认隐藏)
  ☐ 系统还原点（旧）      [高风险] ~20GB
  ☐ Windows.old           [高风险] ~25GB
```

---

## 🔧 通用实现模式

### 基础插件模板

```csharp
[CleanerPlugin(
    Id = "plugin-id",
    Name = "插件名称",
    Description = "插件描述",
    Category = "系统清理",
    Risk = RiskLevel.Low)]
public class ExamplePlugin : BaseCleanerPlugin
{
    public override async Task<ScanResult> ScanAsync(...)
    {
        // 1. 检查路径是否存在
        // 2. 扫描文件
        // 3. 检查文件锁定状态
        // 4. 计算大小
        // 5. 返回结果
    }

    public override async Task<CleanResult> CleanAsync(...)
    {
        // 1. 停止相关服务（如需要）
        // 2. 清理文件
        // 3. 重启服务
        // 4. 返回结果
    }
}
```

---

**最后更新**: 2025-11-26
