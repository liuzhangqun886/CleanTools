# 插件开发最佳实践

> 版本: v1.0.0 | 日期: 2025-11-29

## 🎯 核心原则

### 1. 安全第一

```csharp
// ✅ 好 - 检查文件是否存在
if (File.Exists(filePath))
{
    try
    {
        File.Delete(filePath);
    }
    catch (UnauthorizedAccessException)
    {
        Logger.LogWarning($"无权限删除: {filePath}");
        // 继续处理其他文件
    }
}

// ❌ 差 - 直接删除，不检查
File.Delete(filePath);
```

### 2. 性能优先

```csharp
// ✅ 好 - 异步操作，支持并行处理
public override async Task<ScanResult> ScanAsync(...)
{
    var tasks = directories.Select(async dir => 
        await ScanDirectoryAsync(dir));
    await Task.WhenAll(tasks);
}

// ❌ 差 - 同步阻塞操作
foreach (var dir in directories)
{
    ScanDirectory(dir); // 很慢
}
```

### 3. 用户友好

```csharp
// ✅ 好 - 清晰的日志和错误信息
Logger.LogInformation("开始扫描 WeChat 缓存...");
Logger.LogError(ex, $"扫描失败: {ex.Message}");

// ❌ 差 - 模糊的错误信息
Logger.LogError("Error");
```

---

## 📋 编码规范

### 命名约定

```csharp
// ✅ 好 - 清晰的命名
public class WeChatCleaner : BaseCleanerPlugin { }
private async Task ScanCacheDirectoryAsync(string path) { }
private const string WECHAT_APPDATA_NAME = "Tencent";

// ❌ 差 - 模糊的命名
public class Cleaner1 : BaseCleanerPlugin { }
private async Task Scan(string p) { }
private const string NAME = "Tencent";
```

### 代码组织

```csharp
public class WeChatCleaner : BaseCleanerPlugin
{
    // 1. 常量
    private const string APPDATA_NAME = "Tencent";
    private readonly string[] CACHE_PATHS = new[] { "Cache", "Temp" };

    // 2. 字段
    private ILogger _logger;

    // 3. 构造函数
    public WeChatCleaner(IPluginContext context) : base(context) { }

    // 4. 公共方法
    public override async Task<ScanResult> ScanAsync(...) { }
    public override async Task<CleanResult> CleanAsync(...) { }

    // 5. 私有方法
    private async Task ScanDirectoryAsync(string path) { }
    private bool IsValidCacheFile(string filePath) { }
}
```

### 方法长度

```csharp
// ✅ 好 - 方法短小精悍（< 50 行）
public override async Task<ScanResult> ScanAsync(...)
{
    var result = new ScanResult();
    var appDataPath = GetAppDataPath("Tencent");
    
    if (!Directory.Exists(appDataPath))
        return result;

    foreach (var cachePath in CACHE_PATHS)
    {
        var fullPath = Path.Combine(appDataPath, cachePath);
        await ScanDirectoryAsync(fullPath, result);
    }

    return result;
}

// ❌ 差 - 方法太长（> 100 行）
public override async Task<ScanResult> ScanAsync(...)
{
    // 100+ 行代码...
}
```

---

## 🛡️ 错误处理

### 异常捕获

```csharp
// ✅ 好 - 捕获具体异常
try
{
    File.Delete(filePath);
}
catch (UnauthorizedAccessException ex)
{
    Logger.LogWarning($"无权限: {filePath}");
}
catch (FileNotFoundException ex)
{
    Logger.LogDebug($"文件不存在: {filePath}");
}
catch (Exception ex)
{
    Logger.LogError(ex, "未预期的错误");
}

// ❌ 差 - 捕获所有异常
try
{
    File.Delete(filePath);
}
catch (Exception ex)
{
    // 隐藏错误信息
}
```

### 取消操作

```csharp
// ✅ 好 - 支持取消
public override async Task<ScanResult> ScanAsync(
    CancellationToken cancellationToken = default)
{
    foreach (var file in files)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await ProcessFileAsync(file);
    }
}

// ❌ 差 - 不支持取消
public override async Task<ScanResult> ScanAsync(...)
{
    foreach (var file in files)
    {
        await ProcessFileAsync(file); // 无法取消
    }
}
```

---

## 📊 性能优化

### 批量操作

```csharp
// ✅ 好 - 批量删除
var filesToDelete = items.Where(x => x.Size < 100MB).ToList();
Parallel.ForEach(filesToDelete, new ParallelOptions 
{ 
    MaxDegreeOfParallelism = Environment.ProcessorCount 
}, file =>
{
    try { File.Delete(file.Path); }
    catch { /* 处理异常 */ }
});

// ❌ 差 - 逐个删除
foreach (var file in items)
{
    File.Delete(file.Path); // 很慢
}
```

### 内存管理

