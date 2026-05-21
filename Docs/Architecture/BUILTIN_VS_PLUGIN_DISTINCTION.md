# 内置功能 vs 插件功能区分机制

## 设计原则

**核心思想**: 统一接口，不同来源，差异化管理

## 1. 架构层面区分

### 1.1 继承体系

```
ICleanerModule (通用接口)
    ├── BaseCleanerModule (内置模块基类)
    │   ├── WindowsTempCleaner (内置)
    │   ├── ChromeCleaner (内置)
    │   └── CustomDirectoryCleaner (内置)
    │
    └── ICleanerPlugin (插件接口)
        ├── extends ICleanerModule
        └── 额外的插件生命周期方法
            └── ThirdPartyCleaner (外部插件)
```

### 1.2 接口定义对比

```csharp
// 内置模块接口（简化）
public interface ICleanerModule
{
    string Id { get; }
    string Name { get; }
    Task<ScanResult> ScanAsync(...);
    Task<CleanResult> CleanAsync(...);
}

// 插件接口（扩展）
public interface ICleanerPlugin : ICleanerModule
{
    // 额外的插件特有方法
    PluginMetadata Metadata { get; }
    Task InitializeAsync(IPluginContext context);
    Task OnEnabledAsync();
    Task OnDisabledAsync();
    Task ShutdownAsync();
}
```

## 2. 加载和注册方式

### 2.1 内置模块

```csharp
// ServiceCollectionExtensions.cs
public static IServiceCollection AddBuiltInCleaners(this IServiceCollection services)
{
    // 内置模块直接注册到 DI 容器
    services.AddTransient<ICleanerModule, WindowsTempCleaner>();
    services.AddTransient<ICleanerModule, ChromeCleaner>();
    services.AddSingleton<CustomDirectoryCleaner>();
    services.AddTransient<ICleanerModule>(sp => 
        sp.GetRequiredService<CustomDirectoryCleaner>());
    
    return services;
}

// 特点：
// - 编译时绑定
// - 随应用启动加载
// - 不可卸载
// - 直接访问所有内部服务
```

### 2.2 插件模块

```csharp
// PluginManager.cs
public class PluginManager
{
    private readonly Dictionary<string, LoadedPlugin> _plugins = new();
    
    public async Task<bool> LoadPluginAsync(string pluginPath)
    {
        // 运行时动态加载
        var loadContext = new PluginLoadContext(pluginPath);
        var assembly = loadContext.LoadFromAssemblyPath(dllPath);
        
        // 创建插件实例
        var plugin = CreatePluginInstance(assembly);
        
        // 提供隔离的上下文
        var context = new PluginContext(plugin.Id, _serviceProvider);
        await plugin.InitializeAsync(context);
        
        _plugins.Add(plugin.Id, new LoadedPlugin 
        { 
            Plugin = plugin, 
            LoadContext = loadContext 
        });
        
        return true;
    }
}

// 特点：
// - 运行时加载
// - 可选加载/延迟加载
// - 可卸载
// - 通过 API 访问服务（受权限控制）
```

## 3. 元数据标识

### 3.1 模块来源标识

```csharp
// CleanTools.SDK/Models/ModuleSource.cs
public enum ModuleSource
{
    BuiltIn,        // 内置核心模块（极简功能）
    Official,       // 官方插件（作者开发，完全信任）
    Community       // 社区插件（第三方开发，用户自担风险）
}

// CleanTools.SDK/Models/ModuleMetadata.cs
public class ModuleMetadata
{
    public string Id { get; set; }
    public string Name { get; set; }
    public ModuleSource Source { get; set; }
    public string? PluginPath { get; set; }  // 插件才有
    public bool CanDisable { get; set; }     // 内置=false, 插件=true
    public bool CanUninstall { get; set; }   // 内置=false, 插件=true
}
```

### 3.2 运行时识别

```csharp
public class CleanerModuleInfo
{
    public ICleanerModule Module { get; set; }
    public ModuleSource Source { get; set; }
    
    public bool IsBuiltIn => Source == ModuleSource.BuiltIn;
    public bool IsPlugin => Source != ModuleSource.BuiltIn;
    public bool IsExternal => Module is ICleanerPlugin;
}
```

