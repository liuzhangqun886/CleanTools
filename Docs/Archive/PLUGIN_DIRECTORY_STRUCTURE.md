# 插件目录结构设计

## 🎯 设计目标

1. **明确区分官方插件和第三方插件**
2. **便于管理和维护**
3. **支持插件的安装、卸载、更新**
4. **防止第三方插件覆盖官方插件**

---

## 📁 目录结构设计

### 开发环境

```
d:\Work\CleanTools\
├── plugins/                              # 插件源代码目录
│   ├── Official/                         # 官方插件源代码
│   │   ├── OfficialChromeCleaner/
│   │   │   ├── OfficialChromeCleaner.csproj
│   │   │   ├── ChromeCleanerPlugin.cs
│   │   │   ├── plugin.json
│   │   │   ├── README.md
│   │   │   └── bin/Debug/net8.0/        # 编译输出
│   │   │       ├── OfficialChromeCleaner.dll
│   │   │       ├── plugin.json
│   │   │       └── ...
│   │   ├── OfficialEdgeCleaner/
│   │   ├── OfficialRecycleBinCleaner/
│   │   ├── OfficialTempFilesCleaner/
│   │   ├── OfficialThumbnailCleaner/
│   │   ├── OfficialDownloadsCleaner/
│   │   ├── OfficialLargeFilesCleaner/
│   │   ├── OfficialDuplicateFilesCleaner/
│   │   └── OfficialCustomDirectoryCleaner/
│   │
│   └── ThirdParty/                       # 第三方插件源代码（开发测试用）
│       ├── DingTalkCleaner/
│       ├── QQCleaner/
│       └── WeChatCleaner/
│
└── src/
    └── CleanTools.UI/
        └── bin/Debug/net8.0-windows/
            └── Plugins/                  # 运行时插件目录
                ├── Official/             # 官方插件（运行时）
                │   ├── Chrome/
                │   │   ├── plugin.json
                │   │   ├── OfficialChromeCleaner.dll
                │   │   └── README.md
                │   ├── Edge/
                │   ├── RecycleBin/
                │   └── ...
                │
                └── ThirdParty/           # 第三方插件（运行时）
                    ├── DingTalk/
                    ├── QQ/
                    └── WeChat/
```

### 生产环境（发布后）

```
C:\Program Files\CleanTools\
├── CleanTools.exe
├── Plugins/
│   ├── Official/                         # 官方插件（只读）
│   │   ├── Chrome/
│   │   │   ├── plugin.json
│   │   │   ├── OfficialChromeCleaner.dll
│   │   │   ├── README.md
│   │   │   └── SIGNATURE                # 官方签名文件
│   │   ├── Edge/
│   │   ├── RecycleBin/
│   │   └── ...
│   │
│   └── ThirdParty/                       # 第三方插件（可读写）
│       ├── DingTalk/
│       ├── QQ/
│       └── WeChat/
│
└── Data/
    └── FileTypes.db                      # 包含 PluginRegistry 表
```

---

## 🔧 plugin.json 格式

### 官方插件示例

```json
{
  "id": "com.cleantools.official.chrome",
  "name": "Chrome浏览器清理",
  "version": "1.0.0",
  "author": "CleanTools Team",
  "description": "清理Chrome浏览器的缓存、Cookie、历史记录等",
  "category": "浏览器清理",
  "type": "Official",                     // 官方插件标识
  "icon": "chrome.png",
  "assembly": "OfficialChromeCleaner.dll",
  "mainClass": "CleanTools.Plugins.Official.ChromeCleanerPlugin",
  "minAppVersion": "1.0.0",
  "dependencies": [],
  "permissions": [
    "FileSystem.Read",
    "FileSystem.Delete",
    "Registry.Read"
  ],
  "signature": "SHA256:xxxxx...",          // 官方签名
  "homepage": "https://cleantools.com/plugins/chrome",
  "supportUrl": "https://cleantools.com/support",
  "updateUrl": "https://cleantools.com/api/plugins/chrome/latest"
}
```

### 第三方插件示例

```json
{
  "id": "com.thirdparty.dingtalk",
  "name": "钉钉清理",
  "version": "1.0.0",
  "author": "第三方开发者",
  "description": "清理钉钉的缓存和日志文件",
  "category": "办公软件清理",
  "type": "ThirdParty",                   // 第三方插件标识
  "icon": "dingtalk.png",
  "assembly": "DingTalkCleaner.dll",
  "mainClass": "DingTalkCleaner.DingTalkCleanerPlugin",
  "minAppVersion": "1.0.0",
  "dependencies": [],
  "permissions": [
    "FileSystem.Read",
    "FileSystem.Delete"
  ],
  "homepage": "https://github.com/xxx/dingtalk-cleaner",
  "supportUrl": "https://github.com/xxx/dingtalk-cleaner/issues"
}
```

