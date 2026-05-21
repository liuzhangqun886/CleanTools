# 开发环境清理插件规范

> 版本: v1.0.0 | 最后更新: 2025-11-26 | 面向: 开发者和运维人员

## 🎯 设计理念

**专业工具，面向开发者**

开发环境清理不仅仅是删除缓存，更重要的是：
1. **环境诊断** - 检测环境配置问题
2. **智能清理** - 保留必要文件，清理冗余
3. **环境修复** - 修复环境变量、路径问题
4. **版本管理** - 清理旧版本，保留当前版本

---

## 📋 插件分类

### 一、编程语言环境

#### 1. DotNetPlugin - .NET 开发环境

**清理目标:**
```
NuGet 包缓存
%UserProfile%\.nuget\packages\*           - NuGet 全局包缓存
%LocalAppData%\NuGet\Cache\*              - NuGet HTTP 缓存
%Temp%\NuGetScratch\*                     - NuGet 临时文件

MSBuild 缓存
%LocalAppData%\Microsoft\MSBuild\*        - MSBuild 缓存

.NET 临时文件
%Temp%\*.tmp.dll                          - 编译临时文件
%Temp%\*.pdb                              - 调试符号临时文件

项目输出 (可选)
{ProjectDir}\bin\*                        - 编译输出
{ProjectDir}\obj\*                        - 中间文件
{ProjectDir}\.vs\*                        - Visual Studio 缓存
```

**环境诊断:**
```csharp
// 检测 .NET SDK 版本
dotnet --list-sdks

// 检测环境变量
DOTNET_ROOT
PATH (是否包含 dotnet)

// 检测冲突的 SDK 版本
// 检测损坏的 NuGet 包
```

**实现要点:**
```csharp
[CleanerPlugin(
    Id = "dotnet-dev",
    Name = ".NET 开发环境",
    Description = "清理 .NET 开发环境缓存和冗余文件",
    Category = "开发环境")]
public class DotNetPlugin : BaseCleanerPlugin
{
    public override async Task<ScanResult> ScanAsync(...)
    {
        var items = new List<CleanItem>();
        
        // 1. 扫描 NuGet 缓存
        items.AddRange(await ScanNuGetCacheAsync());
        
        // 2. 扫描 MSBuild 缓存
        items.AddRange(await ScanMSBuildCacheAsync());
        
        // 3. 扫描项目输出 (可选)
        if (options.IncludeProjectOutput)
        {
            items.AddRange(await ScanProjectOutputAsync());
        }
        
        // 4. 诊断环境问题
        var diagnostics = await DiagnoseEnvironmentAsync();
        
        return new ScanResult
        {
            Items = items,
            Diagnostics = diagnostics
        };
    }
    
    private async Task<List<EnvironmentDiagnostic>> DiagnoseEnvironmentAsync()
    {
        var diagnostics = new List<EnvironmentDiagnostic>();
        
        // 检测 SDK 版本冲突
        var sdks = GetInstalledSDKs();
        if (sdks.Count > 5)
        {
            diagnostics.Add(new EnvironmentDiagnostic
            {
                Level = DiagnosticLevel.Warning,
                Category = "SDK 版本",
                Message = $"检测到 {sdks.Count} 个 .NET SDK 版本，建议清理旧版本",
                Suggestion = "保留最新的 LTS 版本和当前使用的版本"
            });
        }
        
        // 检测环境变量
        var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if (string.IsNullOrEmpty(dotnetRoot))
        {
            diagnostics.Add(new EnvironmentDiagnostic
            {
                Level = DiagnosticLevel.Info,
                Category = "环境变量",
                Message = "未设置 DOTNET_ROOT 环境变量",
                Suggestion = "建议设置 DOTNET_ROOT 指向 SDK 安装目录"
            });
        }
        
        return diagnostics;
    }
}
```

---

#### 2. NodeJsPlugin - Node.js 开发环境

**清理目标:**
```
npm 缓存
%AppData%\npm-cache\*                     - npm 缓存
%LocalAppData%\npm-cache\*                - npm 本地缓存

全局包
%AppData%\npm\node_modules\*              - 全局包 (可选清理旧版本)

项目依赖 (可选)
{ProjectDir}\node_modules\*               - 项目依赖
{ProjectDir}\package-lock.json            - 锁文件 (可选)

临时文件
%Temp%\npm-*                              - npm 临时文件
```

