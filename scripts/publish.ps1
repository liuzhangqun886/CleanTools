#Requires -Version 5.1
<#
.SYNOPSIS
    CleanTools 发布脚本
.PARAMETER Mode
    发布模式: all(默认), portable, netreq
.PARAMETER Platform
    目标平台: x64(默认), arm64, all
.PARAMETER CreateSfx
    创建自解压包（需要 7-Zip）
.EXAMPLE
    .\publish.ps1 -Mode portable -Platform x64
#>

param(
    [ValidateSet("all", "portable", "netreq")]
    [string]$Mode = "all",

    [ValidateSet("x64", "arm64", "all")]
    [string]$Platform = "x64",

    [switch]$CreateSfx
)

# 设置控制台编码（必须在 param 之后）
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8
chcp 65001 | Out-Null

$ErrorActionPreference = "Stop"

# 路径配置
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectRoot = Split-Path -Parent $ScriptDir
$SrcDir = Join-Path $ProjectRoot "src"
$UIProject = Join-Path $SrcDir "CleanTools.UI\CleanTools.UI.csproj"
$PublishRoot = Join-Path $ProjectRoot "publish"
$LibsDir = Join-Path $ProjectRoot "libs"

# 检查项目文件
if (-not (Test-Path $UIProject)) {
    Write-Host "[ERROR] Project file not found: $UIProject" -ForegroundColor Red
    exit 1
}

# 读取版本号
function Get-Version {
    $propsFile = Join-Path $ProjectRoot "Directory.Build.props"
    if (Test-Path $propsFile) {
        $content = Get-Content $propsFile -Raw -Encoding UTF8
        if ($content -match '<Version>([^<]+)</Version>') {
            return $matches[1]
        }
    }
    return "1.0.0"
}

$Version = Get-Version
Write-Host "========================================"
Write-Host "  CleanTools Publish Script v$Version"
Write-Host "========================================"
Write-Host ""

# 确定目标平台
$Platforms = @()
if ($Platform -eq "all") {
    $Platforms = @("win-x64", "win-arm64")
} elseif ($Platform -eq "x64") {
    $Platforms = @("win-x64")
} else {
    $Platforms = @("win-arm64")
}

# 确定发布模式
$Modes = @()
if ($Mode -eq "all") {
    $Modes = @("portable", "netreq")
} else {
    $Modes = @($Mode)
}

# 清理发布目录
Write-Host "[1/6] Cleaning publish directory..." -ForegroundColor Yellow
if (Test-Path $PublishRoot) {
    Remove-Item $PublishRoot -Recurse -Force -ErrorAction SilentlyContinue
}
New-Item -ItemType Directory -Path $PublishRoot -Force | Out-Null