```csharp
// ✅ 好 - 及时释放资源
using (var reader = new StreamReader(filePath))
{
    var content = await reader.ReadToEndAsync();
    // 处理内容
} // 自动释放

// ❌ 差 - 资源泄漏
var reader = new StreamReader(filePath);
var content = await reader.ReadToEndAsync();
// 忘记释放
```

### 缓存优化

```csharp
// ✅ 好 - 缓存目录信息
private readonly Dictionary<string, DirectoryInfo> _directoryCache = new();

private DirectoryInfo GetDirectoryInfo(string path)
{
    if (!_directoryCache.ContainsKey(path))
    {
        _directoryCache[path] = new DirectoryInfo(path);
    }
    return _directoryCache[path];
}

// ❌ 差 - 重复创建对象
foreach (var path in paths)
{
    var info = new DirectoryInfo(path); // 重复创建
}
```

---

## 📝 日志记录

### 日志级别

```csharp
// Debug - 开发调试信息
Logger.LogDebug($"处理文件: {filePath}");

// Information - 重要信息
Logger.LogInformation("扫描完成");

// Warning - 警告信息
Logger.LogWarning($"跳过文件: {filePath}");

// Error - 错误信息
Logger.LogError(ex, "扫描失败");
```

### 结构化日志

```csharp
// ✅ 好 - 结构化信息
Logger.LogInformation($"扫描完成: 文件数={fileCount}, 总大小={totalSize}");

// ❌ 差 - 模糊信息
Logger.LogInformation("Done");
```

---

## 🧪 测试

### 单元测试

```csharp
[TestClass]
public class WeChatCleanerTests
{
    private WeChatCleaner _cleaner;
    private MockPluginContext _context;

    [TestInitialize]
    public void Setup()
    {
        _context = new MockPluginContext();
        _cleaner = new WeChatCleaner(_context);
    }

    [TestMethod]
    public async Task ScanAsync_WithValidPath_ShouldReturnItems()
    {
        // Arrange
        var testPath = Path.Combine(Path.GetTempPath(), "TestWeChat");
        Directory.CreateDirectory(testPath);
        File.WriteAllText(Path.Combine(testPath, "cache.tmp"), "test");

        // Act
        var result = await _cleaner.ScanAsync();

        // Assert
        Assert.IsTrue(result.FileCount > 0);
        Assert.IsTrue(result.TotalSize > 0);

        // Cleanup
        Directory.Delete(testPath, true);
    }

    [TestMethod]
    public async Task CleanAsync_ShouldDeleteFiles()
    {
        // Arrange
        var items = new List<CleanItem>
        {
            new CleanItem { Path = "test.tmp", Size = 100 }
        };

        // Act
        var result = await _cleaner.CleanAsync(items, new CleanOptions());

        // Assert
        Assert.AreEqual(1, result.SuccessCount);
    }

    [TestMethod]
    [ExpectedException(typeof(OperationCanceledException))]
    public async Task ScanAsync_WithCancellation_ShouldThrow()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        await _cleaner.ScanAsync(cts.Token);
    }
}
```

---

## 📦 打包和发布

### plugin.json 检查清单

```json
{
  "id": "unique-id",                    // ✅ 唯一标识
  "name": "插件名称",                    // ✅ 清晰的名称
  "version": "1.0.0",                   // ✅ 语义版本
  "author": "作者名称",                  // ✅ 作者信息
  "description": "详细描述",             // ✅ 完整描述
  "category": "分类",                    // ✅ 正确分类
  "entryPoint": "完整命名空间",          // ✅ 正确的入口点
  "dependencies": ["CleanTools.SDK >= 1.0.0"],  // ✅ 依赖声明
  "permissions": ["FileSystem.Read"],   // ✅ 权限声明
  "homepage": "https://...",            // ✅ 项目主页
  "license": "MIT",                     // ✅ 许可证
  "minCleanToolsVersion": "1.0.0"       // ✅ 最小版本
}
```

### README.md 检查清单

```markdown
# 插件名称

- [ ] 简短描述
- [ ] 功能列表
- [ ] 安装说明
- [ ] 使用示例
- [ ] 配置选项
- [ ] 常见问题
- [ ] 许可证信息
- [ ] 作者信息
```

---

## 🚀 发布前检查

- [ ] 代码通过 StyleCop 检查
- [ ] 所有公共方法都有 XML 注释
- [ ] 单元测试覆盖率 > 80%
- [ ] 没有硬编码的路径
- [ ] 支持取消操作
- [ ] 正确的错误处理
- [ ] plugin.json 完整
- [ ] README.md 完整
- [ ] 在本地测试通过
- [ ] 版本号正确

---

## 📚 参考资源

- [API 参考](./API-Reference.md)
- [快速开始](./Quick-Start.md)
- [开发指南](./Plugin-Development-Guide.md)

---

**机帅不出BUG！** 💪