## 4. PluginManager 统一管理

### 4.1 统一模块列表

```csharp
public class PluginManager
{
    // 所有模块的统一视图
    private readonly List<CleanerModuleInfo> _allModules = new();
    
    public void RegisterBuiltInModule(ICleanerModule module)
    {
        _allModules.Add(new CleanerModuleInfo
        {
            Module = module,
            Source = ModuleSource.BuiltIn,
            CanDisable = false,
            CanUninstall = false
        });
    }
    
    public async Task<bool> LoadPluginAsync(string pluginPath)
    {
        var plugin = await LoadPluginFromPathAsync(pluginPath);
        
        _allModules.Add(new CleanerModuleInfo
        {
            Module = plugin,
            Source = ModuleSource.Plugin,
            CanDisable = true,
            CanUninstall = true,
            PluginPath = pluginPath
        });
        
        return true;
    }
    
    // 查询接口
    public IEnumerable<CleanerModuleInfo> GetAllModules() => _allModules;
    public IEnumerable<CleanerModuleInfo> GetBuiltInModules() 
        => _allModules.Where(m => m.IsBuiltIn);
    public IEnumerable<CleanerModuleInfo> GetPlugins() 
        => _allModules.Where(m => m.IsPlugin);
}
```

### 4.2 初始化流程

```csharp
// App.xaml.cs
private async Task InitializeModulesAsync()
{
    var pluginManager = _serviceProvider.GetRequiredService<PluginManager>();
    
    // 1. 注册所有内置模块
    var builtInModules = _serviceProvider.GetServices<ICleanerModule>();
    foreach (var module in builtInModules)
    {
        pluginManager.RegisterBuiltInModule(module);
    }
    
    // 2. 扫描并加载外部插件
    var pluginDir = Path.Combine(AppContext.BaseDirectory, "plugins");
    if (Directory.Exists(pluginDir))
    {
        var pluginPaths = Directory.GetDirectories(pluginDir);
        foreach (var path in pluginPaths)
        {
            await pluginManager.LoadPluginAsync(path);
        }
    }
}
```

## 5. UI 层面区分

### 5.1 显示标识

```xaml
<!-- 模块列表显示 -->
<ItemsControl ItemsSource="{Binding AllModules}">
    <ItemsControl.ItemTemplate>
        <DataTemplate>
            <Border>
                <StackPanel Orientation="Horizontal">
                    <!-- 模块名称 -->
                    <TextBlock Text="{Binding Name}" />
                    
                    <!-- 来源标记 -->
                    <Border Background="{Binding SourceColor}" 
                            CornerRadius="3" 
                            Padding="4,2"
                            Margin="8,0,0,0">
                        <TextBlock Text="{Binding SourceLabel}" 
                                   FontSize="10" 
                                   Foreground="White"/>
                    </Border>
                    
                    <!-- 插件图标 -->
                    <PackIcon Kind="{Binding SourceIcon}" 
                              Visibility="{Binding IsPlugin, Converter={StaticResource BoolToVisibilityConverter}}"
                              Margin="8,0,0,0"/>
                </StackPanel>
            </Border>
        </DataTemplate>
    </ItemsControl.ItemTemplate>
</ItemsControl>
```

### 5.2 ViewModel 适配

```csharp
public class CleanerModuleViewModel
{
    private readonly CleanerModuleInfo _info;
    
    public string Name => _info.Module.Name;
    public bool IsBuiltIn => _info.IsBuiltIn;
    public bool IsPlugin => _info.IsPlugin;
    
    // UI 显示属性
    public string SourceLabel => _info.Source switch
    {
        ModuleSource.BuiltIn => "内置",
        ModuleSource.Official => "官方",
        ModuleSource.Community => "社区",
        _ => "未知"
    };
    
    public string SourceColor => _info.Source switch
    {
        ModuleSource.BuiltIn => "#2196F3",   // 蓝色 - 系统核心
        ModuleSource.Official => "#4CAF50",  // 绿色 - 作者开发
        ModuleSource.Community => "#FF9800", // 橙色 - 社区贡献
        _ => "#9E9E9E"
    };
    
    public string SourceIcon => _info.IsBuiltIn ? "CheckCircle" : "Puzzle";
    
    // 操作权限
    public bool CanDisable => _info.CanDisable;
    public bool CanUninstall => _info.CanUninstall;
}
```