# 发布函数
function Publish-App {
    param(
        [string]$RuntimeId,
        [string]$PublishMode
    )

    $isSelfContained = $PublishMode -eq "portable"
    $outputName = "CleanTools-v$Version-$RuntimeId"
    if ($isSelfContained) {
        $outputName += "-portable"
    } else {
        $outputName += "-netreq"
    }

    $outputDir = Join-Path $PublishRoot $outputName

    Write-Host "  Publishing: $outputName" -ForegroundColor White

    # dotnet publish
    if ($isSelfContained) {
        $result = & dotnet publish $UIProject -c Release -r $RuntimeId -o $outputDir --self-contained true -p:PublishTrimmed=false --nologo 2>&1
    } else {
        $result = & dotnet publish $UIProject -c Release -r $RuntimeId -o $outputDir --self-contained false --nologo 2>&1
    }

    if ($LASTEXITCODE -ne 0) {
        Write-Host "    [FAILED] dotnet publish error:" -ForegroundColor Red
        $result | ForEach-Object { Write-Host "    $_" -ForegroundColor DarkRed }
        return $null
    }

    # 复制 Everything 便携版
    $everythingDir = Join-Path $outputDir "tools\Everything"
    New-Item -ItemType Directory -Path $everythingDir -Force | Out-Null

    $everythingSource = Join-Path $LibsDir "Everything-1.4.1.1032.x64"
    if (Test-Path "$everythingSource\Everything.exe") {
        Copy-Item "$everythingSource\Everything.exe" $everythingDir -Force
        Copy-Item "$everythingSource\Everything.lng" $everythingDir -Force -ErrorAction SilentlyContinue
    }

    # 复制 Everything64.dll
    $everything64 = Join-Path $LibsDir "Everything64.dll"
    if (Test-Path $everything64) {
        Copy-Item $everything64 $outputDir -Force
    }

    # 创建 data 目录并复制数据库
    $dataDir = Join-Path $outputDir "data"
    New-Item -ItemType Directory -Path $dataDir -Force | Out-Null
    $dbSource = Join-Path $ProjectRoot "data\FileTypes.db"
    if (Test-Path $dbSource) {
        Copy-Item $dbSource $dataDir -Force
    }

    # 复制内置插件
    $pluginsDir = Join-Path $outputDir "plugins"

    # 插件配置列表: 名称, 目录名, 框架
    $pluginConfigs = @(
        @{ Name = "RogueSoftware"; Framework = "net8.0-windows"; ExtraDlls = @("System.Data.SQLite.dll") },
        @{ Name = "CustomDirectory"; Framework = "net8.0"; ExtraDlls = @() },
        @{ Name = "Browser"; Framework = "net8.0"; ExtraDlls = @() },
        @{ Name = "Windows"; Framework = "net8.0-windows"; ExtraDlls = @() },
        @{ Name = "RecycleBin"; Framework = "net8.0"; ExtraDlls = @() },
        @{ Name = "LargeFiles"; Framework = "net8.0"; ExtraDlls = @() }
    )

    foreach ($plugin in $pluginConfigs) {
        $pluginName = $plugin.Name
        $pluginDir = Join-Path $pluginsDir $pluginName
        New-Item -ItemType Directory -Path $pluginDir -Force | Out-Null

        $pluginSource = Join-Path $SrcDir "Plugins\CleanTools.Plugin.$pluginName\bin\Release\$($plugin.Framework)"
        $pluginDll = "$pluginSource\CleanTools.Plugin.$pluginName.dll"

        if (Test-Path $pluginDll) {
            Copy-Item $pluginDll $pluginDir -Force

            # 复制额外依赖
            foreach ($extraDll in $plugin.ExtraDlls) {
                $extraPath = Join-Path $pluginSource $extraDll
                if (Test-Path $extraPath) {
                    Copy-Item $extraPath $pluginDir -Force
                }
            }

            # 复制 plugin.json
            $pluginJson = Join-Path $SrcDir "Plugins\CleanTools.Plugin.$pluginName\plugin.json"
            if (Test-Path $pluginJson) {
                Copy-Item $pluginJson $pluginDir -Force
            }

            # 复制 rules.json (如果存在)
            $rulesJson = Join-Path $SrcDir "Plugins\CleanTools.Plugin.$pluginName\rules.json"
            if (Test-Path $rulesJson) {
                Copy-Item $rulesJson $pluginDir -Force
            }
        }
    }

    # 创建三方插件目录结构
    $officialDir = Join-Path $pluginsDir "Official"
    $communityDir = Join-Path $pluginsDir "Community"
    New-Item -ItemType Directory -Path $officialDir -Force | Out-Null
    New-Item -ItemType Directory -Path $communityDir -Force | Out-Null

    # 编译并复制三方插件
    $thirdPartyPlugins = @(
        @{ Name = "OfficeClean"; Type = "Official"; DllName = "OfficeCleanPlugin.dll" },
        @{ Name = "WpsClean"; Type = "Official"; DllName = "WpsCleanPlugin.dll" },
        @{ Name = "ExamplePlugin"; Type = "Community"; DllName = "ExamplePlugin.dll" }
    )

    foreach ($tpPlugin in $thirdPartyPlugins) {
        $tpName = $tpPlugin.Name
        $tpType = $tpPlugin.Type
        $tpDllName = $tpPlugin.DllName
        $tpProjectDir = Join-Path $ProjectRoot "plugins\$tpType\$tpName"
        $tpProjectFile = Join-Path $tpProjectDir "$tpName.csproj"

        if (Test-Path $tpProjectFile) {
            # 编译三方插件
            $buildResult = & dotnet build $tpProjectFile -c Release -q 2>&1
            if ($LASTEXITCODE -eq 0) {
                $tpOutputDir = Join-Path $tpProjectDir "bin\Release\net8.0-windows"
                $tpTargetDir = if ($tpType -eq "Official") {
                    Join-Path $officialDir $tpName
                } else {
                    Join-Path $communityDir $tpName
                }
                New-Item -ItemType Directory -Path $tpTargetDir -Force | Out-Null

                # 复制 DLL
                $tpDll = Join-Path $tpOutputDir $tpDllName
                if (Test-Path $tpDll) {
                    Copy-Item $tpDll $tpTargetDir -Force
                }

                # 复制 plugin.json
                $tpPluginJson = Join-Path $tpProjectDir "plugin.json"
                if (Test-Path $tpPluginJson) {
                    Copy-Item $tpPluginJson $tpTargetDir -Force
                }

                Write-Host "    [OK] Built and deployed: $tpName ($tpType)" -ForegroundColor DarkGreen
            } else {
                Write-Host "    [WARN] Failed to build: $tpName" -ForegroundColor DarkYellow
            }
        }
    }

    Write-Host "    [OK] Published to: $outputDir" -ForegroundColor Green
    return $outputDir
}

# 生成 SHA256 校验文件
function New-Checksum {
    param([string]$FilePath)

    $hash = Get-FileHash -Path $FilePath -Algorithm SHA256
    $fileName = Split-Path $FilePath -Leaf
    $checksumFile = "$FilePath.sha256"
    "$($hash.Hash.ToLower())  $fileName" | Set-Content -Path $checksumFile -Encoding ASCII -NoNewline
    return $checksumFile
}

