# 扫描页面 - 详细设计

> 版本: v1.0.0 | 最后更新: 2025-11-26

## 🎯 页面概述

扫描页面是 CleanTools 的核心功能入口，负责：
- 选择扫描模式和选项
- 执行扫描操作
- 实时显示扫描进度
- 展示扫描结果统计

---

## 🎨 界面布局

### 主要区域划分

```
┌─────────────────────────────────────────────────┐
│  扫描                                           │
├─────────────────────────────────────────────────┤
│                                                 │
│  ┌───────────────────────────────────────────┐ │
│  │ 1. 扫描模式选择区                         │ │
│  └───────────────────────────────────────────┘ │
│                                                 │
│  ┌───────────────────────────────────────────┐ │
│  │ 2. 扫描选项配置区                         │ │
│  └───────────────────────────────────────────┘ │
│                                                 │
│  ┌───────────────────────────────────────────┐ │
│  │ 3. 操作按钮区                             │ │
│  └───────────────────────────────────────────┘ │
│                                                 │
│  ┌───────────────────────────────────────────┐ │
│  │ 4. 进度显示区                             │ │
│  └───────────────────────────────────────────┘ │
│                                                 │
│  ┌───────────────────────────────────────────┐ │
│  │ 5. 结果统计区                             │ │
│  └───────────────────────────────────────────┘ │
│                                                 │
└─────────────────────────────────────────────────┘
```

### 详细布局

```
┌─────────────────────────────────────────────────┐
│  🔍 扫描                                        │
├─────────────────────────────────────────────────┤
│                                                 │
│  扫描模式                                       │
│  ┌─────────────────────────────────────────┐   │
│  │ ○ 快速扫描  ● 深度扫描  ○ 自定义       │   │
│  │                                         │   │
│  │ 快速扫描: 仅扫描常见垃圾文件 (~1分钟)  │   │
│  │ 深度扫描: 全面扫描所有插件 (~5分钟)    │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
│  扫描插件 (按分类启用/禁用)                     │
│  ┌─────────────────────────────────────────┐   │
│  │ 系统清理 (4/5 启用)                     │   │
│  │   ☑ 临时文件         ☑ 回收站          │   │
│  │   ☑ 缩略图缓存       ☐ 预读取文件      │   │
│  │   ☑ Windows 更新缓存                    │   │
│  │                                         │   │
│  │ 浏览器清理 (2/3 启用)                   │   │
│  │   ☑ Chrome           ☑ Edge            │   │
│  │   ☐ Firefox                             │   │
│  │                                         │   │
│  │ 软件清理 (2/4 启用)                     │   │
│  │   ☑ 微信缓存         ☐ QQ 缓存         │   │
│  │   ☐ VSCode 缓存      ☑ 自定义清理      │   │
│  │                                         │   │
│  │   [管理自定义规则] (2 个规则)          │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
│  [开始扫描]  [停止]  [清除结果]                │
│                                                 │
│  ┌─────────────────────────────────────────┐   │
│  │ 扫描进度                                │   │
│  │ ████████████░░░░░░░░░░ 60%             │   │
│  │                                         │   │
│  │ 当前: 正在扫描临时文件...               │   │
│  │ 路径: C:\Windows\Temp\tmp1234.tmp      │   │
│  │ 速度: 1,234 文件/秒                     │   │
│  │ 已用时间: 00:01:23                      │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
│  ┌─────────────────────────────────────────┐   │
│  │ 扫描结果                                │   │
│  │                                         │   │
│  │  📊 已找到: 12,345 项                   │   │
│  │  💾 可释放: 2.5 GB                      │   │
│  │  ⚠️  高风险: 23 项                      │   │
│  │  ⏱️  用时: 00:02:15                     │   │
│  │                                         │   │
│  │  [查看详情]                             │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
└─────────────────────────────────────────────────┘
```

---

## 💻 ViewModel 设计

### ScanViewModel.cs

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CleanTools.UI.ViewModels;

