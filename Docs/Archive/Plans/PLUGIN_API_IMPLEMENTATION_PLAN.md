# 插件系统和 API 框架实施计划

## 总体策略

采用分阶段、增量式开发策略，优先实现核心功能，逐步完善高级特性。

## Phase 1: 核心基础（本次会话）

### 目标
搭建插件系统和 API 框架的核心骨架，实现基本的插件加载和 API 调用。

### 任务列表

#### 1.1 扩展 SDK 接口定义 (30分钟)
- [x] `ICleanerPlugin` (已有)
- [ ] `IPluginContext` 接口
- [ ] `IPluginHost` 接口
- [ ] `IPluginLogger` 接口
- [ ] `IPluginConfiguration` 接口
- [ ] `PluginManifest` 模型
- [ ] `PluginPermissionType` 枚举

**输出文件**:
- `CleanTools.SDK/Abstractions/IPluginContext.cs`
- `CleanTools.SDK/Abstractions/IPluginHost.cs`
- `CleanTools.SDK/Logging/IPluginLogger.cs`
- `CleanTools.SDK/Configuration/IPluginConfiguration.cs`
- `CleanTools.SDK/Models/PluginManifest.cs`
- `CleanTools.SDK/Security/PluginPermissionType.cs`

#### 1.2 实现插件清单解析器 (20分钟)
- [ ] `PluginManifestReader` 类
- [ ] JSON 反序列化
- [ ] 清单验证逻辑

**输出文件**:
- `CleanTools.PluginHost/Manifest/PluginManifestReader.cs`
- `CleanTools.PluginHost/Manifest/ManifestValidator.cs`

#### 1.3 实现插件加载器 (40分钟)
- [ ] `PluginLoadContext` 类
- [ ] `PluginLoader` 类
- [ ] 程序集加载逻辑
- [ ] 插件实例化

**输出文件**:
- `CleanTools.PluginHost/Loading/PluginLoadContext.cs`
- `CleanTools.PluginHost/Loading/PluginLoader.cs`

#### 1.4 实现插件上下文 (30分钟)
- [ ] `PluginContext` 实现
- [ ] `PluginLogger` 实现
- [ ] `PluginConfiguration` 实现

**输出文件**:
- `CleanTools.PluginHost/Context/PluginContext.cs`
- `CleanTools.PluginHost/Logging/PluginLogger.cs`
- `CleanTools.PluginHost/Configuration/PluginConfiguration.cs`

#### 1.5 更新 PluginManager (30分钟)
- [ ] 集成新的加载器
- [ ] 插件生命周期管理
- [ ] 插件列表管理

**输出文件**:
- `CleanTools.PluginHost/PluginManager.cs` (更新)

#### 1.6 文件操作 API (30分钟)
- [ ] `IPluginFileService` 接口
- [ ] `PluginFileService` 实现
- [ ] 权限检查集成

**输出文件**:
- `CleanTools.SDK/Services/IPluginFileService.cs`
- `CleanTools.Core/Services/Plugin/PluginFileService.cs`

#### 1.7 搜索 API (20分钟)
- [ ] `IPluginSearchService` 接口
- [ ] `PluginSearchService` 实现（封装 EverythingService）

**输出文件**:
- `CleanTools.SDK/Services/IPluginSearchService.cs`
- `CleanTools.Core/Services/Plugin/PluginSearchService.cs`

#### 1.8 白名单 API (15分钟)
- [ ] `IPluginWhitelistService` 接口
- [ ] `PluginWhitelistService` 实现（封装 WhitelistService）

**输出文件**:
- `CleanTools.SDK/Services/IPluginWhitelistService.cs`
- `CleanTools.Core/Services/Plugin/PluginWhitelistService.cs`

#### 1.9 创建示例插件 (30分钟)
- [ ] 示例插件项目
- [ ] plugin.json 清单
- [ ] 基本扫描和清理逻辑

**输出文件**:
- `examples/SamplePlugin/SamplePlugin.csproj`
- `examples/SamplePlugin/plugin.json`
- `examples/SamplePlugin/SampleCleaner.cs`

#### 1.10 集成测试 (20分钟)
- [ ] 加载示例插件
- [ ] 测试扫描功能
- [ ] 测试清理功能
- [ ] 验证 API 调用

**总计**: ~4.5 小时

## Phase 2: 权限和安全（下一会话）

### 目标
实现完整的权限系统和安全机制。

### 任务列表
1. 权限管理器实现
2. 权限拦截器
3. 文件路径白名单
4. 权限声明验证
5. UI 权限请求对话框

## Phase 3: 高级特性（后续）

### 3.1 事件总线
- EventBus 实现
- 内置事件定义
- 插件间通信

### 3.2 UI 扩展
- 菜单扩展点
- 设置页面扩展
- 对话框服务

### 3.3 插件配置 UI
- 插件列表页面
- 插件详情页面
- 插件启用/禁用
- 插件设置界面

### 3.4 插件市场
- 插件发现
- 插件下载
- 插件更新
- 插件评分

## 实施顺序

```
1. SDK 接口定义
   ↓
2. 清单解析器
   ↓
3. 插件加载器
   ↓
4. 插件上下文
   ↓
5. 更新 PluginManager
   ↓
6. 实现核心 API
   ├── 文件操作 API
   ├── 搜索 API
   └── 白名单 API
   ↓
7. 示例插件
   ↓
8. 集成测试
```

## 技术要点

### AssemblyLoadContext 使用
```csharp
var context = new PluginLoadContext(pluginPath);
var assembly = context.LoadFromAssemblyPath(dllPath);
var pluginType = assembly.GetTypes()
    .FirstOrDefault(t => typeof(ICleanerPlugin).IsAssignableFrom(t));
var plugin = (ICleanerPlugin)Activator.CreateInstance(pluginType);
```

### JSON 清单解析
```csharp
var json = await File.ReadAllTextAsync(manifestPath);
var manifest = JsonSerializer.Deserialize<PluginManifest>(json);
```

### 服务注册
```csharp
// 在 App.xaml.cs 中
services.AddSingleton<IPluginFileService, PluginFileService>();
services.AddSingleton<IPluginSearchService, PluginSearchService>();
services.AddSingleton<IPluginWhitelistService, PluginWhitelistService>();
```

## 预期成果

### Phase 1 完成后
- ✅ 可以加载外部插件 DLL
- ✅ 插件可以调用核心 API
- ✅ 示例插件正常运行
- ✅ 基本的插件生命周期管理

### 最终成果
- 完整的插件开发平台
- 丰富的 API 接口
- 安全的权限系统
- 友好的开发体验
- 活跃的插件生态

## 风险和挑战

### 技术风险
1. **程序集卸载**: AssemblyLoadContext 卸载可能不完全
   - 解决方案：使用可收集的加载上下文
   
2. **依赖冲突**: 插件依赖与主程序冲突
   - 解决方案：隔离的加载上下文

3. **性能影响**: 插件过多影响启动速度
   - 解决方案：延迟加载、并行加载

### 开发挑战
1. API 设计的向后兼容性
2. 权限系统的安全性
3. 插件市场的管理

---

**开始实施！** 🚀
