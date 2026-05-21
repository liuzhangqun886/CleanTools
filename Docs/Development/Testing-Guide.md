# 测试指南

> 版本: v1.0.0 | 最后更新: 2025-11-26

## 📋 概述

CleanTools 使用 MSTest 框架进行单元测试，确保代码质量和功能正确性。

---

## 🎯 测试结构

```
tests/
└── CleanTools.Core.Tests/
    ├── Cleaners/
    │   ├── CleanerModuleTestBase.cs          # 测试基类
    │   ├── WindowsTempCleanerTests.cs        # Windows 临时文件测试
    │   ├── RecycleBinCleanerTests.cs         # 回收站测试
    │   ├── ChromeCleanerTests.cs             # Chrome 测试
    │   └── CleanerModuleManagerTests.cs      # 模块管理器测试
    │
    └── Services/
        ├── SmartScanServiceTests.cs          # 智能扫描测试
        └── HybridDeleteServiceTests.cs       # 删除服务测试
```

---

## 🚀 运行测试

### 方式 1: 使用 PowerShell 脚本

```powershell
cd tests
.\RunTests.ps1
```

### 方式 2: 使用 dotnet CLI

```bash
# 运行所有测试
dotnet test

# 运行特定项目的测试
dotnet test tests/CleanTools.Core.Tests/CleanTools.Core.Tests.csproj

# 运行特定测试类
dotnet test --filter "FullyQualifiedName~WindowsTempCleanerTests"

# 运行特定测试方法
dotnet test --filter "FullyQualifiedName~WindowsTempCleanerTests.Test_ModuleId_ShouldBeCorrect"

# 详细输出
dotnet test --logger "console;verbosity=detailed"

# 生成代码覆盖率
dotnet test --collect:"XPlat Code Coverage"
```

### 方式 3: 使用 Visual Studio

1. 打开测试资源管理器（Test Explorer）
2. 点击"运行所有测试"按钮
3. 查看测试结果

---

## 📝 测试类型

### 1. 清理模块测试

#### 测试基类

所有清理模块测试都继承自 `CleanerModuleTestBase<T>`：

```csharp
[TestClass]
public class WindowsTempCleanerTests : CleanerModuleTestBase<WindowsTempCleaner>
{
    protected override WindowsTempCleaner CreateModule(ILogger<WindowsTempCleaner> logger)
    {
        return new WindowsTempCleaner(logger);
    }

    // 自定义测试...
}
```

#### 基础测试（自动继承）

- ✅ 模块信息验证
- ✅ 启用/禁用功能
- ✅ 扫描不抛异常
- ✅ 清理空列表不抛异常

#### 自定义测试

```csharp
[TestMethod]
public async Task Test_Scan_ShouldFindTempDirectories()
{
    // Arrange
    var options = new ScanOptions
    {
        ScanMode = ScanMode.Quick  // 只包含通用参数
    };

    // Act
    var result = await Plugin.ScanAsync(options);

    // Assert
    Assert.IsNotNull(result);
    Assert.IsTrue(result.Success);
    Assert.IsNotNull(result.Groups);
}
```

#### 测试插件对 ScanOptions 的响应（推荐）

根据 ADR-001，插件应该根据 `ScanMode` 调整行为：

```csharp
[TestMethod]
public async Task Test_QuickScan_ShouldReturnLessItemsThanDeepScan()
{
    // Arrange
    var quickOptions = new ScanOptions { ScanMode = ScanMode.Quick };
    var deepOptions = new ScanOptions { ScanMode = ScanMode.Deep };

    // Act
    var quickResult = await Plugin.ScanAsync(quickOptions);
    var deepResult = await Plugin.ScanAsync(deepOptions);

    // Assert
    Assert.IsTrue(quickResult.Success);
    Assert.IsTrue(deepResult.Success);
    
    // 深度扫描应该找到更多项
    var quickItemCount = quickResult.Groups.Sum(g => g.Items.Count);
    var deepItemCount = deepResult.Groups.Sum(g => g.Items.Count);
    Assert.IsTrue(deepItemCount >= quickItemCount);
}

[TestMethod]
public async Task Test_MinFileSize_ShouldFilterSmallFiles()
{
    // Arrange
    var options = new ScanOptions 
    { 
        MinFileSize = 1024 * 1024  // 1MB
    };

    // Act
    var result = await Plugin.ScanAsync(options);

    // Assert
    var allItems = result.Groups.SelectMany(g => g.Items);
    Assert.IsTrue(allItems.All(item => item.Size >= options.MinFileSize));
}
```

### 2. 服务测试

#### 智能扫描服务测试

```csharp
[TestMethod]
public async Task Test_SmartScan_ShouldReportProgress()
{
    // Arrange
    var software = new SoftwareInfo { Name = "Test" };
    var progress = new Progress<ScanProgress>(p => { });

    // Act
    var result = await _service.SmartScanAsync(software, progress);

    // Assert
    Assert.IsNotNull(result);
}
```

#### 删除服务测试

```csharp
[TestMethod]
public async Task Test_Delete_WithMultipleFiles_ShouldSucceed()
{
    // Arrange
    var files = CreateTestFiles(10);
    var options = new DeleteOptions();

    // Act
    var result = await _service.DeleteAsync(files, options);

    // Assert
    Assert.AreEqual(10, result.TotalCount);
}
```

### 3. 集成测试

#### 模块管理器测试

```csharp
[TestMethod]
public async Task Test_ScanAllAsync_ShouldScanAllEnabledModules()
{
    // Arrange
    var options = new ScanOptions();

    // Act
    var results = await _manager.ScanAllAsync(options);

    // Assert
    Assert.IsTrue(results.Count > 0);
}
```

