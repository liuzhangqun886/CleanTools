# CleanTools 插件权限模型（开放架构）

## 设计哲学

**核心理念**: 信任用户判断，明确标识来源，透明展示权限

借鉴 VS Code、Chrome 等现代应用的插件架构：
- ✅ 开放的 API 访问
- ✅ 清晰的来源标识
- ✅ 透明的权限声明
- ✅ 用户自主选择

## 权限策略

### 1. 三层分类模型

```
┌─────────────────────────────────────────┐
│  内置模块 (BuiltIn)                      │
│  - 极简核心功能                          │
│  - 系统清理、文件类型识别等基础能力       │
│  - 随应用发布，不可禁用                   │
└─────────────────────────────────────────┘

┌─────────────────────────────────────────┐
│  官方插件 (Official)                     │
│  - 作者/团队开发                         │
│  - 完全信任，完整 API 访问                │
│  - 独立更新，可禁用/卸载                  │
│  - 示例: Chrome清理、大文件查找           │
└─────────────────────────────────────────┘

┌─────────────────────────────────────────┐
│  社区插件 (Community)                    │
│  - 第三方开发者贡献                       │
│  - 完整 API 访问                         │
│  - 安装时显示风险提示                     │
│  - 用户自担风险                          │
└─────────────────────────────────────────┘
```

### 2. 权限声明（plugin.json）

所有插件必须声明需要的权限，虽然不强制限制，但用于：
1. 安装时向用户展示
2. 社区插件额外警示
3. 审计和安全分析

```json
{
  "id": "com.cleantools.chromecleaner",
  "name": "Chrome 浏览器清理",
  "version": "1.0.0",
  "source": "official",
  
  "permissions": {
    "filesystem": {
      "read": true,
      "write": true,
      "delete": true,
      "paths": [
        "%LOCALAPPDATA%\\Google\\Chrome",
        "%APPDATA%\\Google\\Chrome"
      ]
    },
    "registry": {
      "read": true,
      "write": false,
      "keys": [
        "HKCU\\Software\\Google\\Chrome"
      ]
    },
    "network": {
      "enabled": false
    },
    "system": {
      "processInfo": true,
      "serviceControl": false
    }
  }
}
```

### 3. 权限类型

```csharp
// CleanTools.SDK/Security/PluginPermissions.cs
public class PluginPermissions
{
    // 文件系统权限
    public FileSystemPermissions FileSystem { get; set; } = new();
    
    // 注册表权限
    public RegistryPermissions Registry { get; set; } = new();
    
    // 网络权限
    public NetworkPermissions Network { get; set; } = new();
    
    // 系统权限
    public SystemPermissions System { get; set; } = new();
}

public class FileSystemPermissions
{
    public bool Read { get; set; }
    public bool Write { get; set; }
    public bool Delete { get; set; }
    public List<string> Paths { get; set; } = new();  // 仅用于展示，不限制
}

public class RegistryPermissions
{
    public bool Read { get; set; }
    public bool Write { get; set; }
    public List<string> Keys { get; set; } = new();
}

public class NetworkPermissions
{
    public bool Enabled { get; set; }
    public List<string>? AllowedDomains { get; set; }  // 可选的域名白名单
}

public class SystemPermissions
{
    public bool ProcessInfo { get; set; }
    public bool ServiceControl { get; set; }
    public bool EnvironmentVariables { get; set; }
}
```

## 安装流程

### 官方插件安装

```
1. 用户点击"安装"
   ↓
2. 显示插件信息
   - 名称、版本、描述
   - 来源: 官方 (绿色标识)
   - 权限列表
   ↓
3. 用户确认安装
   ↓
4. 下载并安装
   ↓
5. 自动启用
```

**UI 示例**:
```
┌─────────────────────────────────────────┐
│  安装官方插件                            │
├─────────────────────────────────────────┤
│  【官方】 Chrome 浏览器清理              │
│  版本: 1.0.0                            │
│  作者: CleanTools 团队                  │
│                                         │
│  此插件需要以下权限:                     │
│  ✓ 读取和删除文件                        │
│  ✓ 读取注册表信息                        │
│  ✗ 网络访问                             │
│                                         │
│  [安装]  [取消]                         │
└─────────────────────────────────────────┘
```

### 社区插件安装

```
1. 用户点击"安装"
   ↓
2. 显示风险提示对话框
   "此插件来自社区开发者，未经官方审核"
   ↓
3. 显示插件信息和权限
   - 来源: 社区 (橙色标识)
   - 开发者信息
   - 权限列表
   ↓
4. 用户确认风险并安装
   ↓
5. 下载并安装
   ↓
6. 自动启用
```

**UI 示例**:
```
┌─────────────────────────────────────────┐
│  ⚠ 安装社区插件                         │
├─────────────────────────────────────────┤
│  【社区】 自定义清理工具                 │
│  版本: 1.0.0                            │
│  作者: 第三方开发者                      │
│                                         │
│  ⚠ 风险提示:                            │
│  此插件来自社区开发者，未经官方审核。     │
│  请确保信任此开发者再安装。              │
│                                         │
│  此插件需要以下权限:                     │
│  ✓ 读取、写入和删除文件                  │
│  ✓ 读取和修改注册表                      │
│  ✓ 网络访问                             │
│                                         │
│  [ ] 我理解风险并信任此插件              │
│                                         │
│  [安装]  [取消]                         │
└─────────────────────────────────────────┘
```