# 创建 ZIP 压缩包
function New-ZipPackage {
    param([string]$SourceDir)

    $zipName = "$(Split-Path $SourceDir -Leaf).zip"
    $zipPath = Join-Path $PublishRoot $zipName

    Write-Host "  Creating: $zipName" -ForegroundColor White

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    [System.IO.Compression.ZipFile]::CreateFromDirectory($SourceDir, $zipPath, [System.IO.Compression.CompressionLevel]::Optimal, $false)

    New-Checksum -FilePath $zipPath | Out-Null
    Write-Host "    [OK] Created: $zipName" -ForegroundColor Green

    return $zipPath
}

# 创建自解压包
function New-SfxPackage {
    param([string]$SourceDir)

    $7zPaths = @(
        "C:\Program Files\7-Zip\7z.exe",
        "C:\Program Files (x86)\7-Zip\7z.exe"
    )

    $7z = $null
    foreach ($path in $7zPaths) {
        if (Test-Path $path) { $7z = $path; break }
    }

    if (-not $7z) {
        Write-Host "  [SKIP] 7-Zip not found, skipping SFX" -ForegroundColor DarkYellow
        return $null
    }

    $baseName = Split-Path $SourceDir -Leaf
    $sfxName = "$baseName.exe"
    $sfxPath = Join-Path $PublishRoot $sfxName
    $tempArchive = Join-Path $PublishRoot "$baseName.7z"

    Write-Host "  Creating SFX: $sfxName" -ForegroundColor White

    & $7z a -t7z -mx=9 -r $tempArchive "$SourceDir\*" 2>&1 | Out-Null

    if ($LASTEXITCODE -eq 0) {
        $sfxModule = Join-Path (Split-Path $7z -Parent) "7z.sfx"
        if (Test-Path $sfxModule) {
            $configContent = @"
;!@Install@!UTF-8!
Title="CleanTools v$Version"
BeginPrompt="Extract CleanTools v$Version?"
RunProgram="CleanTools.UI.exe"
;!@InstallEnd@!
"@
            $configFile = Join-Path $PublishRoot "sfx.txt"
            $configContent | Set-Content -Path $configFile -Encoding UTF8

            # 合并文件
            cmd /c copy /b "$sfxModule" + "$configFile" + "$tempArchive" "$sfxPath" 2>&1 | Out-Null

            Remove-Item $configFile -Force -ErrorAction SilentlyContinue
            Remove-Item $tempArchive -Force -ErrorAction SilentlyContinue

            New-Checksum -FilePath $sfxPath | Out-Null
            Write-Host "    [OK] Created: $sfxName" -ForegroundColor Green
            return $sfxPath
        }
    }

    if (Test-Path $tempArchive) {
        New-Checksum -FilePath $tempArchive | Out-Null
    }
    return $tempArchive
}

# 执行发布
Write-Host "[2/6] Publishing..." -ForegroundColor Yellow
$publishedDirs = @()

foreach ($rid in $Platforms) {
    foreach ($mode in $Modes) {
        $dir = Publish-App -RuntimeId $rid -PublishMode $mode
        if ($dir -and (Test-Path $dir)) {
            $publishedDirs += $dir
        }
    }
}

if ($publishedDirs.Count -eq 0) {
    Write-Host "[ERROR] No successful publishes!" -ForegroundColor Red
    exit 1
}

# 创建压缩包
Write-Host "[3/6] Creating ZIP packages..." -ForegroundColor Yellow
foreach ($dir in $publishedDirs) {
    New-ZipPackage -SourceDir $dir | Out-Null
}

# 创建自解压包
if ($CreateSfx) {
    Write-Host "[4/6] Creating SFX packages..." -ForegroundColor Yellow
    foreach ($dir in $publishedDirs) {
        New-SfxPackage -SourceDir $dir | Out-Null
    }
} else {
    Write-Host "[4/6] Skipping SFX (use -CreateSfx to enable)" -ForegroundColor DarkGray
}

# 清理临时目录
Write-Host "[5/6] Cleaning temp files..." -ForegroundColor Yellow
foreach ($dir in $publishedDirs) {
    Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
}

# 生成发布信息
Write-Host "[6/6] Generating release info..." -ForegroundColor Yellow
$releaseInfo = @"
# CleanTools v$Version

## Files

| File | Description |
|------|-------------|
| *-portable.zip | Portable version (includes .NET runtime) |
| *-netreq.zip | Requires .NET 8 Desktop Runtime |
| *.sha256 | SHA256 checksum |

## .NET Runtime

Download .NET 8 Desktop Runtime:
https://dotnet.microsoft.com/download/dotnet/8.0

## Usage

1. Extract to any folder
2. Run CleanTools.UI.exe
3. Everything service will auto-start
"@

$releaseInfoPath = Join-Path $PublishRoot "README.md"
$releaseInfo | Set-Content -Path $releaseInfoPath -Encoding UTF8

# 完成
Write-Host ""
Write-Host "========================================"
Write-Host "  Publish Complete!" -ForegroundColor Green
Write-Host "========================================"
Write-Host ""
Write-Host "Output: $PublishRoot"
Write-Host ""
Write-Host "Files:"
Get-ChildItem $PublishRoot -File | ForEach-Object {
    $size = "{0:N2} MB" -f ($_.Length / 1MB)
    Write-Host "  $($_.Name) ($size)"
}
Write-Host ""