[ObservableObject]
public partial class ScanViewModel
{
    private readonly IScanService _scanService;
    private readonly IPluginManager _pluginManager;
    private readonly INavigationService _navigationService;
    private readonly ILogger<ScanViewModel> _logger;
    private CancellationTokenSource? _cts;

    #region 属性

    // 扫描模式
    [ObservableProperty]
    private ScanMode _selectedMode = ScanMode.Deep;

    // 插件分组 (从 PluginManager 动态加载)
    [ObservableProperty]
    private ObservableCollection<PluginCategoryViewModel> _pluginCategories = new();
    
    // 或者简化为单个插件列表
    [ObservableProperty]
    private ObservableCollection<PluginViewModel> _availablePlugins = new();

    // 扫描状态
    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private int _progress;

    [ObservableProperty]
    private string _currentStatus = string.Empty;

    [ObservableProperty]
    private string _currentPath = string.Empty;

    [ObservableProperty]
    private int _filesPerSecond;

    [ObservableProperty]
    private TimeSpan _elapsedTime;

    // 扫描结果
    [ObservableProperty]
    private int _totalItems;

    [ObservableProperty]
    private long _totalSize;

    [ObservableProperty]
    private int _highRiskItems;

    [ObservableProperty]
    private ScanResult? _scanResult;

    #endregion

    public ScanViewModel(
        IScanService scanService,
        IPluginManager pluginManager,
        INavigationService navigationService,
        ILogger<ScanViewModel> logger)
    {
        _scanService = scanService;
        _pluginManager = pluginManager;
        _navigationService = navigationService;
        _logger = logger;
    }

    [RelayCommand]
    private async Task ScanAsync()
    {
        if (IsScanning) return;

        IsScanning = true;
        _cts = new CancellationTokenSource();

        try
        {
            // 构建扫描选项
            var options = BuildScanOptions();

            // 获取启用的插件
            var plugins = _pluginManager.GetEnabledPlugins();

            // 进度报告
            var progress = new Progress<ScanProgress>(UpdateProgress);

            // 执行扫描
            var result = await _scanService.ScanAllPluginsAsync(
                plugins,
                options,
                progress,
                _cts.Token);

            // 更新结果
            ScanResult = result;
            TotalItems = result.Items.Count();
            TotalSize = result.Items.Sum(i => i.Size);
            HighRiskItems = result.Items.Count(i => i.Risk == RiskLevel.High);

            _logger.LogInformation(
                "扫描完成: {Items} 项, {Size} 字节",
                TotalItems,
                TotalSize);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("扫描已取消");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "扫描失败");
            // 显示错误
        }
        finally
        {
            IsScanning = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    [RelayCommand]
    private void StopScan()
    {
        _cts?.Cancel();
    }

    [RelayCommand]
    private void ViewDetails()
    {
        if (ScanResult != null)
        {
            _navigationService.NavigateTo("Clean", ScanResult);
        }
    }

    /// <summary>
    /// 构建扫描选项 - 根据 ADR-001: 插件自治原则，只包含通用参数
    /// </summary>
    private ScanOptions BuildScanOptions()
    {
        return new ScanOptions
        {
            ScanMode = SelectedScanMode,                          // 扫描模式（Quick/Deep/Custom）
            MinFileSize = MinFileSize,                            // 最小文件大小过滤
            MaxFileSize = MaxFileSize,                            // 最大文件大小过滤
            ModifiedAfter = ModifiedAfter,                        // 修改时间过滤
            MaxDepth = MaxDepth,                                  // 目录深度限制
            SelectedModuleIds = GetSelectedPluginIds()            // 选中的插件ID列表
        };
    }
    
    /// <summary>
    /// 获取用户选中的插件ID列表
    /// </summary>
    private List<string> GetSelectedPluginIds()
    {
        return ModuleCategories
            .SelectMany(c => c.Modules)
            .Where(m => m.IsSelected)
            .Select(m => m.PluginId)
            .ToList();
    }

    private void UpdateProgress(ScanProgress p)
    {
        Progress = p.Percentage;
        CurrentStatus = p.Status;
        CurrentPath = p.CurrentPath ?? string.Empty;
        FilesPerSecond = p.FilesPerSecond;
        ElapsedTime = p.ElapsedTime;
    }
}

public enum ScanMode
{
    Quick,      // 快速扫描
    Deep,       // 深度扫描
    Custom      // 自定义
}
```

---

## 📝 View 实现 (XAML)

```xaml
<Page x:Class="CleanTools.UI.Pages.ScanPage"
      xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes">