## API 访问策略

### 完整的服务访问

所有插件（官方/社区）都可以访问完整的服务 API：

```csharp
public interface IPluginContext
{
    // 完整的服务提供者
    IServiceProvider Services { get; }
    
    // 便捷访问器
    IFileService FileService { get; }
    IEverythingService EverythingService { get; }
    IWhitelistService WhitelistService { get; }
    IFileTypeService FileTypeService { get; }
    IRegistryService RegistryService { get; }
    IDatabaseService DatabaseService { get; }
    ILogService LogService { get; }
}
```

### 插件使用示例

```csharp
public class CommunityCleanerPlugin : ICleanerPlugin
{
    private IPluginContext _context;
    
    public async Task InitializeAsync(IPluginContext context)
    {
        _context = context;
        
        // 完整访问所有服务
        var fileService = context.FileService;
        var everything = context.EverythingService;
        var whitelist = context.WhitelistService;
        var database = context.DatabaseService;
        
        // 无任何限制，完全信任插件
    }
    
    public async Task<ScanResult> ScanAsync(...)
    {
        // 使用 Everything 搜索
        var files = await _context.EverythingService.SearchAsync("*.tmp");
        
        // 访问数据库
        var fileTypes = await _context.DatabaseService.GetFileTypesAsync();
        
        // 删除文件
        foreach (var file in filesToDelete)
        {
            await _context.FileService.DeleteAsync(file);
        }
        
        return result;
    }
}
```

## 安全保障措施

虽然权限全开放，但仍有基础保障：

### 1. 来源标识
- 清晰区分内置/官方/社区
- UI 上明确展示来源

### 2. 权限透明
- 安装时展示所需权限
- 用户知情同意

### 3. 审计日志
```csharp
// 插件操作自动记录
_logger.LogInformation(
    "Plugin {PluginId} ({Source}) deleted {Count} files",
    pluginId, source, count);
```

### 4. 用户评价
- 社区插件支持评分和评论
- 差评预警机制

### 5. 官方审核（可选）
- 官方插件经过团队审核
- 社区插件支持官方认证

## 内置模块规划

### 保留核心功能

```
内置模块（不可禁用）:
├── 系统临时文件清理
├── 回收站管理
├── 文件类型数据库
├── 白名单保护
└── Everything 集成（可选）

移至官方插件:
├── Chrome/Edge 浏览器清理
├── 大文件查找
├── 重复文件查找
├── 深度扫描
└── 自定义扫描
```

### 迁移策略

```
Phase 1: 当前架构
- 所有功能内置
- 插件系统框架搭建

Phase 2: 逐步迁移
- 将浏览器清理改为官方插件
- 将高级功能改为官方插件
- 保留核心功能为内置

Phase 3: 插件优先
- 新功能优先以官方插件形式发布
- 内置模块保持精简稳定
- 鼓励社区贡献插件
```

## 技术实现

### 插件验证（轻量级）

```csharp
public class PluginValidator
{
    public ValidationResult Validate(PluginManifest manifest)
    {
        var result = new ValidationResult();
        
        // 基本校验
        if (string.IsNullOrEmpty(manifest.Id))
            result.Errors.Add("插件 ID 不能为空");
            
        if (!IsValidVersion(manifest.Version))
            result.Errors.Add("版本号格式错误");
        
        // 来源标识检查
        if (manifest.Source == ModuleSource.Official)
        {
            // 官方插件必须有签名
            if (!HasValidSignature(manifest))
            {
                result.Errors.Add("官方插件缺少有效签名");
                result.RecommendedSource = ModuleSource.Community;
            }
        }
        
        return result;
    }
}
```

### 权限展示组件

```csharp
public class PermissionDisplayViewModel
{
    public List<PermissionItem> GetPermissionItems(PluginPermissions permissions)
    {
        var items = new List<PermissionItem>();
        
        if (permissions.FileSystem.Delete)
            items.Add(new PermissionItem 
            { 
                Icon = "DeleteForever",
                Text = "删除文件",
                Risk = RiskLevel.High 
            });
            
        if (permissions.Registry.Write)
            items.Add(new PermissionItem 
            { 
                Icon = "Registry",
                Text = "修改注册表",
                Risk = RiskLevel.Medium 
            });
            
        if (permissions.Network.Enabled)
            items.Add(new PermissionItem 
            { 
                Icon = "Web",
                Text = "访问网络",
                Risk = RiskLevel.Low 
            });
            
        return items;
    }
}
```

## 总结

### 新架构优势

1. **开发者友好**: 完整 API 访问，无繁琐权限申请
2. **功能灵活**: 快速迭代，官方功能以插件形式发布
3. **生态繁荣**: 降低开发门槛，鼓励社区贡献
4. **用户透明**: 明确来源，清晰权限，自主选择
5. **持续优化**: 核心精简，功能模块化

### 与业界对比

| 应用 | 权限模型 | CleanTools 借鉴 |
|-----|---------|----------------|
| VS Code | 完全开放 | ✅ 采用 |
| Chrome | 声明式权限 | ✅ 透明展示 |
| Android | 运行时权限 | ❌ 过于复杂 |

---

**设计原则**: 开放、透明、信任用户