---

## 🔐 安全机制

### 1. 官方插件验证

```csharp
public class PluginVerifier
{
    /// <summary>
    /// 验证官方插件签名
    /// </summary>
    public bool VerifyOfficialPlugin(string pluginPath)
    {
        var manifestPath = Path.Combine(pluginPath, "plugin.json");
        var manifest = JsonSerializer.Deserialize<PluginManifest>(
            File.ReadAllText(manifestPath));
        
        if (manifest.Type != "Official")
            return true; // 第三方插件不需要验证签名
        
        // 验证官方签名
        var signatureFile = Path.Combine(pluginPath, "SIGNATURE");
        if (!File.Exists(signatureFile))
        {
            _logger.LogWarning("官方插件缺少签名文件: {Path}", pluginPath);
            return false;
        }
        
        // TODO: 实现签名验证逻辑
        return true;
    }
}
```

### 2. 权限控制

```csharp
public enum PluginPermission
{
    FileSystemRead,      // 读取文件系统
    FileSystemDelete,    // 删除文件
    RegistryRead,        // 读取注册表
    RegistryWrite,       // 写入注册表
    NetworkAccess,       // 网络访问
    ProcessManagement    // 进程管理
}

public class PluginSandbox
{
    /// <summary>
    /// 检查插件是否有权限执行操作
    /// </summary>
    public bool HasPermission(PluginInfo plugin, PluginPermission permission)
    {
        return plugin.Permissions.Contains(permission.ToString());
    }
}
```

### 3. 隔离机制

```csharp
// 官方插件和第三方插件使用不同的 AppDomain 或 AssemblyLoadContext
public class PluginLoader
{
    private readonly Dictionary<string, AssemblyLoadContext> _contexts = new();
    
    public ICleanerPlugin LoadPlugin(PluginInfo info)
    {
        var contextName = info.Type == "Official" 
            ? "OfficialPlugins" 
            : $"ThirdParty_{info.Id}";
        
        if (!_contexts.ContainsKey(contextName))
        {
            _contexts[contextName] = new AssemblyLoadContext(contextName, isCollectible: true);
        }
        
        var context = _contexts[contextName];
        var assembly = context.LoadFromAssemblyPath(info.AssemblyPath);
        var type = assembly.GetType(info.MainClass);
        return (ICleanerPlugin)Activator.CreateInstance(type);
    }
}
```

---

## 📦 插件安装流程

### 官方插件安装（内置）

```
1. 应用启动时自动扫描 Plugins/Official/ 目录
2. 验证每个插件的签名
3. 注册到 PluginRegistry 表（Type = 'Official'）
4. 加载插件
```

### 第三方插件安装（用户安装）

```
1. 用户下载插件包（.zip）
2. 解压到临时目录
3. 验证 plugin.json 格式
4. 检查权限声明
5. 用户确认安装
6. 复制到 Plugins/ThirdParty/{PluginName}/
7. 注册到 PluginRegistry 表（Type = 'ThirdParty'）
8. 加载插件
```

---

## 🔄 插件管理器实现

```csharp
public class PluginManager
{
    private readonly string _officialPluginPath;
    private readonly string _thirdPartyPluginPath;
    
    public PluginManager()
    {
#if DEBUG
        var baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "../../../../plugins");
        _officialPluginPath = Path.Combine(baseDir, "Official");
        _thirdPartyPluginPath = Path.Combine(baseDir, "ThirdParty");
#else
        var baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Plugins");
        _officialPluginPath = Path.Combine(baseDir, "Official");
        _thirdPartyPluginPath = Path.Combine(baseDir, "ThirdParty");
#endif
    }
    
    /// <summary>
    /// 加载所有插件
    /// </summary>
    public async Task LoadAllPluginsAsync()
    {
        // 1. 加载官方插件
        await LoadPluginsFromDirectoryAsync(_officialPluginPath, "Official");
        
        // 2. 加载第三方插件
        await LoadPluginsFromDirectoryAsync(_thirdPartyPluginPath, "ThirdParty");
    }
    
    private async Task LoadPluginsFromDirectoryAsync(string directory, string type)
    {
        if (!Directory.Exists(directory))
        {
            _logger.LogWarning("插件目录不存在: {Directory}", directory);
            return;
        }
        
        foreach (var pluginDir in Directory.GetDirectories(directory))
        {
            try
            {
                var manifestPath = Path.Combine(pluginDir, "plugin.json");
                if (!File.Exists(manifestPath))
                {
                    _logger.LogWarning("插件目录缺少 plugin.json: {Dir}", pluginDir);
                    continue;
                }
                
                var manifest = JsonSerializer.Deserialize<PluginManifest>(
                    await File.ReadAllTextAsync(manifestPath));
                
                // 验证类型匹配
                if (manifest.Type != type)
                {
                    _logger.LogError("插件类型不匹配: {Id}, 期望 {Expected}, 实际 {Actual}", 
                        manifest.Id, type, manifest.Type);
                    continue;
                }
                
                // 官方插件需要验证签名
                if (type == "Official" && !_verifier.VerifyOfficialPlugin(pluginDir))
                {
                    _logger.LogError("官方插件签名验证失败: {Id}", manifest.Id);
                    continue;
                }
                
                // 加载插件
                await LoadPluginAsync(manifest, pluginDir);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载插件失败: {Dir}", pluginDir);
            }
        }
    }
}
```