**环境诊断:**
```csharp
// 检测 Node.js 版本
node --version
npm --version

// 检测环境变量
NODE_PATH
PATH (是否包含 node 和 npm)

// 检测全局包版本冲突
npm list -g --depth=0

// 检测 node_modules 大小
// 检测重复的依赖包
```

**智能功能:**
```csharp
// 扫描所有项目的 node_modules
// 检测可以共享的依赖
// 建议使用 pnpm 或 yarn 的工作区功能
```

---

#### 3. PythonPlugin - Python 开发环境

**清理目标:**
```
pip 缓存
%LocalAppData%\pip\Cache\*                - pip 缓存
%UserProfile%\.cache\pip\*                - pip 缓存 (Linux 风格)

虚拟环境 (可选)
{ProjectDir}\venv\*                       - 虚拟环境
{ProjectDir}\.venv\*                      - 虚拟环境

__pycache__
{ProjectDir}\**\__pycache__\*             - Python 字节码缓存
{ProjectDir}\**\*.pyc                     - 编译的 Python 文件

conda 缓存
%UserProfile%\.conda\pkgs\*               - Conda 包缓存
```

**环境诊断:**
```csharp
// 检测 Python 版本
python --version
pip --version

// 检测环境变量
PYTHONPATH
PATH (是否包含 python)

// 检测虚拟环境
// 检测包版本冲突
pip list --outdated
```

---

#### 4. JavaPlugin - Java 开发环境

**清理目标:**
```
Maven 仓库
%UserProfile%\.m2\repository\*            - Maven 本地仓库 (可选清理旧版本)

Gradle 缓存
%UserProfile%\.gradle\caches\*            - Gradle 缓存
%UserProfile%\.gradle\wrapper\dists\*     - Gradle 包装器

项目构建
{ProjectDir}\target\*                     - Maven 构建输出
{ProjectDir}\build\*                      - Gradle 构建输出
```

**环境诊断:**
```csharp
// 检测 JDK 版本
java -version
javac -version

// 检测环境变量
JAVA_HOME
CLASSPATH
PATH (是否包含 java)

// 检测多个 JDK 版本
// 检测 Maven/Gradle 配置
```

---

#### 5. CppPlugin - C/C++ 开发环境

**清理目标:**
```
编译缓存
{ProjectDir}\build\*                      - CMake 构建输出
{ProjectDir}\out\*                        - Visual Studio 输出
{ProjectDir}\.vs\*                        - Visual Studio 缓存

vcpkg 缓存
%LocalAppData%\vcpkg\*                    - vcpkg 包缓存

Qt 缓存
%LocalAppData%\QtProject\*                - Qt Creator 缓存
%AppData%\QtProject\qtcreator\*           - Qt Creator 配置
```

**环境诊断:**
```csharp
// 检测编译器
cl.exe (MSVC)
g++ (GCC)
clang++ (Clang)

// 检测环境变量
INCLUDE
LIB
PATH

// 检测 Qt 环境
QTDIR
QT_PLUGIN_PATH
```

---

### 二、IDE 环境

#### 6. VisualStudioPlugin - Visual Studio

**清理目标:**
```
组件缓存
%LocalAppData%\Microsoft\VisualStudio\*\ComponentModelCache\*
%LocalAppData%\Microsoft\VisualStudio\*\Extensions\*

临时文件
%Temp%\VSFeedbackIntelliCodeLogs\*
%Temp%\VSD*.tmp

NuGet 缓存 (见 DotNetPlugin)

项目缓存
{ProjectDir}\.vs\*
{ProjectDir}\bin\*
{ProjectDir}\obj\*
```

**环境诊断:**
```csharp
// 检测 VS 版本
// 检测已安装的工作负载
// 检测扩展冲突
// 检测损坏的组件缓存
```

---

#### 7. VSCodePlugin - Visual Studio Code (已有，需增强)

**增强功能:**
```
扩展诊断
- 检测未使用的扩展
- 检测扩展版本冲突
- 检测扩展占用空间

工作区清理
- 清理旧的工作区缓存
- 清理调试配置临时文件

语言服务器缓存
- C# (OmniSharp)
- Python (Pylance)
- TypeScript
```

---

#### 8. JetBrainsPlugin - JetBrains IDEs

