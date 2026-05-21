# 插件清理子项架构设计

> **核心理念**：插件是大模块，清理子项是具体配置

**创建时间**：2024-12-04  
**状态**：设计阶段  
**优先级**：P0（架构重构）

---

## 📋 问题分析

### 当前错误架构

```
插件管理页面：
┌──────────────┐
│ Google Chrome│ ← 插件1
│ [启用][配置] │
└──────────────┘
┌──────────────┐
│ Edge         │ ← 插件2
│ [启用][配置] │
└──────────────┘
┌──────────────┐
│ 回收站       │ ← 插件3
│ [启用][配置] │
└──────────────┘
... (9个独立插件)
```

**问题**：
- ❌ 每个小清理项都是独立插件
- ❌ "配置"按钮没有实际意义（只显示基本信息）
- ❌ 无法灵活控制具体清理什么
- ❌ 扩展性差（新增浏览器要新建插件）

---

## 🎯 正确架构

### 设计理念

**插件 = 大模块（分类）**
- 浏览器清理
- 系统清理
- 深度扫描
- 应用清理

**清理子项 = 具体配置**
- Chrome缓存、Cookie、历史记录
- 回收站、临时文件、日志
- 大文件、重复文件

### UI展示

```
插件管理页面：
┌─────────────────────────┐
│ 浏览器清理              │ ← 插件（大模块）
│ [启用] [配置]           │
└─────────────────────────┘
    ↓ 点击[配置]
    ┌────────────────────────────────┐
    │ 浏览器清理 - 配置              │
    ├────────────────────────────────┤
    │ ☑ Google Chrome                │
    │   ├─ ☑ 缓存文件                │ ← 清理子项
    │   ├─ ☑ Cookie                  │
    │   ├─ ☑ 历史记录                │
    │   └─ ☑ 下载记录                │
    │                                 │
    │ ☑ Microsoft Edge                │
    │   ├─ ☑ 缓存文件                │
    │   ├─ ☑ Cookie                  │
    │   └─ ☑ 历史记录                │
    │                                 │
    │ ☐ Firefox（未安装，灰显）      │
    └────────────────────────────────┘

┌─────────────────────────┐
│ 系统清理                │ ← 另一个插件
│ [启用] [配置]           │
└─────────────────────────┘
    ↓ 点击[配置]
    ┌────────────────────────────────┐
    │ 系统清理 - 配置                │
    ├────────────────────────────────┤
    │ ☑ 回收站                       │
    │ ☑ 预读取文件                   │
    │ ☑ 缩略图缓存                   │
    │ ☑ Windows日志                  │
    │ ☑ Windows临时文件              │
    │   ├─ ☑ 系统临时文件夹          │
    │   └─ ☑ 用户临时文件夹          │
    └────────────────────────────────┘
```

---

## 📐 数据结构设计

### 1. 插件清单（plugin.json）

```json
{
  "id": "com.cleantools.builtin.browser",
  "name": "浏览器清理",
  "version": "1.0.0",
  "author": "CleanTools",
  "description": "清理主流浏览器的缓存、Cookie等数据",
  "category": "浏览器清理",
  "icon": "icon_browser.png",
  
  "assembly": {
    "main": "CleanTools.Plugin.Browser.dll",
    "entryClass": "CleanTools.Plugin.Browser.BrowserCleanerPlugin"
  },
  
  "cleanItems": [
    {
      "id": "chrome",
      "name": "Google Chrome",
      "description": "清理Chrome浏览器数据",
      "icon": "icon_chrome.png",
      "enabled": true,
      "subItems": [
        {
          "id": "chrome_cache",
          "name": "缓存文件",
          "description": "浏览器缓存的网页资源",
          "enabled": true,
          "paths": [
            "%LocalAppData%\\Google\\Chrome\\User Data\\Default\\Cache",
            "%LocalAppData%\\Google\\Chrome\\User Data\\Default\\Code Cache"
          ],
          "estimatedSize": "500MB"
        },
        {
          "id": "chrome_cookies",
          "name": "Cookie",
          "description": "网站Cookie数据",
          "enabled": true,
          "paths": [
            "%LocalAppData%\\Google\\Chrome\\User Data\\Default\\Cookies"
          ]
        },
        {
          "id": "chrome_history",
          "name": "历史记录",
          "description": "浏览历史记录",
          "enabled": false,
          "paths": [
            "%LocalAppData%\\Google\\Chrome\\User Data\\Default\\History"
          ]
        }
      ]
    },
    {
      "id": "edge",
      "name": "Microsoft Edge",
      "enabled": true,
      "subItems": [
        {
          "id": "edge_cache",
          "name": "缓存文件",
          "enabled": true,
          "paths": [
            "%LocalAppData%\\Microsoft\\Edge\\User Data\\Default\\Cache"
          ]
        }
      ]
    },
    {
      "id": "firefox",
      "name": "Firefox",
      "enabled": false,
      "requiresDetection": true,
      "subItems": []
    }
  ]
}
```