    <ScrollViewer VerticalScrollBarVisibility="Auto">
        <StackPanel Margin="20">
            
            <!-- 扫描模式 -->
            <materialDesign:Card Margin="0,0,0,20">
                <StackPanel Margin="20">
                    <TextBlock Text="扫描模式"
                              Style="{StaticResource MaterialDesignHeadline6TextBlock}"/>
                    
                    <StackPanel Orientation="Horizontal" Margin="0,10,0,0">
                        <RadioButton Content="快速扫描"
                                    IsChecked="{Binding SelectedMode, Converter={StaticResource EnumToBoolConverter}, ConverterParameter=Quick}"
                                    Margin="0,0,20,0"/>
                        <RadioButton Content="深度扫描"
                                    IsChecked="{Binding SelectedMode, Converter={StaticResource EnumToBoolConverter}, ConverterParameter=Deep}"
                                    Margin="0,0,20,0"/>
                        <RadioButton Content="自定义"
                                    IsChecked="{Binding SelectedMode, Converter={StaticResource EnumToBoolConverter}, ConverterParameter=Custom}"/>
                    </StackPanel>
                </StackPanel>
            </materialDesign:Card>

            <!-- 扫描选项 - 根据 ADR-001: 只包含通用参数 -->
            <materialDesign:Card Margin="0,0,0,20">
                <StackPanel Margin="20">
                    <TextBlock Text="扫描选项"
                              Style="{StaticResource MaterialDesignHeadline6TextBlock}"/>
                    
                    <!-- 扫描模式 -->
                    <StackPanel Margin="0,10,0,0">
                        <TextBlock Text="扫描模式" Margin="0,0,0,5"/>
                        <ComboBox SelectedItem="{Binding SelectedScanMode}">
                            <ComboBoxItem Content="快速扫描" Tag="Quick"/>
                            <ComboBoxItem Content="深度扫描" Tag="Deep"/>
                            <ComboBoxItem Content="自定义扫描" Tag="Custom"/>
                        </ComboBox>
                    </StackPanel>
                    
                    <!-- 文件大小过滤 -->
                    <StackPanel Margin="0,10,0,0">
                        <TextBlock Text="最小文件大小（MB）" Margin="0,0,0,5"/>
                        <Slider Value="{Binding MinFileSizeMB}" Minimum="0" Maximum="100"/>
                        <TextBlock Text="{Binding MinFileSizeMB, StringFormat='{0:N0} MB'}"/>
                    </StackPanel>
                </StackPanel>
            </materialDesign:Card>
            
            <!-- 插件选择 - 选择哪些插件参与扫描 -->
            <materialDesign:Card Margin="0,0,0,20">
                <StackPanel Margin="20">
                    <TextBlock Text="选择插件"
                              Style="{StaticResource MaterialDesignHeadline6TextBlock}"/>
                    
                    <!-- 插件列表 - 按分类显示 -->
                    <ItemsControl ItemsSource="{Binding ModuleCategories}" Margin="0,10,0,0">
                        <ItemsControl.ItemTemplate>
                            <DataTemplate>
                                <Expander Header="{Binding CategoryName}" IsExpanded="True">
                                    <ItemsControl ItemsSource="{Binding Modules}">
                                        <ItemsControl.ItemTemplate>
                                            <DataTemplate>
                                                <CheckBox Content="{Binding PluginName}" 
                                                         IsChecked="{Binding IsSelected}"
                                                         Margin="5"/>
                                            </DataTemplate>
                                        </ItemsControl.ItemTemplate>
                                    </ItemsControl>
                                </Expander>
                            </DataTemplate>
                        </ItemsControl.ItemTemplate>
                    </ItemsControl>
                </StackPanel>
            </materialDesign:Card>

