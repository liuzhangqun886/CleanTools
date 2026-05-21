#!/usr/bin/env pwsh
# 运行 CleanTools UI 并捕获错误

Write-Host "正在启动 CleanTools UI..." -ForegroundColor Cyan
Write-Host ""

$exePath = ".\src\CleanTools.UI\bin\Debug\net8.0-windows\CleanTools.UI.exe"

if (-not (Test-Path $exePath)) {
    Write-Host "错误: 找不到可执行文件" -ForegroundColor Red
    Write-Host "路径: $exePath" -ForegroundColor Yellow
    exit 1
}

try {
    # 启动进程并等待
    $process = Start-Process -FilePath $exePath -PassThru -Wait
    
    Write-Host ""
    Write-Host "应用程序已退出，退出代码: $($process.ExitCode)" -ForegroundColor $(if ($process.ExitCode -eq 0) { "Green" } else { "Red" })
    
    if ($process.ExitCode -ne 0) {
        Write-Host ""
        Write-Host "应用程序异常退出。请查看上面的错误信息。" -ForegroundColor Yellow
    }
}
catch {
    Write-Host ""
    Write-Host "启动失败: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host $_.Exception.StackTrace -ForegroundColor DarkGray
}

Write-Host ""
Write-Host "按任意键继续..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