### 2. 数据库结构

#### 2.1 PluginConfigs 表（现有）

```sql
-- 插件级别配置（大模块）
CREATE TABLE PluginConfigs (
    PluginId TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    ConfigJson TEXT,  -- 插件自定义配置
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL
);
```

#### 2.2 PluginCleanItems 表（新增）

```sql
-- 清理子项配置（细粒度控制）
CREATE TABLE PluginCleanItems (
    PluginId TEXT NOT NULL,           -- 所属插件ID
    ItemId TEXT NOT NULL,              -- 清理项ID（如chrome）
    ItemName TEXT NOT NULL,            -- 清理项名称
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    
    SubItemId TEXT,                    -- 子项ID（如chrome_cache）
    SubItemName TEXT,                  -- 子项名称
    SubItemEnabled INTEGER DEFAULT 1,  -- 子项启用状态
    
    Paths TEXT,                        -- JSON数组：清理路径
    EstimatedSize TEXT,                -- 预估大小
    LastScanTime TEXT,                 -- 上次扫描时间
    ActualSize INTEGER,                -- 实际扫描大小（字节）
    
    PRIMARY KEY (PluginId, ItemId, SubItemId),
    FOREIGN KEY (PluginId) REFERENCES PluginConfigs(PluginId)
);

-- 索引
CREATE INDEX idx_plugin_items ON PluginCleanItems(PluginId);
CREATE INDEX idx_item_enabled ON PluginCleanItems(IsEnabled);
```

示例数据：

```sql
-- 浏览器清理插件
INSERT INTO PluginCleanItems VALUES 
('com.cleantools.builtin.browser', 'chrome', 'Google Chrome', 1,
 'chrome_cache', '缓存文件', 1, 
 '["C:\\Users\\...\\Cache"]', '500MB', NULL, NULL);

INSERT INTO PluginCleanItems VALUES 
('com.cleantools.builtin.browser', 'chrome', 'Google Chrome', 1,
 'chrome_cookies', 'Cookie', 1,
 '["C:\\Users\\...\\Cookies"]', '10MB', NULL, NULL);

-- 系统清理插件
INSERT INTO PluginCleanItems VALUES 
('com.cleantools.builtin.system', 'recyclebin', '回收站', 1,
 NULL, NULL, NULL,
 '["C:\\$Recycle.Bin"]', NULL, NULL, NULL);
```

---

## 🏗️ 插件分类体系

### 插件类型定义

根据功能特点和配置方式，将插件分为三大类型：

#### 类型1：目录清理型（Directory Cleaner）

**特点**：
- 有明确的子模块/子项
- 用户需要选择清理哪些子项
- 配置 = 勾选子项树

**典型示例**：
```
浏览器清理
├─ Chrome (子项)
│  ├─ 缓存文件
│  ├─ Cookie
│  └─ 历史记录
└─ Edge (子项)
   ├─ 缓存文件
   └─ Cookie

应用清理
├─ 钉钉
├─ QQ
└─ 微信
```

**接口实现**：
```csharp
public class BrowserCleanerPlugin : ICleanerPlugin {
    public List<CleanItemDefinition> GetCleanItems() {
        return new List<CleanItemDefinition> {
            new CleanItemDefinition {
                Id = "chrome",
                Name = "Google Chrome",
                SubItems = [
                    new CleanSubItem { Id = "cache", Name = "缓存文件" },
                    new CleanSubItem { Id = "cookies", Name = "Cookie" }
                ]
            }
        };
    }
}
```

#### 类型2：单一任务型（Single Task）

**特点**：
- 单一明确的清理目标
- 无子项，但可能有参数配置
- 配置 = 调整参数

