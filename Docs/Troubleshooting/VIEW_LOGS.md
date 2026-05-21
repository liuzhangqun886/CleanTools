# 📝 查看调试日志

## 运行应用并扫描

```powershell
.\RunUI.bat
```

1. 启动应用
2. 点击"开始扫描"
3. 等待扫描完成（即使假死也要等）
4. 关闭应用

## 查看日志文件

日志文件位置：
```
src\CleanTools.UI\bin\Debug\net8.0-windows\logs\
```

最新的日志文件通常是：
```
CleanTools-YYYYMMDD.log
```

## 关键日志标记

查找这些日志来定位假死位置：

### 1. 扫描开始
```
=== ScanViewModel: 开始扫描流程
=== ScanViewModel: UI 状态已重置
=== ScanViewModel: 调用 ScanAllAsync
```

### 2. WindowsTempCleaner 执行
```
=== 开始扫描 Windows Temp
=== 准备调用 Everything，查询: path:"..."
=== 进度已报告，开始 Task.Run
=== Task.Run 内部开始
=== 调用 Everything.SearchAsync
=== Everything.SearchAsync 返回
=== Windows Temp 找到 XXX 个文件
=== Task.Run 内部结束
=== Task.Run 完成
=== 已添加到主列表
=== Windows Temp 扫描完全完成
```

### 3. 扫描完成
```
=== ScanViewModel: ScanAllAsync 返回
```

## 分析假死位置

### 场景 A: 卡在 Everything 调用
```
=== 调用 Everything.SearchAsync
[长时间没有下一条日志]
=== Everything.SearchAsync 返回
```
**说明**: Everything Native 调用很慢

### 场景 B: 卡在结果处理
```
=== Everything.SearchAsync 返回
[长时间没有下一条日志]
=== Windows Temp 找到 XXX 个文件
```
**说明**: foreach 循环处理结果很慢

### 场景 C: 卡在 Task.Run 等待
```
=== 进度已报告，开始 Task.Run
[长时间没有下一条日志]
=== Task.Run 内部开始
```
**说明**: Task.Run 调度延迟

### 场景 D: 卡在进度报告
```
=== 进度已报告，开始 Task.Run
[立即假死，但日志继续输出]
```
**说明**: Progress.Report 阻塞了 UI

## 快速查看命令

### PowerShell
```powershell
# 查看最新日志
Get-Content (Get-ChildItem src\CleanTools.UI\bin\Debug\net8.0-windows\logs\*.log | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName -Tail 100

# 只看关键日志
Get-Content (Get-ChildItem src\CleanTools.UI\bin\Debug\net8.0-windows\logs\*.log | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName | Select-String "==="

# 实时查看（运行中）
Get-Content (Get-ChildItem src\CleanTools.UI\bin\Debug\net8.0-windows\logs\*.log | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName -Wait
```

### 命令行
```cmd
# 查看最新日志
type src\CleanTools.UI\bin\Debug\net8.0-windows\logs\CleanTools-*.log | findstr "==="
```

## 预期时间线

**正常情况**（无假死）:
```
00:00.000 - 开始扫描
00:00.050 - 调用 Everything
00:00.100 - Everything 返回
00:00.200 - 处理完成
00:00.250 - 扫描完成
```

**异常情况**（假死）:
```
00:00.000 - 开始扫描
00:00.050 - 调用 Everything
[假死 5-10 秒]
00:10.000 - Everything 返回
00:10.100 - 扫描完成
```

## 下一步

根据日志结果，我们可以：
1. 确定假死的确切位置
2. 针对性优化该部分代码
3. 考虑降级方案或限制

**请运行测试后，将日志中的 === 标记的行发给我！**
