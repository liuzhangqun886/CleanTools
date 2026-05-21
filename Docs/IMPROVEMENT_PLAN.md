# CleanTools 代码改进计划

**创建日期**: 2026-01-29
**更新日期**: 2026-01-29
**状态**: 全部完成

---

## P0 - 严重问题（已修复）

### 1. DispatcherTimer 内存泄漏
- **文件**: `src/CleanTools.UI/ViewModels/ScanViewModel.cs`
- **问题**: ViewModel 销毁后计时器继续运行
- **修复**: 实现 IDisposable，在 Dispose 中停止计时器和取消 CancellationTokenSource
- **状态**: [x] 已修复

### 2. SqliteCommand 资源泄漏
- **文件**: `src/CleanTools.UI/ViewModels/CleanViewModel.cs`
- **问题**: SqliteCommand 未使用 using 块
- **修复**: 为 checkCmd、updateCmd、insertCmd 添加 using 块
- **状态**: [x] 已修复

### 3. 空 catch 块（11处）
- **文件列表**:
  - `src/CleanTools.Core/Services/Everything/EverythingInstaller.cs` - 4处
  - `src/CleanTools.UI/App.xaml.cs` - 2处
  - `src/CleanTools.UI/Services/AdminService.cs` - 2处
  - `src/CleanTools.UI/Services/PluginInstallService.cs` - 2处
  - `src/Plugins/CleanTools.Plugin.RogueSoftware/Data/RogueRuleService.cs` - 4处
- **修复**: 添加日志记录 (_logger.LogDebug/LogError)
- **状态**: [x] 已修复

### 4. async void 方法
- **文件**: `src/CleanTools.UI/ViewModels/ScanViewModel.cs`
- **问题**: UpdateStatusIndicators、InitializeCleaners 使用 async void
- **修复**:
  - UpdateStatusIndicators -> UpdateStatusIndicatorsAsync (async Task)
  - InitializeCleaners -> InitializeCleanersAsync (async Task)
  - 使用 `_ =` 忽略返回值的 fire-and-forget 调用
- **状态**: [x] 已修复

---

## P1 - 高优先级（已修复）

### 5. 事件订阅泄漏
- **文件**: `src/CleanTools.UI/Models/ScanResultGroupViewModel.cs`
- **问题**: PropertyChanged 事件未取消订阅
- **修复**: 实现 IDisposable，在 Dispose 中取消所有 PropertyChanged 订阅
- **状态**: [x] 已修复

### 6. Debug.WriteLine 替代日志
- **文件**: `src/CleanTools.Core/Services/DatabaseService.cs`
- **问题**: 6处使用 Debug.WriteLine 而非日志
- **修复**:
  - 添加 ILogger<DatabaseService> 依赖（可选参数，默认 NullLogger）
  - 替换所有 Debug.WriteLine 为 _logger.LogError
- **状态**: [x] 已修复

### 7. DialogService 假异步
- **文件**: `src/CleanTools.UI/Services/DialogService.cs`
- **问题**: 使用 Dispatcher.Invoke + Task.CompletedTask 伪装成异步
- **修复**: 改用 async/await + Dispatcher.InvokeAsync 实现真正的异步
- **状态**: [x] 已修复

### 8-9. 硬编码路径
- **文件**:
  - `src/CleanTools.PluginHost/PluginHost.cs`
  - `src/CleanTools.PluginHost/PluginManager.cs`
  - `src/CleanTools.PluginHost/Discovery/PluginDiscoveryService.cs`
- **问题**: 硬编码的相对路径和目录名
- **修复**:
  - 创建 `PluginPathConstants.cs` 常量类
  - 所有路径使用常量引用
- **状态**: [x] 已修复

---

## P2 - 中优先级（已修复）

### 10. 参数验证一致性
- **问题**: 仅 8 处使用 ArgumentNullException.ThrowIfNull()
- **结论**: 项目已统一使用 `?? throw new ArgumentNullException(nameof())` 模式，无需修改
- **状态**: [x] 已确认

### 11. 插件版本兼容性验证缺失
- **文件**: `src/CleanTools.PluginHost/Loaders/PluginLoader.cs`
- **问题**: 未检查 MinHostVersion
- **修复**: 添加 ValidateCompatibility 方法，检查 MinHostVersion 和 MaxHostVersion
- **状态**: [x] 已修复