---

## 🎨 UI 显示区分

### 插件管理页面

```
┌─────────────────────────────────────────────────────────────┐
│ 插件管理                                                    │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│ 📦 官方插件 (9)                                             │
│ ┌─────────────────────────────────────────────────────┐    │
│ │ ✓ Chrome浏览器清理        [官方] [已启用] ⚙️       │    │
│ │   版本: 1.0.0  |  作者: CleanTools Team             │    │
│ │                                                     │    │
│ │ ✓ Edge浏览器清理          [官方] [已启用] ⚙️       │    │
│ │   版本: 1.0.0  |  作者: CleanTools Team             │    │
│ │                                                     │    │
│ │ ✓ 回收站清理              [官方] [已启用] ⚙️       │    │
│ │   版本: 1.0.0  |  作者: CleanTools Team             │    │
│ └─────────────────────────────────────────────────────┘    │
│                                                             │
│ 🔌 第三方插件 (3)                                           │
│ ┌─────────────────────────────────────────────────────┐    │
│ │ ✓ 钉钉清理                [第三方] [已启用] ⚙️ 🗑️  │    │
│ │   版本: 1.0.0  |  作者: 第三方开发者                │    │
│ │                                                     │    │
│ │ ✗ QQ清理                  [第三方] [已禁用] ⚙️ 🗑️  │    │
│ │   版本: 1.0.0  |  作者: 第三方开发者                │    │
│ │                                                     │    │
│ │ ✓ 微信清理                [第三方] [已启用] ⚙️ 🗑️  │    │
│ │   版本: 1.2.0  |  作者: 第三方开发者                │    │
│ └─────────────────────────────────────────────────────┘    │
│                                                             │
│                        [安装新插件]                         │
└─────────────────────────────────────────────────────────────┘

图例：
⚙️ = 配置
🗑️ = 卸载（仅第三方插件可卸载）
```

---

## 📊 数据库存储

### PluginRegistry 表

```sql
-- 官方插件示例
INSERT INTO PluginRegistry (
    PluginId, PluginName, PluginType, Version, Author, 
    InstallPath, IsEnabled, IsOfficial
) VALUES (
    'com.cleantools.official.chrome',
    'Chrome浏览器清理',
    'Official',
    '1.0.0',
    'CleanTools Team',
    'C:\Program Files\CleanTools\Plugins\Official\Chrome',
    1,
    1
);

-- 第三方插件示例
INSERT INTO PluginRegistry (
    PluginId, PluginName, PluginType, Version, Author, 
    InstallPath, IsEnabled, IsOfficial
) VALUES (
    'com.thirdparty.dingtalk',
    '钉钉清理',
    'ThirdParty',
    '1.0.0',
    '第三方开发者',
    'C:\Program Files\CleanTools\Plugins\ThirdParty\DingTalk',
    1,
    0
);
```

---

## 🎯 实施步骤

### 第1步：创建目录结构
```powershell
# 创建官方插件目录
New-Item -ItemType Directory -Path "d:\Work\CleanTools\plugins\Official" -Force

# 创建第三方插件目录
New-Item -ItemType Directory -Path "d:\Work\CleanTools\plugins\ThirdParty" -Force

# 移动现有插件到 Official 目录
Move-Item "d:\Work\CleanTools\plugins\Official*" "d:\Work\CleanTools\plugins\Official\"
```

### 第2步：更新 plugin.json
为每个插件添加 `"type": "Official"` 字段

### 第3步：更新 PluginManager
修改插件加载逻辑，支持两个目录

### 第4步：创建数据库表
执行 PluginRegistry 等表的创建脚本

### 第5步：UI 更新
插件管理页面区分显示官方和第三方插件

---

## 📝 总结

**目录结构**：
- ✅ `Plugins/Official/` - 官方插件（只读、有签名）
- ✅ `Plugins/ThirdParty/` - 第三方插件（可读写、无签名）

**安全机制**：
- ✅ 官方插件签名验证
- ✅ 权限控制
- ✅ 隔离加载

**用户体验**：
- ✅ UI 明确区分
- ✅ 第三方插件可卸载
- ✅ 官方插件不可卸载

**数据库支持**：
- ✅ PluginRegistry 表记录所有插件
- ✅ IsOfficial 字段区分类型