            <!-- 操作按钮 -->
            <StackPanel Orientation="Horizontal" Margin="0,0,0,20">
                <Button Content="开始扫描"
                       Command="{Binding ScanCommand}"
                       Style="{StaticResource MaterialDesignRaisedButton}"
                       Margin="0,0,10,0"/>
                <Button Content="停止"
                       Command="{Binding StopScanCommand}"
                       IsEnabled="{Binding IsScanning}"/>
            </StackPanel>

            <!-- 进度显示 -->
            <materialDesign:Card Visibility="{Binding IsScanning, Converter={StaticResource BoolToVisibility}}">
                <StackPanel Margin="20">
                    <TextBlock Text="扫描进度"/>
                    <ProgressBar Value="{Binding Progress}" Height="4" Margin="0,10"/>
                    <TextBlock Text="{Binding CurrentStatus}"/>
                    <TextBlock Text="{Binding CurrentPath}" Foreground="Gray"/>
                </StackPanel>
            </materialDesign:Card>

            <!-- 结果统计 -->
            <materialDesign:Card Visibility="{Binding ScanResult, Converter={StaticResource NullToVisibility}}">
                <StackPanel Margin="20">
                    <TextBlock Text="扫描结果"/>
                    <TextBlock Text="{Binding TotalItems, StringFormat='已找到: {0} 项'}"/>
                    <TextBlock Text="{Binding TotalSize, Converter={StaticResource SizeConverter}}"/>
                    <Button Content="查看详情" Command="{Binding ViewDetailsCommand}"/>
                </StackPanel>
            </materialDesign:Card>

