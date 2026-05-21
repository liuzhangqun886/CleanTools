# 窗体管理最佳实践

## 核心原则

### 1. 统一使用 WindowService
- 所有窗体通过 WindowService 创建
- 避免直接 new Window()
- 利用依赖注入管理生命周期

### 2. ViewModel 配置模式
- 暴露清晰的配置方法
- 避免直接设置多个属性
- 使用方法封装初始化逻辑

### 3. 窗体职责分离
- Window：只负责UI
- ViewModel：业务逻辑
- Service：数据访问

## 使用规范

### 模态对话框
```csharp
var result = await _windowService.ShowDialogAsync<MyDialog, MyViewModel>(vm =>
{
    vm.Configure(data);
});
```

### 非模态窗体
```csharp
_windowService.ShowWindow<MyWindow, MyViewModel>();
```

## DI注册
```csharp
// 单例
services.AddSingleton<IWindowService, WindowService>();

// 临时
services.AddTransient<TableEditorWindow>();
services.AddTransient<TableEditorViewModel>();
```

## 版本历史
- v1.0 (2025-12-01) - 初始版本
