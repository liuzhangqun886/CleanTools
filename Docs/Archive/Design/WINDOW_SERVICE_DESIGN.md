# 窗体服务架构设计 (WindowService)

## 概述

WindowService 是 CleanTools 的统一窗体管理服务，负责应用程序中所有 Window 和 Dialog 的创建、配置和生命周期管理。

## 设计目标

1. **统一管理**：所有窗体通过统一接口创建和显示
2. **依赖注入**：窗体和ViewModel通过DI容器自动注入
3. **简化调用**：一行代码即可显示配置好的窗体
4. **类型安全**：泛型约束确保类型正确性
5. **可扩展**：支持模态、非模态、传参等多种场景

## 架构设计

### 核心接口

```csharp
/// <summary>
/// 窗体服务接口 - 负责管理应用程序中的窗体
/// </summary>
public interface IWindowService
{
    /// <summary>
    /// 显示模态对话框
    /// </summary>
    Task<bool?> ShowDialogAsync<TWindow, TViewModel>() 
        where TWindow : Window 
        where TViewModel : class;
    
    /// <summary>
    /// 显示模态对话框并配置ViewModel
    /// </summary>
    Task<bool?> ShowDialogAsync<TWindow, TViewModel>(Action<TViewModel> configure) 
        where TWindow : Window 
        where TViewModel : class;
    
    /// <summary>
    /// 显示非模态窗体
    /// </summary>
    void ShowWindow<TWindow, TViewModel>() 
        where TWindow : Window 
        where TViewModel : class;
    
    /// <summary>
    /// 显示非模态窗体并配置ViewModel
    /// </summary>
    void ShowWindow<TWindow, TViewModel>(Action<TViewModel> configure) 
        where TWindow : Window 
        where TViewModel : class;
    
    /// <summary>
    /// 关闭指定类型的窗体
    /// </summary>
    void CloseWindow<TWindow>() where TWindow : Window;
}
```

### 实现类

```csharp
public class WindowService : IWindowService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<Type, Window> _openWindows = new();

    public WindowService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<bool?> ShowDialogAsync<TWindow, TViewModel>() 
        where TWindow : Window 
        where TViewModel : class
    {
        return await ShowDialogAsync<TWindow, TViewModel>(null);
    }

    public async Task<bool?> ShowDialogAsync<TWindow, TViewModel>(Action<TViewModel>? configure) 
        where TWindow : Window 
        where TViewModel : class
    {
        var window = _serviceProvider.GetRequiredService<TWindow>();
        var viewModel = _serviceProvider.GetRequiredService<TViewModel>();
        
        // 配置ViewModel
        configure?.Invoke(viewModel);
        
        // 设置DataContext和Owner
        window.DataContext = viewModel;
        window.Owner = Application.Current.MainWindow;
        
        // 居中显示
        window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        
        // 显示对话框
        return window.ShowDialog();
    }

    public void ShowWindow<TWindow, TViewModel>() 
        where TWindow : Window 
        where TViewModel : class
    {
        ShowWindow<TWindow, TViewModel>(null);
    }

    public void ShowWindow<TWindow, TViewModel>(Action<TViewModel>? configure) 
        where TWindow : Window 
        where TViewModel : class
    {
        var windowType = typeof(TWindow);
        
        // 检查窗体是否已打开
        if (_openWindows.TryGetValue(windowType, out var existingWindow))
        {
            existingWindow.Activate();
            return;
        }

        var window = _serviceProvider.GetRequiredService<TWindow>();
        var viewModel = _serviceProvider.GetRequiredService<TViewModel>();
        
        configure?.Invoke(viewModel);
        
        window.DataContext = viewModel;
        window.Owner = Application.Current.MainWindow;
        window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        
        // 注册关闭事件
        window.Closed += (s, e) => _openWindows.Remove(windowType);
        
        _openWindows[windowType] = window;
        window.Show();
    }

    public void CloseWindow<TWindow>() where TWindow : Window
    {
        var windowType = typeof(TWindow);
        if (_openWindows.TryGetValue(windowType, out var window))
        {
            window.Close();
        }
    }
}
```

## 使用示例

### 1. 显示模态对话框（无参数）

```csharp
// 之前：手动方式
var dialog = new CleanReportDialog();
var viewModel = new CleanReportViewModel();
dialog.DataContext = viewModel;
dialog.Owner = Application.Current.MainWindow;
dialog.ShowDialog();

// 现在：使用WindowService
await _windowService.ShowDialogAsync<CleanReportDialog, CleanReportViewModel>();
```