## 6. 功能权限区分

### 6.1 新权限模型（开放架构）

**核心原则**: 信任用户选择，明确标识来源

| 功能 | 内置模块 | 官方插件 | 社区插件 |
|------|---------|---------|---------|
| 文件操作 | ✅ 完全访问 | ✅ 完全访问 | ✅ 完全访问 |
| 注册表访问 | ✅ 允许 | ✅ 允许 | ✅ 允许 |
| 网络访问 | ✅ 允许 | ✅ 允许 | ✅ 允许 |
| 数据库访问 | ✅ 直接访问 | ✅ 通过API | ✅ 通过API |
| 系统信息 | ✅ 允许 | ✅ 允许 | ✅ 允许 |
| 启用/禁用 | ❌ 不可禁用 | ✅ 可禁用 | ✅ 可禁用 |
| 卸载 | ❌ 不可卸载 | ✅ 可卸载 | ✅ 可卸载 |
| 更新 | 随应用更新 | 独立更新 | 独立更新 |
| 信任级别 | 系统核心 | 作者开发 | 用户自担风险 |

**权限声明**: 
- 所有插件在 `plugin.json` 中声明需要的权限
- 安装时向用户明确展示权限列表
- 用户确认后授予全部权限
- 社区插件安装时额外显示风险提示

### 6.2 服务访问方式（开放模式）

```csharp
// 内置模块 - 直接依赖注入（极简核心功能）
public class WindowsTempCleaner : BaseCleanerModule
{
    private readonly IFileTypeService _fileTypeService;
    private readonly IWhitelistService _whitelistService;
    private readonly ILogger<WindowsTempCleaner> _logger;
    
    public WindowsTempCleaner(
        IFileTypeService fileTypeService,
        IWhitelistService whitelistService,
        ILogger<WindowsTempCleaner> logger)
    {
        _fileTypeService = fileTypeService;
        _whitelistService = whitelistService;
        _logger = logger;
    }
}

// 插件（官方/社区）- 通过 IPluginContext 访问完整 API
public class OfficialChromeCleanerPlugin : ICleanerPlugin
{
    private IPluginContext _context;
    
    public async Task InitializeAsync(IPluginContext context)
    {
        _context = context;
        
        // 访问完整的服务 API
        var fileService = context.Services.GetService<IFileService>();
        var whitelistService = context.Services.GetService<IWhitelistService>();
        var everythingService = context.Services.GetService<IEverythingService>();
        var dbService = context.Services.GetService<IDatabaseService>();
        
        // 插件拥有完整能力，与内置模块基本一致
    }
}

// 社区插件 - 同样的完整访问权限
public class CommunityCleanerPlugin : ICleanerPlugin
{
    // 能力与官方插件相同
    // 区别仅在于来源标识和用户信任提示
}
```

## 7. 数据存储区分

### 7.1 存储位置

```
内置模块：
- 配置: AppSettings.json
- 数据: 应用数据目录
- 日志: 统一日志文件

插件：
- 配置: %AppData%/CleanTools/Plugins/{PluginId}/config.json
- 数据: %AppData%/CleanTools/Plugins/{PluginId}/data/
- 日志: 插件独立日志（通过 IPluginLogger）
```

### 7.2 数据访问

```csharp
// 内置模块 - 直接访问数据库
public class WindowsTempCleaner
{
    private readonly CleanToolsDbContext _dbContext;
    
    public async Task SaveCustomRuleAsync(CleanRule rule)
    {
        _dbContext.CleanRules.Add(rule);
        await _dbContext.SaveChangesAsync();
    }
}

// 插件 - 通过配置 API
public class ThirdPartyCleaner
{
    private IPluginConfiguration _config;
    
    public async Task SaveSettingAsync(string key, string value)
    {
        _config.Set(key, value);
        await _config.SaveAsync();
    }
}
```

## 8. 扫描和清理流程集成

### 8.1 ScanViewModel 集成