### 12. WindowService 窗口泄漏风险
- **文件**: `src/CleanTools.UI/Services/WindowService.cs`
- **问题**: 窗口销毁时可能未从字典移除
- **修复**: 实现 IDisposable，添加 CloseAllWindows 方法
- **状态**: [x] 已修复

### 13. HttpClient 实例化问题
- **文件**: `src/CleanTools.UI/Services/PluginInstallService.cs`
- **问题**: 每个服务实例创建新的 HttpClient
- **修复**:
  - 添加 Microsoft.Extensions.Http 包
  - 构造函数注入 HttpClient
  - DI 注册使用 AddHttpClient<>()
- **状态**: [x] 已修复

### 14. TODO 注释清理
- **文件列表**:
  - `src/CleanTools.Core/Services/File/PathWhitelistService.cs` - 改为抛出 NotImplementedException
  - `src/CleanTools.UI/ViewModels/DatabaseManagementViewModel.cs` - 改为日志警告
  - `src/CleanTools.UI/ViewModels/PluginsViewModel.cs` - 改为明确的"暂未实现"提示
  - `src/CleanTools.UI/ViewModels/SettingsViewModel.cs` - 改为明确的"重启后恢复"提示
- **状态**: [x] 已修复

---

## 修复进度

| 优先级 | 总数 | 已完成 | 进度 |
|--------|------|--------|------|
| P0 | 4 | 4 | 100% |
| P1 | 5 | 5 | 100% |
| P2 | 5 | 5 | 100% |
| **总计** | **14** | **14** | **100%** |

---

## 修复日志

### 2026-01-29

**P0 修复**:
1. ScanViewModel - 添加 IDisposable 实现，停止 DispatcherTimer
2. CleanViewModel - SqliteCommand 添加 using 块
3. 11处空 catch 块 - 添加日志记录
4. async void - 改为 async Task + 异常处理

**P1 修复**:
5. ScanResultGroupViewModel - 实现 IDisposable，取消事件订阅
6. DatabaseService - 添加 ILogger 支持，替换 Debug.WriteLine
7. DialogService - 改用 Dispatcher.InvokeAsync 实现真正异步
8-9. 创建 PluginPathConstants.cs，统一路径常量

**P2 修复**:
10. 参数验证 - 确认项目已统一使用 `?? throw` 模式
11. PluginLoader - 添加 ValidateCompatibility 方法检查版本兼容性
12. WindowService - 实现 IDisposable，添加 CloseAllWindows 方法
13. PluginInstallService - 使用 HttpClientFactory 注入 HttpClient
14. TODO 注释 - 清理5处 TODO，改为明确的"暂未实现"说明

**新增文件**:
- `src/CleanTools.PluginHost/PluginPathConstants.cs` - 插件路径常量类

**修改文件**:
- `src/CleanTools.UI/ViewModels/ScanViewModel.cs`
- `src/CleanTools.UI/ViewModels/CleanViewModel.cs`
- `src/CleanTools.UI/ViewModels/SettingsViewModel.cs`
- `src/CleanTools.UI/ViewModels/PluginsViewModel.cs`
- `src/CleanTools.UI/ViewModels/DatabaseManagementViewModel.cs`
- `src/CleanTools.UI/Models/ScanResultGroupViewModel.cs`
- `src/CleanTools.UI/Services/DialogService.cs`
- `src/CleanTools.UI/Services/AdminService.cs`
- `src/CleanTools.UI/Services/PluginInstallService.cs`
- `src/CleanTools.UI/Services/WindowService.cs`
- `src/CleanTools.UI/App.xaml.cs`
- `src/CleanTools.UI/CleanTools.UI.csproj`
- `src/CleanTools.Core/Services/DatabaseService.cs`
- `src/CleanTools.Core/Services/File/PathWhitelistService.cs`
- `src/CleanTools.Core/Services/Everything/EverythingInstaller.cs`
- `src/CleanTools.PluginHost/PluginHost.cs`
- `src/CleanTools.PluginHost/PluginManager.cs`
- `src/CleanTools.PluginHost/Loaders/PluginLoader.cs`
- `src/CleanTools.PluginHost/Discovery/PluginDiscoveryService.cs`
- `src/Plugins/CleanTools.Plugin.RogueSoftware/Data/RogueRuleService.cs`