**典型示例**：
```
回收站清理 - 无参数，直接清理
临时文件清理 - 无参数
大文件查找 - 参数：最小文件大小、文件类型
重复文件检测 - 参数：扫描目录、最小大小
```

**接口实现**：
```csharp
public class LargeFilesPlugin : ICleanerPlugin {
    public List<CleanItemDefinition> GetCleanItems() {
        return new List<CleanItemDefinition>(); // 空列表
    }
    
    public PluginParameters GetParameters() {
        return new PluginParameters {
            Parameters = [
                new ParameterDefinition {
                    Id = "min_size",
                    Name = "最小文件大小",
                    Type = ParameterType.Slider,
                    DefaultValue = 100, // MB
                    MinValue = 10,
                    MaxValue = 10240
                }
            ]
        };
    }
}
```

#### 类型3：自定义型（Custom UI）

**特点**：
- 需要特殊的配置界面
- 完全自定义UI
- 第三方插件常用

**典型示例**：
```
自定义扫描 - 自定义目录选择界面
智能清理 - 复杂的规则配置界面
```

**接口实现**：
```csharp
public class CustomScanPlugin : ICleanerPlugin {
    public object? GetConfigurationUI() {
        return new CustomScanConfigView(); // WPF UserControl
    }
}
```

### 插件类型识别逻辑

```csharp
public enum PluginType {
    DirectoryCleaner,   // 目录清理型
    SingleTask,         // 单一任务型
    CustomUI,           // 自定义UI型
    Simple              // 简单型（无配置）
}

public static PluginType DeterminePluginType(ICleanerPlugin plugin) {
    // 优先级1: 自定义UI
    if (plugin.GetConfigurationUI() != null)
        return PluginType.CustomUI;
    
    // 优先级2: 有子项的目录清理型
    if (plugin.GetCleanItems().Any())
        return PluginType.DirectoryCleaner;
    
    // 优先级3: 有参数的单一任务型
    if (plugin.GetParameters() != null)
        return PluginType.SingleTask;
    
    // 默认: 简单型
    return PluginType.Simple;
}
```

---

## 🎨 UI设计方案

### 1. 插件管理页面UI

#### 插件卡片设计

```xaml
<!-- 目录清理型插件卡片 -->
<Border Style="{StaticResource PluginCardStyle}">
    <Grid>
        <!-- 顶部：图标和名称 -->
        <StackPanel Orientation="Horizontal">
            <Path Data="{StaticResource BrowserIcon}" Fill="#FF6F00"/>
            <TextBlock Text="浏览器清理" FontSize="16" FontWeight="Bold"/>
        </StackPanel>
        
        <!-- 中部：描述和子项提示 -->
        <TextBlock Text="清理Chrome、Edge等浏览器数据" Foreground="Gray"/>
        <TextBlock Text="📂 包含: Chrome, Edge, Firefox" FontSize="12"/>
        
        <!-- 底部：操作按钮 -->
        <StackPanel Orientation="Horizontal">
            <ToggleButton Content="启用" IsChecked="{Binding IsEnabled}"/>
            <Button Content="配置子项" Command="{Binding ConfigureCommand}"/>
        </StackPanel>
    </Grid>
</Border>

<!-- 单一任务型插件卡片 -->
<Border Style="{StaticResource PluginCardStyle}">
    <Grid>
        <StackPanel Orientation="Horizontal">
            <Path Data="{StaticResource SearchIcon}" Fill="#4CAF50"/>
            <TextBlock Text="大文件查找" FontSize="16" FontWeight="Bold"/>
        </StackPanel>
        
        <TextBlock Text="查找并清理大型文件" Foreground="Gray"/>
        <TextBlock Text="⚙️ 最小大小: 100MB" FontSize="12"/>
        
        <StackPanel Orientation="Horizontal">
            <ToggleButton Content="启用" IsChecked="{Binding IsEnabled}"/>
            <Button Content="设置参数" Command="{Binding ConfigureCommand}"/>
        </StackPanel>
    </Grid>
</Border>
```

### 2. 扫描页面UI（关键变化）

#### 方案：折叠式树形结构