        </StackPanel>
    </ScrollViewer>
</Page>
```

---

## 🏗️ 架构说明

### 核心理念

**内置功能 + 插件扩展**

```
CleanTools 软件
├── 内置清理功能 (Built-in Cleaners)
│   └── 软件自带的清理模块
│
└── 插件系统 (Plugin System)
    └── 第三方开发者可以开发的扩展
```

---

## 📦 内置清理功能

### 1. 系统清理 (Built-in)

**软件自带的系统清理模块:**

```
系统清理
├── Windows 临时文件
├── 用户临时文件
├── 回收站
├── 缩略图缓存
├── 图标缓存
├── 预读取文件
├── Windows 更新缓存
├── Windows 日志文件
├── Windows 错误报告
├── 传递优化文件
├── 已下载的安装程序
├── 内存转储文件
├── 系统还原点（旧）
├── Windows.old 文件夹
├── 软件分发缓存
└── 组件存储清理 (WinSxS)
```

### 2. 浏览器清理 (Built-in)

**软件自带的浏览器清理模块:**

```
浏览器清理
├── Chrome (缓存、Cookie、历史、下载记录、表单数据)
├── Edge (缓存、Cookie、历史、下载记录)
├── Firefox (缓存、Cookie、历史、下载记录)
├── Brave
├── Opera
└── Internet Explorer 11
```

### 3. 软件清理 (Built-in)

**软件自带的常用软件清理模块:**

```
软件清理
├── 微信 (聊天缓存、图片、视频、文件)
├── QQ (聊天记录缓存、图片、文件)
├── Microsoft Office (临时文件、最近文档)
├── Adobe 系列 (缓存、临时文件)
├── Steam (下载缓存、着色器缓存)
├── Spotify (缓存)
├── Discord (缓存)
└── 自定义目录清理
```

### 4. 开发环境清理 (Built-in)

**软件自带的开发环境清理模块:**

```
开发环境清理
├── 编程语言环境
│   ├── .NET (NuGet、MSBuild、项目输出)
│   ├── Node.js (npm 缓存、node_modules)
│   ├── Python (pip 缓存、虚拟环境、__pycache__)
│   ├── Java (Maven、Gradle 缓存)
│   └── C/C++ (编译缓存、vcpkg、Qt)
├── IDE 环境
│   ├── Visual Studio (组件缓存、扩展)
│   ├── VS Code (缓存、日志、扩展)
│   └── JetBrains IDEs (缓存、索引)
├── 数据库环境
│   ├── SQL Server (日志、备份、tempdb)
│   └── MySQL (二进制日志、慢查询日志)
├── 容器和虚拟化
│   ├── Docker (镜像、容器、卷、缓存)
│   └── WSL (APT 缓存、日志)
└── 环境诊断
    └── 环境变量诊断和修复
```

---

## 🔌 插件系统

### 插件的作用

**第三方开发者可以开发插件来扩展 CleanTools 的功能，包括但不限于：**

#### 1. 增强现有功能
```
示例：微信深度清理插件
- 内置功能：清理基本缓存
- 增强插件：
  ✅ 深度分析聊天记录占用
  ✅ 智能识别重复文件
  ✅ 清理朋友圈图片缓存
  ✅ 清理小程序缓存
  ✅ 提供详细的清理报告
```

#### 2. 支持冷门软件
```
示例：专业软件清理插件
- Autodesk 系列 (AutoCAD, 3ds Max, Maya)
- Blender 缓存清理
- DaVinci Resolve 媒体缓存
- Unity/Unreal Engine 项目缓存
- MATLAB 缓存
- Solidworks 临时文件
```

#### 3. 行业专用清理
```
示例：设计师工具包插件
- Figma 本地缓存
- Sketch 临时文件
- Adobe XD 缓存
- CorelDRAW 临时文件
- Affinity 系列缓存

示例：视频制作工具包插件
- Final Cut Pro 缓存
- Premiere Pro 媒体缓存
- After Effects 磁盘缓存
- DaVinci Resolve 缓存
```

#### 4. 自定义开发环境
```
示例：Go 开发环境插件
- Go 模块缓存 ($GOPATH/pkg/mod)
- Go 构建缓存
- Go 测试缓存

示例：Rust 开发环境插件
- Cargo 缓存 (~/.cargo)
- Rust 编译缓存 (target/)
- rustup 工具链管理

示例：Flutter/Dart 开发环境插件
- Flutter 缓存
- Pub 包缓存
- Android SDK 缓存
```

#### 5. 企业定制插件
```
示例：企业内部工具清理
- 公司内部开发工具的缓存
- 企业专用软件的临时文件
- 定制化的清理规则
- 符合企业安全策略的清理方案
```

#### 6. 特殊场景插件
```
示例：游戏开发环境插件
- Unreal Engine 缓存
- Unity 项目缓存
- Godot 缓存
- GameMaker 临时文件

示例：数据科学环境插件
- Jupyter Notebook 缓存
- Anaconda 包缓存
- R 包缓存
- TensorFlow/PyTorch 模型缓存
```

---

### 插件开发示例

#### 示例 1: 冷门软件清理插件

```csharp
/// <summary>
/// Blender 3D 建模软件清理插件
/// </summary>
[CleanerPlugin(
    Id = "blender-cleaner",
    Name = "Blender 缓存清理",
    Description = "清理 Blender 3D 建模软件的缓存和临时文件",
    Author = "CommunityDev",
    Version = "1.0.0",
    Category = "专业软件")]
public class BlenderCleanerPlugin : BaseCleanerPlugin
{
    public override async Task<ScanResult> ScanAsync(...)
    {
        var items = new List<CleanItem>();
        
        // 清理 Blender 缓存
        var blenderCache = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Blender Foundation", "Blender", "cache");
            
        if (Directory.Exists(blenderCache))
        {
            var size = await CalculateDirectorySizeAsync(blenderCache);
            items.Add(new CleanItem
            {
                Path = blenderCache,
                Size = size,
                Category = "Blender 缓存",
                Description = "Blender 渲染和预览缓存",
                Risk = RiskLevel.Low
            });
        }
        
        // 清理临时渲染文件
        var tempRenders = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Blender", "temp");
            
        // ... 更多清理逻辑
        
        return new ScanResult { Items = items };
    }
}
```

#### 示例 2: 增强版插件

```csharp
/// <summary>
/// 微信深度清理插件 (增强版)
/// </summary>
[CleanerPlugin(
    Id = "wechat-pro-cleaner",
    Name = "微信深度清理 Pro",
    Description = "提供比内置功能更强大的微信清理能力",
    Author = "ProDev",
    Version = "2.0.0",
    Category = "增强插件")]
public class WeChatProCleanerPlugin : BaseCleanerPlugin
{
    public override async Task<ScanResult> ScanAsync(...)
    {
        var items = new List<CleanItem>();
        
        // 1. 基础清理 (与内置功能相同)
        items.AddRange(await ScanBasicCacheAsync());
        
        // 2. 深度分析 (增强功能)
        items.AddRange(await AnalyzeDuplicateFilesAsync());
        items.AddRange(await ScanMomentsCacheAsync());
        items.AddRange(await ScanMiniProgramCacheAsync());
        
        // 3. 智能建议
        var suggestions = await GenerateCleaningSuggestionsAsync();
        
        return new ScanResult 
        { 
            Items = items,
            Suggestions = suggestions,
            DetailedReport = await GenerateDetailedReportAsync(items)
        };
    }
    