**支持的 IDE:**
- IntelliJ IDEA
- PyCharm
- WebStorm
- Rider
- CLion

**清理目标:**
```
系统缓存
%LocalAppData%\JetBrains\{IDE}\*\caches\*
%LocalAppData%\JetBrains\{IDE}\*\log\*

索引缓存
%LocalAppData%\JetBrains\{IDE}\*\index\*

插件缓存
%AppData%\JetBrains\{IDE}\*\plugins\*
```

---

### 三、数据库环境

#### 9. SqlServerPlugin - SQL Server

**清理目标:**
```
错误日志
{SQL Server}\MSSQL\Log\ERRORLOG.*         - 旧的错误日志

备份文件 (可选)
{SQL Server}\MSSQL\Backup\*.bak           - 旧的备份文件

临时数据库
tempdb (可以收缩)

查询计划缓存
DBCC FREEPROCCACHE (清理计划缓存)
```

**环境诊断:**
```csharp
// 检测 SQL Server 实例
// 检测数据库大小
// 检测日志文件大小
// 检测 tempdb 使用情况
// 检测长时间运行的查询
```

---

#### 10. MySqlPlugin - MySQL/MariaDB

**清理目标:**
```
二进制日志
{MySQL}\data\mysql-bin.*                  - 旧的二进制日志

错误日志
{MySQL}\data\*.err                        - 错误日志

慢查询日志
{MySQL}\data\*-slow.log                   - 慢查询日志

临时文件
{MySQL}\data\#sql*.frm                    - 临时表文件
```

**环境诊断:**
```csharp
// 检测 MySQL 版本
// 检测数据库大小
// 检测表碎片
// 检测慢查询
```

---

### 四、容器和虚拟化

#### 11. DockerPlugin - Docker

**清理目标:**
```
未使用的镜像
docker images --filter "dangling=true"    - 悬空镜像

停止的容器
docker ps -a --filter "status=exited"     - 已停止的容器

未使用的卷
docker volume ls --filter "dangling=true" - 悬空卷

构建缓存
docker builder prune                      - 构建缓存
```

**实现要点:**
```csharp
[CleanerPlugin(
    Id = "docker",
    Name = "Docker 环境",
    Description = "清理 Docker 镜像、容器和缓存",
    Category = "开发环境")]
public class DockerPlugin : BaseCleanerPlugin
{
    public override async Task<ScanResult> ScanAsync(...)
    {
        // 检测 Docker 是否运行
        if (!IsDockerRunning())
        {
            return new ScanResult
            {
                Warnings = new[] { "Docker 未运行" }
            };
        }
        
        var items = new List<CleanItem>();
        
        // 扫描悬空镜像
        var danglingImages = await GetDanglingImagesAsync();
        items.AddRange(danglingImages);
        
        // 扫描停止的容器
        var stoppedContainers = await GetStoppedContainersAsync();
        items.AddRange(stoppedContainers);
        
        // 扫描未使用的卷
        var unusedVolumes = await GetUnusedVolumesAsync();
        items.AddRange(unusedVolumes);
        
        return new ScanResult { Items = items };
    }
    
    private async Task<List<CleanItem>> GetDanglingImagesAsync()
    {
        var output = await RunCommandAsync("docker images --filter \"dangling=true\" --format \"{{.ID}} {{.Size}}\"");
        
        // 解析输出
        var items = new List<CleanItem>();
        foreach (var line in output.Split('\n'))
        {
            var parts = line.Split(' ');
            if (parts.Length >= 2)
            {
                items.Add(new CleanItem
                {
                    Path = $"Docker Image: {parts[0]}",
                    Size = ParseDockerSize(parts[1]),
                    Type = CleanItemType.DockerImage,
                    Category = "Docker 悬空镜像",
                    Risk = RiskLevel.Low
                });
            }
        }
        
        return items;
    }
}
```

---

#### 12. WSLPlugin - WSL (Windows Subsystem for Linux)

**清理目标:**
```
APT 缓存 (Ubuntu/Debian)
/var/cache/apt/archives/*.deb             - 已下载的包

日志文件
/var/log/*                                - 系统日志

临时文件
/tmp/*                                    - 临时文件
```

---

### 五、环境变量管理

#### 13. EnvironmentVariablePlugin - 环境变量诊断和清理

**核心功能:**