```xaml
<ScrollViewer>
    <ItemsControl ItemsSource="{Binding PluginGroups}">
        <ItemsControl.ItemTemplate>
            <DataTemplate>
                <!-- 目录清理型：可展开的树形结构 -->
                <Expander Header="{Binding PluginName}" IsExpanded="True"
                          Visibility="{Binding IsDirectoryCleaner, Converter=...}">
                    <TreeView ItemsSource="{Binding CleanItems}">
                        <!-- Level 1: 清理项 (Chrome, Edge) -->
                        <TreeView.ItemTemplate>
                            <HierarchicalDataTemplate ItemsSource="{Binding SubItems}">
                                <CheckBox Content="{Binding Name}" 
                                         IsChecked="{Binding IsEnabled}"/>
                                <!-- Level 2: 子项 (缓存, Cookie) -->
                                <HierarchicalDataTemplate.ItemTemplate>
                                    <DataTemplate>
                                        <CheckBox Content="{Binding Name}"
                                                 IsChecked="{Binding IsEnabled}"
                                                 Margin="20,0,0,0"/>
                                    </DataTemplate>
                                </HierarchicalDataTemplate.ItemTemplate>
                            </HierarchicalDataTemplate>
                        </TreeView.ItemTemplate>
                    </TreeView>
                </Expander>
                
                <!-- 单一任务型：简单checkbox + 参数显示 -->
                <StackPanel Orientation="Horizontal"
                           Visibility="{Binding IsSingleTask, Converter=...}">
                    <CheckBox Content="{Binding PluginName}" 
                             IsChecked="{Binding IsEnabled}"/>
                    <TextBlock Text="{Binding ParameterSummary}" 
                              Foreground="Gray" Margin="10,0,0,0"/>
                    <Button Content="⚙️" Command="{Binding QuickConfigCommand}"
                           ToolTip="快速配置参数"/>
                </StackPanel>
            </DataTemplate>
        </ItemsControl.ItemTemplate>
    </ItemsControl>
</ScrollViewer>
```

### 3. 配置对话框UI

#### 目录清理型配置对话框

```xaml
<Window x:Class="TreeConfigDialog" Width="600" Height="500">
    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
            <RowDefinition Height="Auto"/>
        </Grid.RowDefinitions>
        
        <!-- 顶部：搜索和操作 -->
        <StackPanel Grid.Row="0" Margin="10">
            <TextBox Watermark="搜索子项..." 
                    Text="{Binding SearchText, UpdateSourceTrigger=PropertyChanged}"/>
            <StackPanel Orientation="Horizontal" Margin="0,10,0,0">
                <Button Content="全选" Command="{Binding SelectAllCommand}"/>
                <Button Content="全不选" Command="{Binding UnselectAllCommand}"/>
                <Button Content="恢复默认" Command="{Binding ResetDefaultCommand}"/>
            </StackPanel>
        </StackPanel>
        
        <!-- 中部：树形配置 -->
        <TreeView Grid.Row="1" ItemsSource="{Binding CleanItems}" Margin="10">
            <TreeView.ItemTemplate>
                <HierarchicalDataTemplate ItemsSource="{Binding SubItems}">
                    <StackPanel Orientation="Horizontal">
                        <CheckBox IsChecked="{Binding IsEnabled}"/>
                        <Image Source="{Binding Icon}" Width="16" Height="16"/>
                        <TextBlock Text="{Binding Name}" FontWeight="Bold"/>
                        <TextBlock Text="{Binding EstimatedSize}" 
                                  Foreground="Gray" Margin="5,0,0,0"/>
                    </StackPanel>
                    
                    <!-- 子项模板 -->
                    <HierarchicalDataTemplate.ItemTemplate>
                        <DataTemplate>
                            <StackPanel Orientation="Horizontal" Margin="20,0,0,0">
                                <CheckBox IsChecked="{Binding IsEnabled}"/>
                                <TextBlock Text="{Binding Name}"/>
                                <TextBlock Text="{Binding EstimatedSize}" 
                                          Foreground="Gray" Margin="5,0,0,0"/>
                            </StackPanel>
                        </DataTemplate>
                    </HierarchicalDataTemplate.ItemTemplate>
                </HierarchicalDataTemplate>
            </TreeView.ItemTemplate>
        </TreeView>
        
        <!-- 底部：按钮 -->
        <StackPanel Grid.Row="2" Orientation="Horizontal" 
                   HorizontalAlignment="Right" Margin="10">
            <Button Content="保存" Command="{Binding SaveCommand}" Width="80"/>
            <Button Content="取消" Command="{Binding CancelCommand}" Width="80"/>
        </StackPanel>
    </Grid>
</Window>
```

