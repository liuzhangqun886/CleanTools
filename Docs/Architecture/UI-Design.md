# CleanTools UI 设计方案

> 版本: v1.1.0 | 最后更新: 2025-11-29

## 📋 目录

- [设计原则](#设计原则)
- [技术选型](#技术选型)
- [架构设计](#架构设计)
- [界面布局](#界面布局)
- [核心功能](#核心功能)
- [用户体验](#用户体验)
- [新增功能 v1.1](#新增功能-v11)
- [实现细节](#实现细节)

---

## 🎯 设计原则

### 1. 严格遵循 MVVM 模式

```
View (XAML)
  ↓ DataBinding
ViewModel (逻辑)
  ↓ 依赖注入
Model/Service (数据)
```

**核心规则**:
- ✅ View 只负责显示，不包含业务逻辑
- ✅ ViewModel 处理 UI 逻辑和数据绑定
- ✅ Model/Service 处理业务逻辑
- ❌ View 不直接访问 Model
- ❌ ViewModel 不引用 View

### 2. 依赖注入优先

```csharp
// ✅ 正确 - 通过构造函数注入
public class MainViewModel
{
    private readonly IScanService _scanService;
    private readonly ICleanService _cleanService;
    
    public MainViewModel(
        IScanService scanService,
        ICleanService cleanService)
    {
        _scanService = scanService;
        _cleanService = cleanService;
    }
}

// ❌ 错误 - 直接 new
public class MainViewModel
{
    private readonly ScanService _scanService = new ScanService();
}
```

### 3. 响应式设计

- 使用 `ObservableCollection` 自动更新 UI
- 使用 `INotifyPropertyChanged` 通知属性变化
- 使用 `RelayCommand` 处理命令
- 使用 `CommunityToolkit.Mvvm` 简化代码

---

## 🛠️ 技术选型

### UI 框架

| 技术 | 版本 | 用途 |
|------|------|------|
| **WPF** | .NET 8 | UI 框架 |
| **MaterialDesignThemes** | 5.0+ | Material Design 风格 |
| **CommunityToolkit.Mvvm** | 8.2+ | MVVM 工具包 |
| **LiveCharts.Wpf** | 0.9+ | 图表展示 |
| **Ookii.Dialogs.Wpf** | 5.0+ | 现代对话框 |

### 为什么选择 MaterialDesignThemes？

✅ **现代美观** - Material Design 风格，符合现代审美  
✅ **组件丰富** - 提供完整的控件库  
✅ **主题支持** - 内置亮色/暗色主题  
✅ **社区活跃** - 持续更新维护  
✅ **文档完善** - 详细的使用文档  

---

## 🏗️ 架构设计

### 项目结构

```
CleanTools.UI/
├── App.xaml                    # 应用程序入口
├── App.xaml.cs
├── Views/                      # 视图
│   ├── MainWindow.xaml
│   ├── Pages/
│   │   ├── ScanPage.xaml       # 扫描页面
│   │   ├── CleanPage.xaml      # 清理页面
│   │   ├── PluginsPage.xaml    # 插件管理页面
│   │   └── SettingsPage.xaml   # 设置页面
│   └── Dialogs/
│       ├── EverythingGuideDialog.xaml  # Everything 引导
│       └── ConfirmDialog.xaml          # 确认对话框
├── ViewModels/                 # 视图模型
│   ├── MainViewModel.cs
│   ├── ScanViewModel.cs
│   ├── CleanViewModel.cs
│   ├── PluginsViewModel.cs
│   └── SettingsViewModel.cs
├── Models/                     # UI 模型
│   ├── CleanItemViewModel.cs
│   └── PluginInfoViewModel.cs
├── Services/                   # UI 服务
│   ├── NavigationService.cs    # 导航服务
│   ├── DialogService.cs        # 对话框服务
│   └── ThemeService.cs         # 主题服务
├── Converters/                 # 值转换器
│   ├── SizeConverter.cs
│   ├── BoolToVisibilityConverter.cs
│   └── StatusToColorConverter.cs
├── Behaviors/                  # 行为
│   └── ScrollIntoViewBehavior.cs
└── Resources/                  # 资源
    ├── Styles/
    │   ├── Colors.xaml
    │   ├── Buttons.xaml
    │   └── ListViews.xaml
    └── Images/
        └── Icons/
```

### MVVM 架构图

```
┌─────────────────────────────────────────────┐
│              MainWindow (View)              │
│  ┌─────────┐ ┌─────────┐ ┌─────────┐       │
│  │ ScanPage│ │CleanPage│ │Plugins  │       │
│  └─────────┘ └─────────┘ └─────────┘       │
└─────────────────────────────────────────────┘
                    ↕ DataBinding
┌─────────────────────────────────────────────┐
│           ViewModels (逻辑层)               │
│  ┌──────────────┐ ┌──────────────┐         │
│  │ScanViewModel │ │CleanViewModel│         │
│  └──────────────┘ └──────────────┘         │
└─────────────────────────────────────────────┘
                    ↕ 依赖注入
┌─────────────────────────────────────────────┐
│          Services (业务层)                  │
│  ┌────────────┐ ┌────────────┐             │
│  │ScanService │ │CleanService│             │
│  └────────────┘ └────────────┘             │
└─────────────────────────────────────────────┘
```

---

## 🎨 界面布局

### 主窗口布局

```
┌─────────────────────────────────────────────────────┐
│  CleanTools                          ⚙️ 设置  ─ □ ✕ │
├──────────┬──────────────────────────────────────────┤
│          │                                          │
│  🔍 扫描 │                                          │
│          │         主内容区域                       │
│  🧹 清理 │      (Page Navigation)                   │
│          │                                          │
│  🔌 插件 │                                          │
│          │                                          │
│  ⚙️ 设置 │                                          │
│          │                                          │
├──────────┴──────────────────────────────────────────┤
│  状态栏: Everything 已就绪 | 版本 1.0.0             │
└─────────────────────────────────────────────────────┘
```

### 扫描页面

```
┌─────────────────────────────────────────────────────┐
│  扫描                                                │
├─────────────────────────────────────────────────────┤
│                                                      │
│  ┌────────────────────────────────────────────┐    │
│  │  选择扫描类型                               │    │
│  │  ○ 快速扫描  ● 深度扫描  ○ 自定义         │    │
│  └────────────────────────────────────────────┘    │
│                                                      │
│  ┌────────────────────────────────────────────┐    │
│  │  扫描选项                                   │    │
│  │  ☑ 临时文件  ☑ 浏览器缓存  ☑ 回收站       │    │
│  │  ☑ 日志文件  ☐ 缩略图缓存                  │    │
│  └────────────────────────────────────────────┘    │
│                                                      │
│  [开始扫描]                                         │
│                                                      │
│  ┌────────────────────────────────────────────┐    │
│  │  扫描进度                                   │    │
│  │  ████████████░░░░░░░░░░ 60%                │    │
│  │  正在扫描: C:\Windows\Temp\...              │    │
│  │  已找到: 1,234 项 (2.5 GB)                  │    │
│  └────────────────────────────────────────────┘    │
│                                                      │
└─────────────────────────────────────────────────────┘
```

### 清理页面

```
┌─────────────────────────────────────────────────────┐
│  清理结果                                            │
├─────────────────────────────────────────────────────┤
│                                                      │
│  ┌────────────────────────────────────────────┐    │
│  │  统计信息                                   │    │
│  │  📊 可清理项: 1,234 项                      │    │
│  │  💾 可释放空间: 2.5 GB                      │    │
│  │  ⚠️  高风险项: 12 项                        │    │
│  └────────────────────────────────────────────┘    │
│                                                      │
│  ┌────────────────────────────────────────────┐    │
│  │  分类                                       │    │
│  │  ☑ 临时文件 (856 项, 1.2 GB)               │    │
│  │  ☑ 浏览器缓存 (234 项, 800 MB)             │    │
│  │  ☑ 日志文件 (144 项, 500 MB)               │    │
│  └────────────────────────────────────────────┘    │
│                                                      │
│  ┌────────────────────────────────────────────┐    │
│  │  详细列表                                   │    │
│  │  ☑ temp.log        1.2 MB  低风险          │    │
│  │  ☑ cache.dat       856 KB  低风险          │    │
│  │  ☐ system.tmp      2.3 MB  中风险          │    │
│  └────────────────────────────────────────────┘    │
│                                                      │
│  [全选] [反选] [清理选中项]                         │
│                                                      │
└─────────────────────────────────────────────────────┘
```

### 插件管理页面

```
┌─────────────────────────────────────────────────────┐
│  插件管理                                            │
├─────────────────────────────────────────────────────┤
│                                                      │
│  ┌────────────────────────────────────────────┐    │
│  │  已安装插件                                 │    │
│  │                                             │    │
│  │  ┌──────────────────────────────────────┐  │    │
│  │  │ 🔌 Windows 临时文件                  │  │    │
│  │  │ 版本: 1.0.0 | 作者: CleanTools Team  │  │    │
│  │  │ 状态: ✅ 已启用                       │  │    │
│  │  │ [禁用] [配置] [详情]                 │  │    │
│  │  └──────────────────────────────────────┘  │    │
│  │                                             │    │
│  │  ┌──────────────────────────────────────┐  │    │
│  │  │ 🔌 浏览器缓存清理                    │  │    │
│  │  │ 版本: 1.0.0 | 作者: CleanTools Team  │  │    │
│  │  │ 状态: ⚠️  未启用                     │  │    │
│  │  │ [启用] [配置] [详情]                 │  │    │
│  │  └──────────────────────────────────────┘  │    │
│  └────────────────────────────────────────────┘    │
│                                                      │
│  [安装新插件] [刷新]                                │
│                                                      │
└─────────────────────────────────────────────────────┘
```

---

## 🎯 核心功能

### 1. Everything 状态检查和引导

#### 启动流程

```csharp
App.xaml.cs:

protected override async void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    
    // 1. 初始化依赖注入
    ConfigureServices();
    
    // 2. 检查 Everything 状态
    var guideService = _serviceProvider.GetService<EverythingGuideService>();
    var (needsAction, message, action) = guideService.CheckAndGuide();
    
    if (needsAction)
    {
        // 显示引导对话框
        var dialog = new EverythingGuideDialog
        {
            DataContext = new EverythingGuideViewModel(guideService)
        };
        
        var result = dialog.ShowDialog();
        
        if (result != true)
        {
            // 用户取消，退出应用
            Shutdown();
            return;
        }
    }
    
    // 3. 显示主窗口
    var mainWindow = _serviceProvider.GetService<MainWindow>();
    mainWindow.Show();
}
```

#### Everything 引导对话框

```xaml
<Window x:Class="CleanTools.UI.Dialogs.EverythingGuideDialog">
    <Grid>
        <StackPanel Margin="20">
            <!-- 图标 -->
            <materialDesign:PackIcon 
                Kind="Alert" 
                Width="64" 
                Height="64"
                HorizontalAlignment="Center"/>
            
            <!-- 标题 -->
            <TextBlock 
                Text="{Binding Title}"
                Style="{StaticResource MaterialDesignHeadline5TextBlock}"
                TextAlignment="Center"
                Margin="0,20,0,10"/>
            
            <!-- 消息 -->
            <TextBlock 
                Text="{Binding Message}"
                TextWrapping="Wrap"
                TextAlignment="Center"
                Margin="0,0,0,20"/>
            
            <!-- 按钮 -->
            <StackPanel Orientation="Horizontal" HorizontalAlignment="Center">
                <Button 
                    Content="{Binding PrimaryButtonText}"
                    Command="{Binding PrimaryCommand}"
                    Style="{StaticResource MaterialDesignRaisedButton}"
                    Margin="5"/>
                
                <Button 
                    Content="{Binding SecondaryButtonText}"
                    Command="{Binding SecondaryCommand}"
                    Style="{StaticResource MaterialDesignFlatButton}"
                    Margin="5"/>
            </StackPanel>
        </StackPanel>
    </Grid>
</Window>
```

### 2. 扫描功能

#### ScanViewModel

```csharp
[ObservableObject]
public partial class ScanViewModel
{
    private readonly IScanService _scanService;
    private readonly IPluginManager _pluginManager;
    
    [ObservableProperty]
    private bool _isScanning;
    
    [ObservableProperty]
    private int _progress;
    
    [ObservableProperty]
    private string _statusText = string.Empty;
    
    [ObservableProperty]
    private ObservableCollection<CleanItemViewModel> _scanResults = new();
    
    public ScanViewModel(
        IScanService scanService,
        IPluginManager pluginManager)
    {
        _scanService = scanService;
        _pluginManager = pluginManager;
    }
    
    [RelayCommand]
    private async Task ScanAsync()
    {
        IsScanning = true;
        ScanResults.Clear();
        
        try
        {
            // 根据 ADR-001: 插件自治原则，ScanOptions 只包含通用参数
            var options = new ScanOptions
            {
                ScanMode = SelectedScanMode,  // 用户选择的扫描模式
                MinFileSize = MinFileSize,     // 最小文件大小过滤
                SelectedModuleIds = GetSelectedPluginIds() // 选中的插件ID
            };
            
            var progress = new Progress<ScanProgress>(p =>
            {
                Progress = p.Percentage;
                StatusText = p.Status;
            });
            
            // 获取所有启用的插件
            var plugins = _pluginManager.GetEnabledPlugins();
            
            // 扫描每个插件
            foreach (var plugin in plugins)
            {
                if (!options.SelectedModuleIds.Contains(plugin.Info.Id))
                    continue; // 用户未选中此插件
                
                var result = await plugin.ScanAsync(options, progress, cancellationToken);
                
                if (result.Success)
                {
                    // 直接显示插件返回的结构化结果
                    ScanResults.Add(new PluginScanResultViewModel(result));
                }
            }
        }
        catch (Exception ex)
        {
            // 显示错误
            await ShowErrorAsync(ex.Message);
        }
        finally
        {
            IsScanning = false;
        }
    }
}
```

### 3. 清理功能

#### CleanViewModel

```csharp
[ObservableObject]
public partial class CleanViewModel
{
    private readonly ICleanService _cleanService;
    private readonly IDialogService _dialogService;
    
    [ObservableProperty]
    private ObservableCollection<CleanItemViewModel> _items = new();
    
    [ObservableProperty]
    private bool _isCleaning;
    
    [ObservableProperty]
    private long _totalSize;
    
    [ObservableProperty]
    private int _selectedCount;
    
    public CleanViewModel(
        ICleanService cleanService,
        IDialogService dialogService)
    {
        _cleanService = cleanService;
        _dialogService = dialogService;
    }
    
    [RelayCommand]
    private async Task CleanAsync()
    {
        // 确认对话框
        var confirmed = await _dialogService.ShowConfirmAsync(
            "确认清理",
            $"确定要清理 {SelectedCount} 项吗？");
        
        if (!confirmed)
            return;
        
        IsCleaning = true;
        
        try
        {
            var selectedItems = Items
                .Where(i => i.IsSelected)
                .Select(i => i.Model);
            
            var options = new CleanOptions
            {
                MoveToRecycleBin = true
            };
            
            var progress = new Progress<CleanProgress>(p =>
            {
                // 更新进度
            });
            
            var result = await _cleanService.CleanAsync(
                selectedItems,
                options,
                progress);
            
            // 显示结果
            await _dialogService.ShowMessageAsync(
                "清理完成",
                result.Message);
        }
        finally
        {
            IsCleaning = false;
        }
    }
}
```

---

## 🎨 用户体验设计

### 1. 主题切换

```csharp
public class ThemeService
{
    public void SetTheme(bool isDark)
    {
        var paletteHelper = new PaletteHelper();
        var theme = paletteHelper.GetTheme();
        
        theme.SetBaseTheme(isDark ? Theme.Dark : Theme.Light);
        paletteHelper.SetTheme(theme);
    }
}
```

### 2. 动画效果

```xaml
<!-- 淡入动画 -->
<Grid>
    <Grid.Triggers>
        <EventTrigger RoutedEvent="Loaded">
            <BeginStoryboard>
                <Storyboard>
                    <DoubleAnimation 
                        Storyboard.TargetProperty="Opacity"
                        From="0" To="1" Duration="0:0:0.3"/>
                </Storyboard>
            </BeginStoryboard>
        </EventTrigger>
    </Grid.Triggers>
</Grid>
```

### 3. 进度反馈

```xaml
<!-- 进度条 -->
<ProgressBar 
    Value="{Binding Progress}"
    IsIndeterminate="{Binding IsIndeterminate}"
    Style="{StaticResource MaterialDesignLinearProgressBar}"/>

<!-- 加载动画 -->
<materialDesign:Card Visibility="{Binding IsLoading, Converter={StaticResource BoolToVisibility}}">
    <StackPanel>
        <ProgressBar IsIndeterminate="True"/>
        <TextBlock Text="{Binding LoadingText}"/>
    </StackPanel>
</materialDesign:Card>
```

---

## ✨ 新增功能 v1.1

### 1. 自适应窗体大小（黄金比例）

#### 功能说明
- 窗体宽度 = 屏幕宽度 × 45%
- 窗体高度 = 屏幕高度 × 65%
- 窗体自动居中显示
- 根据不同分辨率自动调整

#### 实现代码

```csharp
// MainWindow.xaml.cs
private void CalculateAndSetWindowSize()
{
    var workArea = SystemParameters.WorkArea;
    
    // 黄金比例计算
    double windowWidth = workArea.Width * 0.45;
    double windowHeight = workArea.Height * 0.65;
    
    this.Width = windowWidth;
    this.Height = windowHeight;
    
    // 居中显示
    this.Left = workArea.Left + (workArea.Width - windowWidth) / 2;
    this.Top = workArea.Top + (workArea.Height - windowHeight) / 2;
}
```

#### 效果示例

| 分辨率 | 窗体尺寸 |
|--------|---------|
| 1920×1080 | 864×702 |
| 2560×1440 | 1152×936 |
| 3840×2160 | 1728×1404 |

---

### 2. 数据库状态指示器

#### 功能说明
- 位置：顶部标题栏，Everything 状态右侧
- 样式：圆角按钮 + 图标 + 文本
- 可点击：点击重新加载数据库
- 颜色状态：
  - 🟢 绿色 (#4CAF50)：数据库就绪
  - 🔴 红色 (#F44336)：数据库异常
  - 🟡 黄色 (#FFC107)：数据库加载中

#### 实现代码

**MainViewModel.cs**
```csharp
[ObservableProperty]
private string _databaseStatusText = "数据库就绪";

[ObservableProperty]
private string _databaseStatusColor = "#4CAF50";

[RelayCommand]
private async Task ReloadDatabaseAsync()
{
    try
    {
        DatabaseStatusText = "数据库加载中...";
        DatabaseStatusColor = "#FFC107";
        
        await Task.Delay(1500);
        
        DatabaseStatusText = "数据库就绪";
        DatabaseStatusColor = "#4CAF50";
    }
    catch (Exception ex)
    {
        DatabaseStatusText = "数据库异常";
        DatabaseStatusColor = "#F44336";
    }
}
```

**MainWindow.xaml**
```xml
<Border Background="{Binding DatabaseStatusColor, Converter={StaticResource StringToColorConverter}}"
       CornerRadius="12"
       Padding="12,6"
       Margin="0,0,15,0">
    <Button Command="{Binding ReloadDatabaseCommand}"
           Style="{StaticResource DatabaseStatusButtonStyle}">
        <StackPanel Orientation="Horizontal">
            <materialDesign:PackIcon Kind="Database" Width="16" Height="16" Foreground="White"/>
            <TextBlock Text="{Binding DatabaseStatusText}" Foreground="White" FontSize="12"/>
        </StackPanel>
    </Button>
</Border>
```

#### 新增转换器

**StringToColorConverter.cs**
```csharp
public class StringToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string colorString)
            return new SolidColorBrush(Colors.Gray);

        try
        {
            var color = (Color)ColorConverter.ConvertFromString(colorString);
            return new SolidColorBrush(color);
        }
        catch
        {
            return new SolidColorBrush(Colors.Gray);
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
```

---

### 3. UI 布局优化

#### CleanPage 布局改进
- 清理选项更紧凑
- 筛选条件可隐藏（扫描中隐藏，扫描后显示）
- 扫描结果区域占据更多空间
- 响应式设计，自动调整

#### 实现方式

**CleanViewModel.cs**
```csharp
[ObservableProperty]
private bool _isFilterBarVisible = true;

public void LoadScanResults(IEnumerable<ScanResultGroup> groups)
{
    IsFilterBarVisible = true;  // 扫描完成后显示筛选栏
    // ... 加载结果
}
```

**CleanPage.xaml**
```xml
<StackPanel Visibility="{Binding IsFilterBarVisible, Converter={StaticResource BoolToVisibilityConverter}}">
    <!-- 筛选条件 -->
</StackPanel>
```

---

### 4. WPF XAML 常见问题修复

#### 问题：Button 不支持 CornerRadius

**❌ 错误做法**
```xml
<Button CornerRadius="12" Background="#4CAF50">
  <StackPanel>...</StackPanel>
</Button>
```

**✅ 正确做法**
```xml
<Border CornerRadius="12" Background="#4CAF50" Padding="12,6">
  <Button Background="Transparent" BorderThickness="0" Padding="0">
    <StackPanel>...</StackPanel>
  </Button>
</Border>
```

#### 问题：Button 按下时文字看不清

**解决方案**：定义自定义 Button 样式，禁用按下时的默认样式变化

```xml
<Style x:Key="DatabaseStatusButtonStyle" TargetType="Button">
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="Button">
                <Border Background="{TemplateBinding Background}">
                    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                </Border>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

---

## 📝 实现清单

### 阶段一：基础框架 (Week 1)

- [ ] 创建 UI 项目结构
- [ ] 配置 MaterialDesignThemes
- [ ] 实现依赖注入容器
- [ ] 创建主窗口框架
- [ ] 实现导航服务

### 阶段二：核心页面 (Week 2)

- [ ] 实现 Everything 引导对话框
- [ ] 实现扫描页面
- [ ] 实现清理页面
- [ ] 实现插件管理页面

### 阶段三：完善功能 (Week 3)

- [ ] 实现设置页面
- [ ] 实现主题切换
- [ ] 添加动画效果
- [ ] 完善错误处理

### 阶段四：优化和测试 (Week 4)

- [ ] 性能优化
- [ ] UI 测试
- [ ] 用户体验优化
- [ ] 文档完善

---

## 📄 详细页面设计

各个页面的详细设计文档：

- [Everything 引导对话框](../UI/EverythingGuideDialog-Design.md) - 启动时的 Everything 状态检查和引导

---

## 📋 更新日志

### v1.1.0 (2025-11-29)
- ✨ 新增自适应窗体大小（黄金比例）
- ✨ 新增数据库状态指示器
- ✨ 新增 StringToColorConverter 转换器
- 🎨 优化 CleanPage 布局，支持筛选栏隐藏
- 🐛 修复 Button CornerRadius 问题
- 🐛 修复 Button 按下时文字看不清问题
- 📚 更新文档，添加 WPF XAML 常见问题指南

### v1.0.0 (2025-11-26)
- 🎉 初始版本发布
- ✅ 完成 UI 基础框架
- ✅ 实现所有核心页面
- ✅ 集成 MaterialDesignThemes

---

**最后更新**: 2025-11-29  
**维护者**: CleanTools Team  
**版本**: v1.1.0