```csharp
[CleanerPlugin(
    Id = "env-variables",
    Name = "环境变量诊断",
    Description = "检测和修复环境变量问题",
    Category = "开发环境")]
public class EnvironmentVariablePlugin : BaseCleanerPlugin
{
    public override async Task<ScanResult> ScanAsync(...)
    {
        var diagnostics = new List<EnvironmentDiagnostic>();
        
        // 1. 检测 PATH 变量
        diagnostics.AddRange(await DiagnosePathVariableAsync());
        
        // 2. 检测重复的环境变量
        diagnostics.AddRange(await DetectDuplicateVariablesAsync());
        
        // 3. 检测无效的路径
        diagnostics.AddRange(await DetectInvalidPathsAsync());
        
        // 4. 检测冲突的版本
        diagnostics.AddRange(await DetectVersionConflictsAsync());
        
        return new ScanResult
        {
            Diagnostics = diagnostics
        };
    }
    
    private async Task<List<EnvironmentDiagnostic>> DiagnosePathVariableAsync()
    {
        var diagnostics = new List<EnvironmentDiagnostic>();
        var pathVar = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User);
        var paths = pathVar?.Split(';') ?? Array.Empty<string>();
        
        // 检测重复路径
        var duplicates = paths.GroupBy(p => p.ToLower())
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);
            
        foreach (var dup in duplicates)
        {
            diagnostics.Add(new EnvironmentDiagnostic
            {
                Level = DiagnosticLevel.Warning,
                Category = "PATH 变量",
                Message = $"检测到重复的 PATH 条目: {dup}",
                Suggestion = "移除重复的 PATH 条目",
                FixAction = () => RemoveDuplicatePath(dup)
            });
        }
        
        // 检测不存在的路径
        foreach (var path in paths)
        {
            if (!string.IsNullOrWhiteSpace(path) && !Directory.Exists(path))
            {
                diagnostics.Add(new EnvironmentDiagnostic
                {
                    Level = DiagnosticLevel.Warning,
                    Category = "PATH 变量",
                    Message = $"PATH 中包含不存在的路径: {path}",
                    Suggestion = "移除无效的 PATH 条目",
                    FixAction = () => RemoveInvalidPath(path)
                });
            }
        }
        
        // 检测 PATH 顺序问题
        var pythonPaths = paths.Where(p => p.Contains("Python", StringComparison.OrdinalIgnoreCase)).ToList();
        if (pythonPaths.Count > 1)
        {
            diagnostics.Add(new EnvironmentDiagnostic
            {
                Level = DiagnosticLevel.Info,
                Category = "PATH 顺序",
                Message = $"检测到多个 Python 路径，当前优先级: {pythonPaths[0]}",
                Suggestion = "确认 Python 版本优先级是否正确"
            });
        }
        
        return diagnostics;
    }
    
    private async Task<List<EnvironmentDiagnostic>> DetectVersionConflictsAsync()
    {
        var diagnostics = new List<EnvironmentDiagnostic>();
        
        // 检测 Java 版本冲突
        var javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
        var javaInPath = FindInPath("java.exe");
        
        if (!string.IsNullOrEmpty(javaHome) && javaInPath.Any())
        {
            var javaHomeVersion = await GetJavaVersion(Path.Combine(javaHome, "bin", "java.exe"));
            var pathVersion = await GetJavaVersion(javaInPath.First());
            
            if (javaHomeVersion != pathVersion)
            {
                diagnostics.Add(new EnvironmentDiagnostic
                {
                    Level = DiagnosticLevel.Warning,
                    Category = "版本冲突",
                    Message = $"JAVA_HOME 指向 {javaHomeVersion}，但 PATH 中的 java 是 {pathVersion}",
                    Suggestion = "统一 JAVA_HOME 和 PATH 中的 Java 版本"
                });
            }
        }
        
        // 类似检测 Python, Node.js, .NET 等
        
        return diagnostics;
    }
}
```

---

## 🎨 UI 设计

### 开发环境清理页面