#### 单一任务型参数配置对话框

```xaml
<Window x:Class="ParameterConfigDialog" Width="500" Height="400">
    <Grid Margin="20">
        <ScrollViewer>
            <ItemsControl ItemsSource="{Binding Parameters}">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <StackPanel Margin="0,0,0,20">
                            <TextBlock Text="{Binding Name}" 
                                      FontWeight="Bold" FontSize="14"/>
                            <TextBlock Text="{Binding Description}" 
                                      Foreground="Gray" Margin="0,5,0,10"/>
                            
                            <!-- 根据参数类型显示不同控件 -->
                            
                            <!-- Slider类型 -->
                            <StackPanel Visibility="{Binding IsSlider, Converter=...}">
                                <Slider Value="{Binding Value}" 
                                       Minimum="{Binding MinValue}" 
                                       Maximum="{Binding MaxValue}"/>
                                <TextBlock Text="{Binding ValueDisplay}" 
                                          HorizontalAlignment="Center"/>
                            </StackPanel>
                            
                            <!-- CheckBox类型 -->
                            <CheckBox Content="{Binding Name}" 
                                     IsChecked="{Binding Value}"
                                     Visibility="{Binding IsCheckBox, Converter=...}"/>
                            
                            <!-- TextBox类型 -->
                            <TextBox Text="{Binding Value}" 
                                    Visibility="{Binding IsTextBox, Converter=...}"/>
                            
                            <!-- Dropdown类型 -->
                            <ComboBox ItemsSource="{Binding Options}" 
                                     SelectedItem="{Binding Value}"
                                     Visibility="{Binding IsDropdown, Converter=...}"/>
                        </StackPanel>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
        </ScrollViewer>
        
        <StackPanel Orientation="Horizontal" 
                   HorizontalAlignment="Right" VerticalAlignment="Bottom">
            <Button Content="保存" Width="80"/>
            <Button Content="取消" Width="80"/>
        </StackPanel>
    </Grid>
</Window>
```

### UI适配逻辑

```csharp
// CleanTools.UI/Services/PluginUIService.cs
public class PluginUIService {
    public void ShowPluginConfig(ICleanerPlugin plugin) {
        var type = DeterminePluginType(plugin);
        
        switch (type) {
            case PluginType.DirectoryCleaner:
                var cleanItems = plugin.GetCleanItems();
                var treeDialog = new TreeConfigDialog(cleanItems);
                treeDialog.ShowDialog();
                break;
                
            case PluginType.SingleTask:
                var parameters = plugin.GetParameters();
                var paramDialog = new ParameterConfigDialog(parameters);
                paramDialog.ShowDialog();
                break;
                
            case PluginType.CustomUI:
                var customUI = plugin.GetConfigurationUI();
                var customDialog = new CustomConfigDialog(customUI);
                customDialog.ShowDialog();
                break;
                
            case PluginType.Simple:
                var infoDialog = new PluginInfoDialog(plugin.Info);
                infoDialog.ShowDialog();
                break;
        }
    }
}
```

---

## 🔌 插件接口设计

### 1. SDK接口扩展

```csharp
// CleanTools.SDK/Models/CleanItemDefinition.cs
public class CleanItemDefinition
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Icon { get; set; }
    public bool Enabled { get; set; }
    public bool RequiresDetection { get; set; }  // 是否需要检测（如Firefox）
    
    public List<CleanSubItem> SubItems { get; set; } = new();
}

public class CleanSubItem
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public bool Enabled { get; set; }
    public List<string> Paths { get; set; } = new();
    public string EstimatedSize { get; set; }
}
```

### 2. 插件接口更新

```csharp
// CleanTools.SDK/Abstractions/ICleanerPlugin.cs
public interface ICleanerPlugin
{
    // 基本信息
    PluginInfo Info { get; }
    
    // 清理项定义（从plugin.json加载）
    List<CleanItemDefinition> GetCleanItems();
    
    // 检测可用项（如检测浏览器是否安装）
    Task<List<string>> DetectAvailableItemsAsync();
    
    // 扫描（根据启用的子项扫描）
    Task<ScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress> progress,
        CancellationToken cancellationToken);
    
    // 清理（根据用户选择清理）
    Task<CleanResult> CleanAsync(
        List<CleanItem> items,
        IProgress<CleanProgress> progress,
        CancellationToken cancellationToken);
}
```