---

## ⚠️ 注意事项

### 1. 危险测试

某些测试会执行实际的清理操作，使用 `[Ignore]` 标记：

```csharp
[TestMethod]
[Ignore("此测试会清空回收站，仅在需要时手动运行")]
public async Task Test_Clean_ShouldEmptyRecycleBin()
{
    // 警告：此测试会清空回收站！
}
```

**运行危险测试前请确保：**
- ✅ 已备份重要数据
- ✅ 了解测试的影响
- ✅ 在测试环境中运行

### 2. 环境依赖

某些测试依赖于系统环境：

```csharp
if (!Directory.Exists(chromePath))
{
    Assert.Inconclusive("Chrome 未安装，跳过测试");
    return;
}
```

### 3. 测试数据清理

使用 `[TestCleanup]` 清理测试数据：

```csharp
[TestCleanup]
public void Cleanup()
{
    foreach (var file in _testFiles)
    {
        if (File.Exists(file))
            File.Delete(file);
    }
}
```

---

## 📊 测试覆盖率

### 查看覆盖率报告

```bash
# 生成覆盖率
dotnet test --collect:"XPlat Code Coverage"

# 安装 ReportGenerator
dotnet tool install -g dotnet-reportgenerator-globaltool

# 生成 HTML 报告
reportgenerator `
    -reports:"**/coverage.cobertura.xml" `
    -targetdir:"coveragereport" `
    -reporttypes:Html

# 打开报告
start coveragereport/index.html
```

### 目标覆盖率

| 类别 | 目标 | 当前 |
|------|------|------|
| **清理模块** | 80% | - |
| **核心服务** | 85% | - |
| **工具类** | 90% | - |
| **总体** | 80% | - |

---

## 🔧 Mock 使用

### Mock Logger

```csharp
var mockLogger = new Mock<ILogger<MyService>>();
var service = new MyService(mockLogger.Object);
```

### Mock 服务

```csharp
var mockEverything = new Mock<IEverythingService>();
mockEverything
    .Setup(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync(new List<SearchResult>());
```

### 验证调用

```csharp
mockLogger.Verify(
    x => x.LogInformation(It.IsAny<string>(), It.IsAny<object[]>()),
    Times.AtLeastOnce());
```

---

## 📝 测试命名规范

### 测试类命名

```
{ClassName}Tests
例如: WindowsTempCleanerTests
```

### 测试方法命名

```
Test_{MethodName}_{Scenario}_Should{ExpectedResult}

例如:
- Test_Scan_WithValidOptions_ShouldReturnItems
- Test_Clean_WithEmptyList_ShouldNotThrowException
- Test_ModuleId_ShouldBeCorrect
```

---

## 🎯 测试最佳实践

### 1. AAA 模式

```csharp
[TestMethod]
public async Task Test_Example()
{
    // Arrange - 准备测试数据
    var options = new ScanOptions();

    // Act - 执行测试
    var result = await Module.ScanAsync(options);

    // Assert - 验证结果
    Assert.IsNotNull(result);
}
```

### 2. 一个测试一个断言（推荐）

```csharp
// ✅ 好
[TestMethod]
public void Test_ModuleId_ShouldBeCorrect()
{
    Assert.AreEqual("windows-temp", Module.Id);
}

[TestMethod]
public void Test_ModuleName_ShouldBeCorrect()
{
    Assert.AreEqual("Windows 临时文件", Module.Name);
}

// ❌ 不推荐（但有时可以接受）
[TestMethod]
public void Test_ModuleProperties_ShouldBeCorrect()
{
    Assert.AreEqual("windows-temp", Module.Id);
    Assert.AreEqual("Windows 临时文件", Module.Name);
    Assert.AreEqual("系统清理", Module.Category);
}
```

### 3. 使用有意义的断言消息

```csharp
Assert.IsTrue(result.Items.Count > 0, "应该至少找到一个清理项");
Assert.IsFalse(File.Exists(testFile), $"文件应该被删除: {testFile}");
```

### 4. 测试边界条件

```csharp
// 空输入
Test_WithEmptyList_ShouldReturnZero()

// 单个元素
Test_WithSingleItem_ShouldWork()

// 大量元素
Test_WithLargeNumberOfItems_ShouldSucceed()

// 无效输入
Test_WithInvalidInput_ShouldThrowException()
```

---

## 📈 持续集成

### GitHub Actions 配置示例

```yaml
name: Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: windows-latest
    
    steps:
    - uses: actions/checkout@v2
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v1
      with:
        dotnet-version: 8.0.x
    
    - name: Restore dependencies
      run: dotnet restore
    
    - name: Build
      run: dotnet build --no-restore
    
    - name: Test
      run: dotnet test --no-build --verbosity normal --collect:"XPlat Code Coverage"
    
    - name: Upload coverage
      uses: codecov/codecov-action@v2
```

---

## 🐛 调试测试

### Visual Studio

1. 在测试方法上设置断点
2. 右键测试 → "调试测试"
3. 使用调试工具查看变量

### 输出调试信息

```csharp
[TestMethod]
public async Task Test_Example()
{
    var result = await Module.ScanAsync(options);
    
    Console.WriteLine($"找到 {result.Items.Count} 个项目");
    foreach (var item in result.Items)
    {
        Console.WriteLine($"  - {item.Path}: {item.Size} 字节");
    }
}
```

---

**最后更新**: 2025-11-26
