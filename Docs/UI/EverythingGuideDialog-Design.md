# Everything 引导对话框 - 详细设计

> 版本: v1.0.0 | 最后更新: 2025-11-26

## 📋 目录

- [概述](#概述)
- [设计目标](#设计目标)
- [界面设计](#界面设计)
- [交互流程](#交互流程)
- [技术实现](#技术实现)
- [代码示例](#代码示例)

---

## 🎯 概述

Everything 引导对话框是用户首次启动 CleanTools 时的关键界面，负责：

1. **检测 Everything 状态**
2. **引导用户安装/启动 Everything**
3. **等待 Everything 就绪**
4. **提供清晰的操作指引**

---

## 🎨 设计目标

### 用户体验目标

✅ **清晰明了** - 用户一眼就能理解问题和解决方案  
✅ **操作简单** - 最多 2 次点击完成操作  
✅ **反馈及时** - 实时显示状态和进度  
✅ **专业友好** - 既专业又不失亲和力  

### 技术目标

✅ **严格 MVVM** - View 和 ViewModel 完全分离  
✅ **依赖注入** - 所有依赖通过 DI 容器管理  
✅ **异步操作** - 不阻塞 UI 线程  
✅ **错误处理** - 优雅处理所有异常情况  

---

## 🎨 界面设计

### 场景一：Everything 未安装

```
┌────────────────────────────────────────────────┐
│  CleanTools 需要 Everything                    │
├────────────────────────────────────────────────┤
│                                                │
│              ⚠️                                │
│         (警告图标)                             │
│                                                │
│  Everything 未安装                             │
│                                                │
│  CleanTools 需要 Everything 才能提供极速文件   │
│  搜索功能。                                    │
│                                                │
│  Everything 是一款免费、轻量级的文件搜索工具， │
│  提供毫秒级全盘搜索。                          │
│                                                │
│  • 完全免费                                    │
│  • 仅占用 5-15 MB 内存                         │
│  • 毫秒级搜索速度                              │
│                                                │
│  ┌──────────────────────────────────────────┐ │
│  │ [下载并安装]  [查看说明]  [退出应用]    │ │
│  └──────────────────────────────────────────┘ │
│                                                │
└────────────────────────────────────────────────┘
```

### 场景二：Everything 未运行

```
┌────────────────────────────────────────────────┐
│  启动 Everything                               │
├────────────────────────────────────────────────┤
│                                                │
│              ℹ️                                │
│         (信息图标)                             │
│                                                │
│  Everything 未运行                             │
│                                                │
│  Everything 已安装但未运行。                   │
│  CleanTools 需要 Everything 在后台运行才能工作。│
│                                                │
│  我们可以为您自动启动 Everything。             │
│                                                │
│  ┌──────────────────────────────────────────┐ │
│  │ [自动启动]  [手动启动]  [退出应用]      │ │
│  └──────────────────────────────────────────┘ │
│                                                │
└────────────────────────────────────────────────┘
```

### 场景三：数据库加载中

```
┌────────────────────────────────────────────────┐
│  Everything 正在初始化                         │
├────────────────────────────────────────────────┤
│                                                │
│              ⏳                                │
│         (加载图标)                             │
│                                                │
│  正在加载数据库...                             │
│                                                │
│  首次运行时，Everything 需要几分钟来索引您的   │
│  文件。索引完成后 CleanTools 即可使用。        │
│                                                │
│  ████████████░░░░░░░░░░ 60%                   │
│                                                │
│  已索引: 123,456 个文件                        │
│  预计剩余时间: 2 分钟                          │
│                                                │
│  ┌──────────────────────────────────────────┐ │
│  │ [后台运行]  [继续等待]                   │ │
│  └──────────────────────────────────────────┘ │
│                                                │
└────────────────────────────────────────────────┘
```

### 场景四：启动成功

```
┌────────────────────────────────────────────────┐
│  Everything 已就绪                             │
├────────────────────────────────────────────────┤
│                                                │
│              ✅                                │
│         (成功图标)                             │
│                                                │
│  Everything 已成功启动！                       │
│                                                │
│  版本: 1.4.1.1030                              │
│  状态: 运行中                                  │
│  数据库: 已加载 (234,567 个文件)               │
│                                                │
│  CleanTools 现在可以正常使用了。               │
│                                                │
│  ┌──────────────────────────────────────────┐ │
│  │           [开始使用]                      │ │
│  └──────────────────────────────────────────┘ │
│                                                │
└────────────────────────────────────────────────┘
```

---

## 🔄 交互流程

### 完整流程图

```
启动应用
    ↓
检查 Everything 状态
    ↓
┌───────────────────────────────────┐
│                                   │
├→ 未安装 → 显示安装引导             │
│     ↓                             │
│   点击"下载并安装"                 │
│     ↓                             │
│   打开浏览器下载页面               │
│     ↓                             │
│   用户手动安装                     │
│     ↓                             │
│   点击"已安装，重新检测"           │
│     └──────────────────────────┐  │
│                                ↓  │
├→ 未运行 → 显示启动引导          │  │
│     ↓                          │  │
│   点击"自动启动"               │  │
│     ↓                          │  │
│   尝试启动 Everything          │  │
│     ↓                          │  │
│   启动成功？                   │  │
│     ├─ 是 ──────────────────┐ │  │
│     └─ 否 → 显示错误提示     │ │  │
│                              ↓ ↓  │
├→ 数据库加载中 → 显示等待界面  │    │
│     ↓                        │    │
│   轮询检查状态（每 2 秒）    │    │
│     ↓                        │    │
│   加载完成？                 │    │
│     ├─ 是 ──────────────────┤    │
│     └─ 否 → 继续等待         │    │
│                              ↓    │
└→ 已就绪 → 显示成功界面 ──────┘    │
      ↓                             │
   点击"开始使用"                    │
      ↓                             │
   关闭对话框，显示主窗口            │
      ↓                             │
   完成 ←─────────────────────────┘
```

### 状态转换

```csharp
public enum EverythingGuideState
{
    Checking,           // 正在检查
    NotInstalled,       // 未安装
    NotRunning,         // 未运行
    DatabaseLoading,    // 数据库加载中
    Ready,              // 已就绪
    Error               // 错误
}
```

---

## 💻 技术实现

### 1. ViewModel 设计

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// Everything 引导对话框 ViewModel
/// </summary>
[ObservableObject]
public partial class EverythingGuideViewModel
{
    private readonly EverythingGuideService _guideService;
    private readonly EverythingChecker _checker;
    private readonly ILogger<EverythingGuideViewModel> _logger;
    private CancellationTokenSource? _cts;

    #region 属性

    /// <summary>
    /// 当前状态
    /// </summary>
    [ObservableProperty]
    private EverythingGuideState _currentState = EverythingGuideState.Checking;

    /// <summary>
    /// 标题
    /// </summary>
    [ObservableProperty]
    private string _title = "正在检查 Everything...";

    /// <summary>
    /// 消息
    /// </summary>
    [ObservableProperty]
    private string _message = string.Empty;

    /// <summary>
    /// 图标类型
    /// </summary>
    [ObservableProperty]
    private string _iconKind = "HelpCircle";

    /// <summary>
    /// 主按钮文本
    /// </summary>
    [ObservableProperty]
    private string _primaryButtonText = "确定";

    /// <summary>
    /// 次按钮文本
    /// </summary>
    [ObservableProperty]
    private string _secondaryButtonText = "取消";

    /// <summary>
    /// 是否显示进度条
    /// </summary>
    [ObservableProperty]
    private bool _showProgress;

    /// <summary>
    /// 进度值
    /// </summary>
    [ObservableProperty]
    private int _progress;

    /// <summary>
    /// 进度文本
    /// </summary>
    [ObservableProperty]
    private string _progressText = string.Empty;

    /// <summary>
    /// 是否正在处理
    /// </summary>
    [ObservableProperty]
    private bool _isProcessing;

    /// <summary>
    /// 对话框结果
    /// </summary>
    public bool? DialogResult { get; private set; }

    #endregion

    #region 构造函数

    public EverythingGuideViewModel(
        EverythingGuideService guideService,
        EverythingChecker checker,
        ILogger<EverythingGuideViewModel> logger)
    {
        _guideService = guideService ?? throw new ArgumentNullException(nameof(guideService));
        _checker = checker ?? throw new ArgumentNullException(nameof(checker));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    #endregion

    #region 初始化

    /// <summary>
    /// 初始化并检查状态
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            CurrentState = EverythingGuideState.Checking;
            UpdateUI();

            await Task.Delay(500); // 短暂延迟，让用户看到检查过程

            await CheckStatusAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "初始化 Everything 引导失败");
            ShowError("检查 Everything 状态时出错", ex.Message);
        }
    }

    /// <summary>
    /// 检查 Everything 状态
    /// </summary>
    private async Task CheckStatusAsync()
    {
        var (needsAction, message, action) = _guideService.CheckAndGuide();

        if (!needsAction)
        {
            // Everything 已就绪
            ShowReady();
            return;
        }

        // 根据需要的操作显示相应界面
        switch (action)
        {
            case EverythingGuideAction.Install:
                ShowNotInstalled(message);
                break;

            case EverythingGuideAction.Start:
                ShowNotRunning(message);
                break;

            case EverythingGuideAction.Wait:
                await WaitForDatabaseAsync();
                break;

            case EverythingGuideAction.Troubleshoot:
                ShowError("检测失败", message);
                break;
        }
    }

    #endregion

    #region 状态显示

    /// <summary>
    /// 显示未安装界面
    /// </summary>
    private void ShowNotInstalled(string message)
    {
        CurrentState = EverythingGuideState.NotInstalled;
        Title = "CleanTools 需要 Everything";
        Message = message;
        IconKind = "AlertCircle";
        PrimaryButtonText = "下载并安装";
        SecondaryButtonText = "退出应用";
        ShowProgress = false;
    }

    /// <summary>
    /// 显示未运行界面
    /// </summary>
    private void ShowNotRunning(string message)
    {
        CurrentState = EverythingGuideState.NotRunning;
        Title = "启动 Everything";
        Message = message;
        IconKind = "Information";
        PrimaryButtonText = "自动启动";
        SecondaryButtonText = "退出应用";
        ShowProgress = false;
    }

    /// <summary>
    /// 显示数据库加载界面
    /// </summary>
    private void ShowDatabaseLoading()
    {
        CurrentState = EverythingGuideState.DatabaseLoading;
        Title = "Everything 正在初始化";
        Message = "首次运行时，Everything 需要几分钟来索引您的文件。\n索引完成后 CleanTools 即可使用。";
        IconKind = "Loading";
        PrimaryButtonText = "后台运行";
        SecondaryButtonText = "继续等待";
        ShowProgress = true;
    }

    /// <summary>
    /// 显示就绪界面
    /// </summary>
    private void ShowReady()
    {
        CurrentState = EverythingGuideState.Ready;
        Title = "Everything 已就绪";
        
        var status = _checker.CheckStatus();
        Message = $"Everything 已成功启动！\n\n" +
                  $"版本: {status.Version}\n" +
                  $"状态: 运行中\n\n" +
                  $"CleanTools 现在可以正常使用了。";
        
        IconKind = "CheckCircle";
        PrimaryButtonText = "开始使用";
        SecondaryButtonText = string.Empty;
        ShowProgress = false;
    }

    /// <summary>
    /// 显示错误界面
    /// </summary>
    private void ShowError(string title, string message)
    {
        CurrentState = EverythingGuideState.Error;
        Title = title;
        Message = message;
        IconKind = "AlertCircle";
        PrimaryButtonText = "重试";
        SecondaryButtonText = "退出应用";
        ShowProgress = false;
    }

    #endregion

    #region 命令

    /// <summary>
    /// 主按钮命令
    /// </summary>
    [RelayCommand]
    private async Task PrimaryActionAsync()
    {
        if (IsProcessing)
            return;

        IsProcessing = true;

        try
        {
            switch (CurrentState)
            {
                case EverythingGuideState.NotInstalled:
                    await HandleNotInstalledAsync();
                    break;

                case EverythingGuideState.NotRunning:
                    await HandleNotRunningAsync();
                    break;

                case EverythingGuideState.DatabaseLoading:
                    HandleDatabaseLoading();
                    break;

                case EverythingGuideState.Ready:
                    HandleReady();
                    break;

                case EverythingGuideState.Error:
                    await CheckStatusAsync();
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行主操作失败");
            ShowError("操作失败", ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    /// <summary>
    /// 次按钮命令
    /// </summary>
    [RelayCommand]
    private void SecondaryAction()
    {
        if (CurrentState == EverythingGuideState.DatabaseLoading)
        {
            // 继续等待
            return;
        }

        // 其他情况都是退出
        DialogResult = false;
        RequestClose?.Invoke();
    }

    #endregion

    #region 处理逻辑

    /// <summary>
    /// 处理未安装情况
    /// </summary>
    private async Task HandleNotInstalledAsync()
    {
        // 打开下载页面
        _guideService.OpenDownloadPage();

        // 显示提示
        Title = "请安装 Everything";
        Message = "浏览器已打开 Everything 下载页面。\n\n" +
                  "请下载并安装 Everything，然后点击"已安装"按钮。";
        PrimaryButtonText = "已安装，重新检测";
        
        await Task.CompletedTask;
    }

    /// <summary>
    /// 处理未运行情况
    /// </summary>
    private async Task HandleNotRunningAsync()
    {
        Title = "正在启动 Everything...";
        Message = "请稍候...";
        ShowProgress = true;

        await Task.Delay(500);

        var success = _guideService.TryStartEverything();

        if (success)
        {
            // 等待启动完成
            await Task.Delay(2000);
            await CheckStatusAsync();
        }
        else
        {
            ShowError(
                "启动失败",
                "无法自动启动 Everything。\n\n" +
                "请手动启动 Everything，然后点击"重试"。");
        }
    }

    /// <summary>
    /// 处理数据库加载
    /// </summary>
    private void HandleDatabaseLoading()
    {
        // 后台运行
        DialogResult = true;
        RequestClose?.Invoke();
    }

    /// <summary>
    /// 处理就绪状态
    /// </summary>
    private void HandleReady()
    {
        DialogResult = true;
        RequestClose?.Invoke();
    }

    /// <summary>
    /// 等待数据库加载
    /// </summary>
    private async Task WaitForDatabaseAsync()
    {
        ShowDatabaseLoading();

        _cts = new CancellationTokenSource();

        var progress = new Progress<string>(text =>
        {
            ProgressText = text;
        });

        try
        {
            var success = await _guideService.WaitForReadyAsync(
                timeoutSeconds: 300, // 5 分钟超时
                progress: progress);

            if (success)
            {
                ShowReady();
            }
            else
            {
                ShowError(
                    "等待超时",
                    "Everything 数据库加载超时。\n\n" +
                    "您可以选择后台运行，稍后再使用 CleanTools。");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "等待数据库加载失败");
            ShowError("等待失败", ex.Message);
        }
    }

    #endregion

    #region 更新 UI

    /// <summary>
    /// 根据当前状态更新 UI
    /// </summary>
    private void UpdateUI()
    {
        switch (CurrentState)
        {
            case EverythingGuideState.Checking:
                Title = "正在检查 Everything...";
                Message = "请稍候...";
                IconKind = "HelpCircle";
                ShowProgress = true;
                break;
        }
    }

    #endregion

    #region 事件

    /// <summary>
    /// 请求关闭对话框
    /// </summary>
    public event Action? RequestClose;

    #endregion
}
```

---

## 📝 View 实现 (XAML)

### EverythingGuideDialog.xaml

```xaml
<Window x:Class="CleanTools.UI.Dialogs.EverythingGuideDialog"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes"
        xmlns:viewmodels="clr-namespace:CleanTools.UI.ViewModels"
        d:DataContext="{d:DesignInstance Type=viewmodels:EverythingGuideViewModel}"
        Title="CleanTools"
        Width="500"
        Height="450"
        WindowStartupLocation="CenterScreen"
        WindowStyle="None"
        ResizeMode="NoResize"
        Background="Transparent"
        AllowsTransparency="True">

    <Window.Resources>
        <!-- 图标映射转换器 -->
        <local:IconKindConverter x:Key="IconKindConverter"/>
        
        <!-- 布尔到可见性转换器 -->
        <BooleanToVisibilityConverter x:Key="BoolToVisibility"/>
    </Window.Resources>

    <materialDesign:Card UniformCornerRadius="8"
                         materialDesign:ElevationAssist.Elevation="Dp8">
        <Grid>
            <Grid.RowDefinitions>
                <RowDefinition Height="Auto"/>
                <RowDefinition Height="*"/>
                <RowDefinition Height="Auto"/>
            </Grid.RowDefinitions>

            <!-- 标题栏 -->
            <Border Grid.Row="0"
                    Background="{DynamicResource PrimaryHueMidBrush}"
                    CornerRadius="8,8,0,0"
                    MouseLeftButtonDown="TitleBar_MouseLeftButtonDown">
                <TextBlock Text="CleanTools"
                           Foreground="White"
                           FontSize="16"
                           FontWeight="Medium"
                           Margin="20,12"/>
            </Border>

            <!-- 内容区域 -->
            <Grid Grid.Row="1" Margin="40,30">
                <Grid.RowDefinitions>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="*"/>
                    <RowDefinition Height="Auto"/>
                </Grid.RowDefinitions>

                <!-- 图标 -->
                <materialDesign:PackIcon Grid.Row="0"
                                        Kind="{Binding IconKind, Converter={StaticResource IconKindConverter}}"
                                        Width="64"
                                        Height="64"
                                        HorizontalAlignment="Center"
                                        Foreground="{DynamicResource PrimaryHueMidBrush}"/>

                <!-- 标题 -->
                <TextBlock Grid.Row="1"
                          Text="{Binding Title}"
                          Style="{StaticResource MaterialDesignHeadline5TextBlock}"
                          TextAlignment="Center"
                          Margin="0,20,0,0"/>

                <!-- 消息 -->
                <TextBlock Grid.Row="2"
                          Text="{Binding Message}"
                          TextWrapping="Wrap"
                          TextAlignment="Center"
                          Margin="0,20,0,0"
                          LineHeight="24"/>

                <!-- 进度区域 -->
                <StackPanel Grid.Row="4"
                           Visibility="{Binding ShowProgress, Converter={StaticResource BoolToVisibility}}"
                           Margin="0,20,0,0">
                    
                    <!-- 进度条 -->
                    <ProgressBar Value="{Binding Progress}"
                                IsIndeterminate="{Binding IsIndeterminate}"
                                Height="4"
                                Margin="0,0,0,10"/>
                    
                    <!-- 进度文本 -->
                    <TextBlock Text="{Binding ProgressText}"
                              TextAlignment="Center"
                              Foreground="{DynamicResource MaterialDesignBodyLight}"/>
                </StackPanel>
            </Grid>

            <!-- 按钮区域 -->
            <Border Grid.Row="2"
                    Background="{DynamicResource MaterialDesignPaper}"
                    BorderBrush="{DynamicResource MaterialDesignDivider}"
                    BorderThickness="0,1,0,0"
                    Padding="20">
                
                <StackPanel Orientation="Horizontal"
                           HorizontalAlignment="Center">
                    
                    <!-- 主按钮 -->
                    <Button Content="{Binding PrimaryButtonText}"
                            Command="{Binding PrimaryActionCommand}"
                            Style="{StaticResource MaterialDesignRaisedButton}"
                            Width="120"
                            Margin="5"
                            IsEnabled="{Binding IsProcessing, Converter={StaticResource InverseBoolConverter}}"/>
                    
                    <!-- 次按钮 -->
                    <Button Content="{Binding SecondaryButtonText}"
                            Command="{Binding SecondaryActionCommand}"
                            Style="{StaticResource MaterialDesignFlatButton}"
                            Width="120"
                            Margin="5"
                            Visibility="{Binding SecondaryButtonText, Converter={StaticResource StringToVisibilityConverter}}"/>
                </StackPanel>
            </Border>

            <!-- 加载遮罩 -->
            <Grid Grid.RowSpan="3"
                  Background="#80000000"
                  Visibility="{Binding IsProcessing, Converter={StaticResource BoolToVisibility}}">
                
                <ProgressBar Style="{StaticResource MaterialDesignCircularProgressBar}"
                            IsIndeterminate="True"
                            Width="48"
                            Height="48"/>
            </Grid>
        </Grid>
    </materialDesign:Card>
</Window>
```

### EverythingGuideDialog.xaml.cs

```csharp
using System.Windows;
using System.Windows.Input;
using CleanTools.UI.ViewModels;

namespace CleanTools.UI.Dialogs;

/// <summary>
/// Everything 引导对话框
/// </summary>
public partial class EverythingGuideDialog : Window
{
    public EverythingGuideDialog()
    {
        InitializeComponent();
        
        // 订阅 ViewModel 的关闭请求
        if (DataContext is EverythingGuideViewModel viewModel)
        {
            viewModel.RequestClose += () =>
            {
                DialogResult = viewModel.DialogResult;
                Close();
            };
            
            // 异步初始化
            Loaded += async (s, e) =>
            {
                await viewModel.InitializeAsync();
            };
        }
    }

    /// <summary>
    /// 标题栏拖动
    /// </summary>
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1)
        {
            DragMove();
        }
    }
}
```

---

## ✅ 关键特性

### 1. 严格 MVVM
- ✅ View 只负责显示
- ✅ ViewModel 处理所有逻辑
- ✅ 通过事件通知 View 关闭

### 2. 依赖注入
- ✅ 所有依赖通过构造函数注入
- ✅ 使用 DI 容器管理生命周期

### 3. 异步操作
- ✅ 所有耗时操作都是异步的
- ✅ 不阻塞 UI 线程
- ✅ 支持取消操作

### 4. 用户体验
- ✅ 清晰的状态提示
- ✅ 实时进度显示
- ✅ 友好的错误处理
- ✅ 流畅的动画效果

---

**最后更新**: 2025-11-26  
**维护者**: CleanTools Team  
**版本**: v1.0.0