### 3. 配置服务接口

```csharp
// CleanTools.Core/Services/Config/IPluginConfigService.cs
public interface IPluginConfigService
{
    // 插件级别
    Task<bool> GetPluginEnabledAsync(string pluginId);
    Task SetPluginEnabledAsync(string pluginId, bool enabled);
    
    // 清理项级别（新增）
    Task<List<CleanItemDefinition>> GetPluginCleanItemsAsync(string pluginId);
    Task SetCleanItemEnabledAsync(string pluginId, string itemId, bool enabled);
    Task SetCleanSubItemEnabledAsync(string pluginId, string itemId, string subItemId, bool enabled);
    
    // 批量更新
    Task SaveCleanItemsConfigAsync(string pluginId, List<CleanItemDefinition> items);
}
```

---

## 🎨 UI设计

### 1. 插件管理页面

**PluginsPage.xaml** - 显示插件列表（大模块）

```xaml
<ItemsControl ItemsSource="{Binding Plugins}">
    <ItemsControl.ItemTemplate>
        <DataTemplate>
            <!-- 插件卡片 -->
            <controls:PluginCard>
                <TextBlock Text="{Binding Name}" />  <!-- 浏览器清理 -->
                <Button Content="启用" Command="{Binding ToggleCommand}" />
                <Button Content="配置" Command="{Binding ConfigureCommand}" />
            </controls:PluginCard>
        </DataTemplate>
    </ItemsControl.ItemTemplate>
</ItemsControl>
```

### 2. 插件配置对话框

**PluginConfigDialog.xaml** - 显示清理子项树形结构

```xaml
<Window>
    <TreeView ItemsSource="{Binding CleanItems}">
        <!-- 一级：清理项（Chrome, Edge） -->
        <TreeView.ItemTemplate>
            <HierarchicalDataTemplate ItemsSource="{Binding SubItems}">
                <StackPanel Orientation="Horizontal">
                    <CheckBox IsChecked="{Binding IsEnabled}" />
                    <Image Source="{Binding Icon}" />
                    <TextBlock Text="{Binding Name}" />  <!-- Google Chrome -->
                </StackPanel>
                
                <!-- 二级：子项（缓存、Cookie） -->
                <HierarchicalDataTemplate.ItemTemplate>
                    <DataTemplate>
                        <StackPanel Orientation="Horizontal" Margin="20,0,0,0">
                            <CheckBox IsChecked="{Binding IsEnabled}" />
                            <TextBlock Text="{Binding Name}" />  <!-- 缓存文件 -->
                            <TextBlock Text="{Binding EstimatedSize}" Foreground="Gray" />
                        </StackPanel>
                    </DataTemplate>
                </HierarchicalDataTemplate.ItemTemplate>
            </HierarchicalDataTemplate>
        </TreeView.ItemTemplate>
    </TreeView>
    
    <StackPanel Orientation="Horizontal" HorizontalAlignment="Right">
        <Button Content="保存" Command="{Binding SaveCommand}" />
        <Button Content="取消" />
    </StackPanel>
</Window>
```

### 3. ViewModel

```csharp
// CleanTools.UI/ViewModels/PluginConfigViewModel.cs
public class PluginConfigViewModel : ObservableObject
{
    private readonly IPluginConfigService _configService;
    private readonly string _pluginId;
    
    [ObservableProperty]
    private ObservableCollection<CleanItemViewModel> _cleanItems = new();
    
    public async Task LoadAsync(string pluginId)
    {
        var items = await _configService.GetPluginCleanItemsAsync(pluginId);
        
        CleanItems.Clear();
        foreach (var item in items)
        {
            CleanItems.Add(new CleanItemViewModel(item));
        }
    }
    
    [RelayCommand]
    private async Task SaveAsync()
    {
        var items = CleanItems.Select(vm => vm.ToModel()).ToList();
        await _configService.SaveCleanItemsConfigAsync(_pluginId, items);
    }
}

public class CleanItemViewModel : ObservableObject
{
    [ObservableProperty]
    private string _id;
    
    [ObservableProperty]
    private string _name;
    
    [ObservableProperty]
    private bool _isEnabled;
    
    [ObservableProperty]
    private ObservableCollection<CleanSubItemViewModel> _subItems = new();
}
```