### 2. 显示模态对话框（带参数配置）

```csharp
// 显示清理报告对话框并传递数据
await _windowService.ShowDialogAsync<CleanReportDialog, CleanReportViewModel>(vm => 
{
    vm.LoadReport(cleanResults);
});

// 显示数据表编辑窗体
await _windowService.ShowDialogAsync<TableEditorWindow, TableEditorViewModel>(vm => 
{
    vm.LoadTable("FileTypes");
});
```

### 3. 显示非模态窗体

```csharp
// 显示日志查看器（允许多个实例）
_windowService.ShowWindow<LogViewerWindow, LogViewerViewModel>();

// 显示设置窗口（单例，自动激活已打开的窗口）
_windowService.ShowWindow<SettingsWindow, SettingsViewModel>(vm =>
{
    vm.NavigateToSection("General");
});
```

### 4. 关闭窗体

```csharp
// 关闭日志查看器
_windowService.CloseWindow<LogViewerWindow>();
```

## DI注册

在 `App.xaml.cs` 中注册服务：

```csharp
// 注册WindowService
services.AddSingleton<IWindowService, WindowService>();

// 注册所有窗体（Transient - 每次都创建新实例）
services.AddTransient<CleanReportDialog>();
services.AddTransient<TableEditorWindow>();
services.AddTransient<RecordEditDialog>();

// 注册所有ViewModel（Transient）
services.AddTransient<CleanReportViewModel>();
services.AddTransient<TableEditorViewModel>();
services.AddTransient<RecordEditViewModel>();
```

## 优势分析

### 1. 代码简洁

**之前**：
```csharp
var dialog = new CleanReportDialog();
var viewModel = new CleanReportViewModel();
viewModel.LoadReport(results);
dialog.DataContext = viewModel;
dialog.Owner = Application.Current.MainWindow;
dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
dialog.ShowDialog();
```

**现在**：
```csharp
await _windowService.ShowDialogAsync<CleanReportDialog, CleanReportViewModel>(
    vm => vm.LoadReport(results));
```

### 2. 依赖注入

- Window 和 ViewModel 都通过DI容器创建
- 自动解析所有依赖
- 便于单元测试

### 3. 统一管理

- 所有窗体创建都通过统一入口
- 容易添加日志、监控
- 便于实现窗体缓存、预加载等优化

### 4. 类型安全

- 泛型约束确保类型正确
- 编译时检查，减少运行时错误

## 最佳实践

### 1. ViewModel 应该暴露配置方法

```csharp
public class TableEditorViewModel
{
    public void LoadTable(string tableName)
    {
        // 加载表数据
    }
    
    public void LoadTableWithFilter(string tableName, string filter)
    {
        // 加载并过滤
    }
}
```

### 2. 窗体应该保持简洁

```csharp
public partial class TableEditorWindow : Window
{
    public TableEditorWindow()
    {
        InitializeComponent();
        // 不要在构造函数中做复杂初始化
    }
}
```

### 3. 使用 async/await 处理对话框结果

```csharp
var result = await _windowService.ShowDialogAsync<ConfirmDialog, ConfirmViewModel>(vm =>
{
    vm.Title = "确认删除";
    vm.Message = "确定要删除这些文件吗？";
});

if (result == true)
{
    // 用户点击了确认
    await DeleteFiles();
}
```

## 扩展计划

### Phase 1：基础实现（当前）
- [x] 基本接口定义
- [x] 模态对话框支持
- [x] 非模态窗体支持
- [x] 参数传递

### Phase 2：增强功能
- [ ] 窗体缓存机制
- [ ] 窗体预加载
- [ ] 动画过渡效果
- [ ] 自定义窗体位置

### Phase 3：高级功能
- [ ] 窗体堆栈管理
- [ ] 窗体导航历史
- [ ] 窗体状态保存/恢复
- [ ] 多窗体协调

## 相关文档

- [数据库管理UI设计](../Features/DATABASE_MANAGEMENT_UI_DESIGN.md)
- [MVVM架构设计](MVVM_PATTERN.md)
- [依赖注入指南](../Development/DEPENDENCY_INJECTION.md)

## 版本历史

- **v1.0** (2025-12-01)
  - 初始设计
  - 基本功能定义
  - 使用示例
