# 🎉 Everything 引导对话框完成

**完成时间**: 2025-11-26 17:05  
**功能**: 启动时检测 Everything 状态并引导用户

---

## ✅ 已完成的功能

### 1. EverythingGuideViewModel
- ✅ 检测 Everything 状态
- ✅ 根据状态显示不同消息和图标
- ✅ 执行操作（安装、启动、等待）
- ✅ 重新检查功能
- ✅ 打开安装指南

### 2. EverythingGuideDialog
- ✅ Material Design 风格对话框
- ✅ 动态图标显示
- ✅ 状态消息显示
- ✅ 进度条显示
- ✅ 操作按钮（根据状态变化）
- ✅ 重新检查按钮
- ✅ 跳过按钮
- ✅ 帮助链接

### 3. 启动时自动检测
- ✅ App.xaml.cs 中集成
- ✅ 启动时自动检查
- ✅ 显示引导对话框
- ✅ 允许用户跳过

---

## 📋 工作流程

### 场景 1: Everything 未安装
```
1. 应用启动
   ↓
2. 检测到 Everything 未安装
   ↓
3. 显示对话框
   - 图标: 下载图标
   - 消息: "需要安装 Everything..."
   - 按钮: "下载安装"
   ↓
4. 用户点击"下载安装"
   ↓
5. 打开 Everything 下载页面
   ↓
6. 提示用户安装后点击"重新检查"
```

### 场景 2: Everything 未运行
```
1. 应用启动
   ↓
2. 检测到 Everything 已安装但未运行
   ↓
3. 显示对话框
   - 图标: 播放图标
   - 消息: "Everything 未运行..."
   - 按钮: "启动"
   ↓
4. 用户点击"启动"
   ↓
5. 尝试启动 Everything
   ↓
6. 等待 Everything 就绪
   ↓
7. 显示"✅ Everything 已就绪！"
   ↓
8. 自动关闭对话框
```

### 场景 3: Everything 正在加载
```
1. 应用启动
   ↓
2. 检测到 Everything 正在加载数据库
   ↓
3. 显示对话框
   - 图标: 时钟图标
   - 消息: "正在加载数据库..."
   - 按钮: "等待"
   ↓
4. 用户点击"等待"
   ↓
5. 显示进度条
   ↓
6. 每 2 秒检查一次状态
   ↓
7. 就绪后自动关闭
```

### 场景 4: Everything 已就绪
```
1. 应用启动
   ↓
2. 检测到 Everything 已就绪
   ↓
3. 不显示对话框
   ↓
4. 直接显示主窗口
```

### 场景 5: 用户跳过
```
1. 用户点击"跳过"
   ↓
2. 显示警告消息
   "未配置 Everything，部分功能可能无法使用"
   ↓
3. 继续启动应用
```

---

## 🎨 界面设计

### 对话框布局
```
┌────────────────────────────────────┐
│  Everything 状态检查      ─ □ ✕   │
├────────────────────────────────────┤
│                                    │
│           [大图标]                 │
│                                    │
│    CleanTools 需要 Everything      │
│    才能提供极速文件搜索功能。      │
│                                    │
│    是否现在下载并安装？            │
│                                    │
│    正在打开下载页面...             │
│    ▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬            │
│                                    │
│  [下载安装] [重新检查] [跳过]      │
│                                    │
│  ❓ 查看安装指南                   │
└────────────────────────────────────┘
```

### 图标映射
- **Install** → 下载图标 (Download)
- **Start** → 播放图标 (Play)
- **Wait** → 时钟图标 (ClockOutline)
- **Troubleshoot** → 警告图标 (AlertCircle)
- **Ready** → 勾选图标 (CheckCircle)

---

## 🔧 技术实现

### ViewModel
```csharp
public partial class EverythingGuideViewModel : ObservableObject
{
    private readonly EverythingGuideService _guideService;
    
    [ObservableProperty]
    private string _message;
    
    [ObservableProperty]
    private EverythingGuideAction _action;
    
    [RelayCommand]
    private async Task ExecuteActionAsync()
    {
        switch (Action)
        {
            case EverythingGuideAction.Install:
                await InstallEverythingAsync();
                break;
            case EverythingGuideAction.Start:
                await StartEverythingAsync();
                break;
            // ...
        }
    }
}
```

### 启动检测
```csharp
// App.xaml.cs
protected override async void OnStartup(StartupEventArgs e)
{
    // ...
    
    var guideService = _host.Services.GetRequiredService<EverythingGuideService>();
    var (needsAction, message, action) = guideService.CheckAndGuide();
    
    if (needsAction)
    {
        var dialog = _host.Services.GetRequiredService<EverythingGuideDialog>();
        var viewModel = _host.Services.GetRequiredService<EverythingGuideViewModel>();
        dialog.DataContext = viewModel;
        
        dialog.ShowDialog();
    }
    
    // 显示主窗口
    var mainWindow = _host.Services.GetRequiredService<MainWindow>();
    mainWindow.Show();
}
```

---

## 🧪 测试步骤

### 1. 测试未安装场景
```powershell
# 确保 Everything 未安装
.\RunUI.bat
```
**预期**:
- ✅ 显示引导对话框
- ✅ 提示需要安装
- ✅ 点击"下载安装"打开下载页面

### 2. 测试未运行场景
```powershell
# 安装 Everything 但不启动
.\RunUI.bat
```
**预期**:
- ✅ 显示引导对话框
- ✅ 提示需要启动
- ✅ 点击"启动"自动启动 Everything

### 3. 测试已就绪场景
```powershell
# 确保 Everything 正在运行
.\RunUI.bat
```
**预期**:
- ✅ 不显示引导对话框
- ✅ 直接显示主窗口

### 4. 测试跳过功能
```powershell
.\RunUI.bat
# 点击"跳过"
```
**预期**:
- ✅ 显示警告消息
- ✅ 继续启动应用

---

## 📝 注意事项

### 用户体验
- ✅ 首次启动时引导用户
- ✅ 不强制要求安装
- ✅ 允许跳过
- ✅ 提供帮助链接

### 技术细节
- ✅ 使用依赖注入
- ✅ MVVM 模式
- ✅ 异步操作
- ✅ 错误处理

### 可能的问题
1. **权限问题**: 启动 Everything 可能需要管理员权限
2. **路径问题**: Everything 安装路径可能不在标准位置
3. **版本问题**: 旧版本 Everything 可能不兼容

---

## 🚀 后续改进

### 1. 添加进度详情
```csharp
// 显示详细的等待进度
progress?.Report($"正在等待... {elapsed}/{timeout} 秒");
```

### 2. 添加自动重试
```csharp
// 启动失败后自动重试
for (int i = 0; i < 3; i++)
{
    if (_guideService.TryStartEverything())
        break;
    await Task.Delay(2000);
}
```

### 3. 添加离线安装包
```csharp
// 提供离线安装包下载
public void DownloadOfflineInstaller()
{
    // 下载 Everything 安装包到本地
}
```

### 4. 添加配置保存
```csharp
// 保存用户的选择
public void SaveUserChoice(bool skipCheck)
{
    // 保存到配置文件
}
```

---

## 🎉 总结

**实现内容**:
1. ✅ EverythingGuideViewModel
2. ✅ EverythingGuideDialog
3. ✅ 启动时自动检测
4. ✅ 多种场景处理
5. ✅ 用户友好的引导流程

**效果**:
- 首次启动时自动检测
- 友好的引导界面
- 支持跳过
- 提供帮助

**Everything 引导功能已完成！** 🚀