---

## 🔄 扫描流程

### 插件扫描逻辑

```csharp
// CleanTools.Plugin.Browser/BrowserCleanerPlugin.cs
public class BrowserCleanerPlugin : ICleanerPlugin
{
    private List<CleanItemDefinition> _cleanItems;
    
    public async Task<ScanResult> ScanAsync(...)
    {
        var result = new ScanResult();
        
        // 从数据库读取用户配置的启用状态
        var config = await _configService.GetPluginCleanItemsAsync(Info.Id);
        
        // 只扫描启用的项
        foreach (var item in config.Where(i => i.Enabled))
        {
            if (item.Id == "chrome" && IsChromeInstalled())
            {
                // 扫描Chrome的启用子项
                foreach (var subItem in item.SubItems.Where(s => s.Enabled))
                {
                    if (subItem.Id == "chrome_cache")
                    {
                        await ScanChromeCacheAsync(result, subItem.Paths);
                    }
                    else if (subItem.Id == "chrome_cookies")
                    {
                        await ScanChromeCookiesAsync(result, subItem.Paths);
                    }
                }
            }
            else if (item.Id == "edge" && IsEdgeInstalled())
            {
                // 扫描Edge...
            }
        }
        
        return result;
    }
}
```

---

## 📊 实施步骤

### 阶段1：数据库和SDK（1天）

- [ ] 创建 `PluginCleanItems` 表
- [ ] 扩展 `IPluginConfigService` 接口
- [ ] 实现配置服务
- [ ] 更新 `plugin.json` 格式
- [ ] 定义 `CleanItemDefinition` 模型

### 阶段2：重构浏览器清理插件（1天）

- [ ] 重构 `BrowserCleanerPlugin`
  - 合并 Chrome + Edge 插件
  - 实现 `GetCleanItems()`
  - 更新扫描逻辑
- [ ] 创建新的 `plugin.json`
- [ ] 测试扫描功能

### 阶段3：配置UI（1天）

- [ ] 创建 `PluginConfigDialog.xaml`
- [ ] 实现 `PluginConfigViewModel`
- [ ] 树形结构展示
- [ ] 保存配置功能
- [ ] 测试UI交互

### 阶段4：重构其他插件（1天）

- [ ] 重构系统清理插件
  - 合并回收站、临时文件等
- [ ] 重构深度扫描插件
- [ ] 更新所有 `plugin.json`

### 阶段5：迁移数据（0.5天）

- [ ] 从 `PluginStates` 迁移到 `PluginCleanItems`
- [ ] 数据验证
- [ ] 清理旧数据

### 阶段6：测试和优化（0.5天）

- [ ] 完整扫描测试
- [ ] 配置保存测试
- [ ] 性能优化
- [ ] 文档更新

---

## ✅ 验收标准

### 功能验收

1. **插件管理页面**
   - 显示4个大模块插件（浏览器、系统、深度、应用）
   - 启用/禁用按钮正常工作
   - 配置按钮打开对话框

2. **配置对话框**
   - 树形结构显示清理项和子项
   - 勾选框状态正确保存
   - 灰显未安装的项（如Firefox）

3. **扫描功能**
   - 只扫描启用的子项
   - 扫描结果正确
   - 性能无降级

4. **数据持久化**
   - 配置保存到数据库
   - 重启后配置保持
   - 数据迁移无丢失

---

## 🎯 预期效果

### 插件数量变化

**重构前**：9个独立插件
- Chrome、Edge、Firefox、回收站、临时文件、预读取、缩略图、日志、大文件

**重构后**：4个大模块插件
- 浏览器清理（包含Chrome、Edge、Firefox子项）
- 系统清理（包含回收站、临时文件等子项）
- 深度扫描（包含大文件、重复文件子项）
- 应用清理（包含钉钉、QQ、微信子项）

### 用户体验提升

1. **更清晰的层次结构**
   - 大模块一目了然
   - 细粒度控制灵活

2. **更好的配置体验**
   - 一次配置多个子项
   - 直观的树形结构

3. **更强的扩展性**
   - 新增浏览器只需添加子项
   - 无需创建新插件

---

**设计完成日期**：2024-12-04  
**计划开始日期**：立即  
**预计完成日期**：2024-12-08（4天）