    private async Task<List<CleanItem>> AnalyzeDuplicateFilesAsync()
    {
        // 使用 MD5 检测重复文件
        // 这是内置功能没有的高级特性
    }
}
```

#### 示例 3: 自定义开发环境插件

```csharp
/// <summary>
/// Go 开发环境清理插件
/// </summary>
[CleanerPlugin(
    Id = "go-dev-cleaner",
    Name = "Go 开发环境清理",
    Description = "清理 Go 语言开发环境的缓存和构建文件",
    Author = "GoDev",
    Version = "1.0.0",
    Category = "开发环境")]
public class GoDevCleanerPlugin : BaseCleanerPlugin
{
    public override async Task<ScanResult> ScanAsync(...)
    {
        var items = new List<CleanItem>();
        
        // Go 模块缓存
        var goPath = Environment.GetEnvironmentVariable("GOPATH") 
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "go");
        var modCache = Path.Combine(goPath, "pkg", "mod");
        
        // Go 构建缓存
        var buildCache = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "go-build");
        
        // 扫描项目 target 目录
        // ... 更多 Go 特定的清理逻辑
        
        return new ScanResult { Items = items };
    }
}
```

---

### 插件市场 (未来功能)

```
插件市场
├── 官方插件 (CleanTools Team)
│   └── 官方维护的增强插件
│
├── 社区插件 (Community)
│   ├── 热门软件清理
│   ├── 开发环境工具
│   └── 实用工具集
│
├── 专业插件 (Professional)
│   ├── 设计师工具包
│   ├── 视频制作工具包
│   ├── 游戏开发工具包
│   └── 数据科学工具包
│
└── 企业插件 (Enterprise)
    └── 企业定制解决方案
```

### 插件分类标签

```
🏷️ 插件类型标签:
- [增强] - 增强内置功能
- [专业] - 专业软件支持
- [开发] - 开发环境工具
- [企业] - 企业定制
- [社区] - 社区贡献
- [付费] - 付费插件
```

### 插件 ViewModel

```csharp
/// <summary>
/// 插件视图模型 - 用于 UI 绑定
/// </summary>
public class PluginViewModel : ObservableObject
{
    private readonly ICleanerPlugin _plugin;

    public string Id => _plugin.Metadata.Id;
    public string Name => _plugin.Metadata.Name;
    public string Description => _plugin.Metadata.Description;
    public string Category => _plugin.Metadata.Category;
    public string Icon => _plugin.Metadata.Icon;

