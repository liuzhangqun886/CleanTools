# 管理员权限指南

清理系统文件（Windows Temp、Prefetch、系统日志等）需要管理员权限。

---

## 运行方法

### 方法 1: 使用自动提权脚本（推荐）
```powershell
.\RunUI_Admin.bat
```

### 方法 2: 右键以管理员运行
1. 找到 `CleanTools.UI.exe`
2. 右键点击 → 选择"以管理员身份运行"

### 方法 3: PowerShell 命令
```powershell
Start-Process ".\src\CleanTools.UI\bin\Debug\net8.0-windows\CleanTools.UI.exe" -Verb RunAs
```

---

## 验证权限

### 任务管理器
1. 打开任务管理器（Ctrl + Shift + Esc）
2. 切换到"详细信息"选项卡
3. 找到 `CleanTools.UI.exe`，查看"提升"列

### 应用内检查
应用启动时会自动检测管理员权限，如果没有权限会显示警告并询问是否重新启动。

---

## 技术实现

### 1. 应用清单 (app.manifest)
- 请求管理员权限 (`requireAdministrator`)
- 支持 Windows 10/11
- 启用 DPI 感知和长路径支持

### 2. 运行时检查 (AdminHelper)
```csharp
// 检查是否以管理员运行
bool isAdmin = AdminHelper.IsRunningAsAdministrator();

// 以管理员权限重新启动
AdminHelper.RestartAsAdministrator();
```

### 3. UAC 关闭时的处理
当用户 UAC 被关闭时，`app.manifest` 的 `requireAdministrator` 不生效。
应用会在启动时检测权限，提示用户手动以管理员身份运行。

---

## 有管理员权限时可以
- 清理 `C:\Windows\Temp`
- 清理 `C:\Windows\Prefetch`
- 清理系统日志
- 清理所有驱动器的回收站