```csharp
public class ScanViewModel
{
    private readonly PluginManager _pluginManager;
    
    private async Task StartScanAsync()
    {
        var allModules = _pluginManager.GetAllModules()
            .Where(m => m.IsEnabled)
            .Select(m => m.Module);
        
        foreach (var module in allModules)
        {
            try
            {
                // 统一调用接口，不区分来源
                var result = await module.ScanAsync(options, progress, ct);
                
                // 根据来源添加不同的分组
                var group = new ScanResultGroup
                {
                    ModuleName = module.Name,
                    ModuleId = module.Id,
                    IsBuiltIn = module is not ICleanerPlugin,
                    Items = result.Items
                };
                
                Results.Add(group);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Module {ModuleId} scan failed", module.Id);
                
                // 插件出错可以禁用，内置模块只记录错误
                if (module is ICleanerPlugin plugin)
                {
                    await _pluginManager.DisablePluginAsync(plugin.Id);
                }
            }
        }
    }
}
```

## 9. 版本和更新机制

### 9.1 更新策略

```csharp
// 内置模块
// - 随应用程序一起更新
// - 版本号跟随应用版本

// 插件
// - 独立更新机制
// - 版本兼容性检查
public class PluginUpdateManager
{
    public async Task<bool> CheckPluginUpdateAsync(string pluginId)
    {
        var manifest = await _marketService.GetLatestManifestAsync(pluginId);
        var installed = _pluginManager.GetPlugin(pluginId);
        
        return Version.Parse(manifest.Version) > 
               Version.Parse(installed.Metadata.Version);
    }
}
```

## 10. 实施建议

### 10.1 推荐做法

1. **统一接口**: 所有清理功能都实现 `ICleanerModule`
2. **标记来源**: 使用 `ModuleSource` 枚举明确标识
3. **差异化管理**: 通过 `PluginManager` 统一管理，但区分处理
4. **权限隔离**: 插件通过受限 API 访问系统功能
5. **UI 区分**: 清晰标识模块来源，提供不同操作

### 10.2 已实现的官方插件

| 插件 | 功能 | 状态 |
|------|------|------|
| Plugin.RecycleBin | 回收站清理 | 已完成 |
| Plugin.Windows | Windows系统临时文件、预读取、缩略图缓存 | 已完成 |
| Plugin.Browser | Chrome/Edge 浏览器缓存清理 | 已完成 |
| Plugin.LargeFiles | 大文件检测与清理 | 已完成 |
| Plugin.CustomDirectory | 自定义目录扫描 | 已完成 |
| Plugin.RogueSoftware | 流氓软件检测 | 已完成 |

### 10.3 当前架构状态

```
阶段: 中期（插件系统已就绪）

已完成:
- 官方插件以 ICleanerPlugin 形式实现
- PluginManager 统一管理所有模块
- AssemblyLoadContext 隔离加载
- 插件生命周期管理
- 配置持久化（SQLite）

进行中:
- 社区插件生态建设
- 插件市场功能
```

### 10.4 兼容性保证

```csharp
// 统一的扫描入口
public interface IScanService
{
    // 不关心模块来源，统一调用
    Task<Dictionary<string, ScanResult>> ScanAllAsync(
        ScanOptions options,
        IEnumerable<string>? moduleIds = null);
}

// 实现
public class ScanService : IScanService
{
    public async Task<Dictionary<string, ScanResult>> ScanAllAsync(...)
    {
        var modules = moduleIds == null 
            ? _pluginManager.GetAllModules().Select(m => m.Module)
            : _pluginManager.GetModulesByIds(moduleIds);
        
        var results = new Dictionary<string, ScanResult>();
        
        foreach (var module in modules)
        {
            // 统一接口调用，内部区分来源
            var result = await module.ScanAsync(...);
            results[module.Id] = result;
        }
        
        return results;
    }
}
```

## 总结

**实现状态**: 已完成

**核心设计**:
- 统一接口 (`ICleanerPlugin`)
- 来源标识 (`ModuleSource`)
- 统一管理 (`PluginManager`)
- 隔离加载 (`AssemblyLoadContext`)
- UI 区分 (标记 + 图标)

**已实现功能**:
- 6 个官方插件
- 插件生命周期管理
- 配置持久化
- 热重载支持

---

**架构原则**: 对扩展开放，对修改封闭