    [ObservableProperty]
    private bool _isEnabled = true;

    public PluginViewModel(ICleanerPlugin plugin)
    {
        _plugin = plugin;
    }
}

/// <summary>
/// 插件分类视图模型
/// </summary>
public class PluginCategoryViewModel : ObservableObject
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private ObservableCollection<PluginViewModel> _plugins = new();

    public int EnabledCount => Plugins.Count(p => p.IsEnabled);
    public int TotalCount => Plugins.Count;
}
```

### 初始化插件列表

```csharp
public class ScanViewModel
{
    public async Task InitializeAsync()
    {
        // 从 PluginManager 加载所有插件
        var allPlugins = _pluginManager.GetAllPlugins();

        // 按分类分组
        var categories = allPlugins
            .GroupBy(p => p.Metadata.Category)
            .Select(g => new PluginCategoryViewModel
            {
                Name = g.Key,
                Plugins = new ObservableCollection<PluginViewModel>(
                    g.Select(p => new PluginViewModel(p)))
            });

        PluginCategories = new ObservableCollection<PluginCategoryViewModel>(categories);
    }
}
```

### 执行扫描

```csharp
[RelayCommand]
private async Task ScanAsync()
{
    // 1. 获取所有启用的插件
    var enabledPlugins = PluginCategories
        .SelectMany(c => c.Plugins)
        .Where(p => p.IsEnabled)
        .Select(p => p.Plugin);

    // 2. 构建扫描选项
    var options = new ScanOptions
    {
        Mode = SelectedMode
    };

    // 3. 让 ScanService 协调所有插件扫描
    var result = await _scanService.ScanAllPluginsAsync(
        enabledPlugins,
        options,
        progress);

    // 4. 显示结果
    ScanResult = result;
}
```

### XAML 绑定

```xaml
<!-- 按分类显示插件 -->
<ItemsControl ItemsSource="{Binding PluginCategories}">
    <ItemsControl.ItemTemplate>
        <DataTemplate>
            <materialDesign:Card Margin="0,0,0,10">
                <StackPanel Margin="15">
                    <!-- 分类标题 -->
                    <TextBlock>
                        <Run Text="{Binding Name}"/>
                        <Run Text="{Binding EnabledCount, StringFormat='({0}/'}" 
                             Foreground="Gray"/>
                        <Run Text="{Binding TotalCount, StringFormat='{0} 启用)'}" 
                             Foreground="Gray"/>
                    </TextBlock>
                    
                    <!-- 插件列表 -->
                    <ItemsControl ItemsSource="{Binding Plugins}" Margin="10,5,0,0">
                        <ItemsControl.ItemTemplate>
                            <DataTemplate>
                                <CheckBox IsChecked="{Binding IsEnabled}">
                                    <StackPanel Orientation="Horizontal">
                                        <materialDesign:PackIcon Kind="{Binding Icon}" 
                                                                Margin="0,0,5,0"/>
                                        <TextBlock Text="{Binding Name}"/>
                                    </StackPanel>
                                </CheckBox>
                            </DataTemplate>
                        </ItemsControl.ItemTemplate>
                    </ItemsControl>
                </StackPanel>
            </materialDesign:Card>
        </DataTemplate>
    </ItemsControl.ItemTemplate>
</ItemsControl>
```

### 优势

1. **扩展性强** - 添加新软件清理只需添加新插件
2. **职责清晰** - 核心引擎不包含具体清理逻辑
3. **易于维护** - 每个插件独立维护
4. **用户友好** - 用户可以自由选择启用哪些插件
5. **动态加载** - 插件可以动态安装/卸载
6. **自定义规则** - 用户可以添加自己的清理规则

### 相关文档

- [自定义目录清理设计](./CustomDirectoryClean-Design.md) - 用户自定义清理规则的详细设计

---

**最后更新**: 2025-11-26