```
┌─────────────────────────────────────────────────┐
│  💻 开发环境清理                                │
├─────────────────────────────────────────────────┤
│                                                 │
│  📊 环境诊断                                    │
│  ┌─────────────────────────────────────────┐   │
│  │ ⚠️  检测到 3 个问题                      │   │
│  │                                         │   │
│  │ [警告] PATH 变量                        │   │
│  │ • 检测到重复的 PATH 条目                │   │
│  │   C:\Python39\                          │   │
│  │   [修复]                                │   │
│  │                                         │   │
│  │ [警告] Java 版本冲突                    │   │
│  │ • JAVA_HOME 指向 JDK 11                 │   │
│  │ • PATH 中的 java 是 JDK 17              │   │
│  │   [修复]                                │   │
│  │                                         │   │
│  │ [信息] .NET SDK 版本                    │   │
│  │ • 检测到 8 个 SDK 版本                  │   │
│  │ • 建议清理旧版本                        │   │
│  │   [查看详情]                            │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
│  🗂️ 编程语言环境                                │
│  ┌─────────────────────────────────────────┐   │
│  │ ☑ .NET 开发环境          ~5GB          │   │
│  │   ☑ NuGet 包缓存         ~3GB          │   │
│  │   ☑ MSBuild 缓存         ~500MB        │   │
│  │   ☐ 项目输出 (bin/obj)   ~1.5GB        │   │
│  │                                         │   │
│  │ ☑ Node.js 环境           ~8GB          │   │
│  │   ☑ npm 缓存             ~2GB          │   │
│  │   ☐ node_modules (全局)  ~6GB          │   │
│  │                                         │   │
│  │ ☐ Python 环境            ~2GB          │   │
│  │ ☐ Java 环境              ~3GB          │   │
│  │ ☐ C/C++ 环境             ~1GB          │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
│  🔧 IDE 环境                                    │
│  ┌─────────────────────────────────────────┐   │
│  │ ☑ Visual Studio          ~2GB          │   │
│  │ ☑ VS Code                ~500MB        │   │
│  │ ☐ JetBrains IDEs         ~3GB          │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
│  🗄️ 数据库环境                                  │
│  ┌─────────────────────────────────────────┐   │
│  │ ☐ SQL Server             ~5GB          │   │
│  │ ☐ MySQL                  ~2GB          │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
│  🐳 容器和虚拟化                                │
│  ┌─────────────────────────────────────────┐   │
│  │ ☑ Docker                 ~20GB         │   │
│  │   ☑ 悬空镜像             ~10GB         │   │
│  │   ☑ 停止的容器           ~5GB          │   │
│  │   ☑ 未使用的卷           ~5GB          │   │
│  │                                         │   │
│  │ ☐ WSL                    ~2GB          │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
│  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━  │
│  预计可释放空间: ~48 GB                         │
│  [开始扫描]  [修复环境问题]  [导出诊断报告]    │
│                                                 │
└─────────────────────────────────────────────────┘
```

---

## 🔑 核心数据模型

### EnvironmentDiagnostic.cs

```csharp
namespace CleanTools.SDK.Models;

/// <summary>
/// 环境诊断结果
/// </summary>
public class EnvironmentDiagnostic
{
    /// <summary>
    /// 诊断级别
    /// </summary>
    public DiagnosticLevel Level { get; set; }
    
    /// <summary>
    /// 分类
    /// </summary>
    public string Category { get; set; } = string.Empty;
    
    /// <summary>
    /// 问题描述
    /// </summary>
    public string Message { get; set; } = string.Empty;
    
    /// <summary>
    /// 建议操作
    /// </summary>
    public string Suggestion { get; set; } = string.Empty;
    
    /// <summary>
    /// 修复操作
    /// </summary>
    public Action? FixAction { get; set; }
    
    /// <summary>
    /// 详细信息
    /// </summary>
    public Dictionary<string, string> Details { get; set; } = new();
}

public enum DiagnosticLevel
{
    Info,       // 信息
    Warning,    // 警告
    Error       // 错误
}
```

---

## 📈 实现优先级

### 第一阶段 (基础)
1. ✅ DotNetPlugin
2. ✅ NodeJsPlugin
3. ✅ EnvironmentVariablePlugin (诊断)

### 第二阶段 (IDE)
4. VisualStudioPlugin
5. VSCodePlugin (增强)
6. JetBrainsPlugin

### 第三阶段 (数据库)
7. SqlServerPlugin
8. MySqlPlugin

### 第四阶段 (容器)
9. DockerPlugin
10. WSLPlugin

### 第五阶段 (更多语言)
11. PythonPlugin
12. JavaPlugin
13. CppPlugin

---

**最后更新**: 2025-11-26
