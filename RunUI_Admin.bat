@echo off
REM Clean, rebuild, and run CleanTools UI
REM This script should be run from Command Prompt (cmd.exe), not PowerShell

setlocal enabledelayedexpansion

cd /d "%~dp0"

echo ========================================
echo CleanTools - Clean, Build and Run
echo ========================================
echo.

REM Step 0: Kill CleanTools processes that might lock the database
echo [0/5] Stopping CleanTools processes...
taskkill /F /IM CleanTools.UI.exe >nul 2>&1
taskkill /F /IM CleanTools.AdminService.exe >nul 2>&1
REM NOTE: Do NOT kill Node.js processes - they include Kiro MCP tools!
timeout /t 1 /nobreak >nul
echo Done
echo.

REM Step 1: Flush WAL to main database using sqlite3 CLI
echo [1/5] Flushing database WAL...
where sqlite3 >nul 2>&1
if %errorlevel% equ 0 (
    sqlite3 "data\FileTypes.db" "PRAGMA wal_checkpoint(TRUNCATE);" >nul 2>&1
    if exist "data\FileTypes.db-wal" (
        del /f "data\FileTypes.db-wal" >nul 2>&1
    )
    if exist "data\FileTypes.db-shm" (
        del /f "data\FileTypes.db-shm" >nul 2>&1
    )
    echo WAL checkpoint completed
) else (
    echo sqlite3 not found, skipping WAL checkpoint
    echo Database may have WAL files that will be merged on next open
)
echo.

REM Step 2: Clean bin directory
echo [2/5] Cleaning bin directory...
if exist ".\src\CleanTools.UI\bin\Debug\net8.0-windows" (
    rmdir /s /q ".\src\CleanTools.UI\bin\Debug\net8.0-windows" 2>nul
    if exist ".\src\CleanTools.UI\bin\Debug\net8.0-windows" (
        echo Warning: Could not fully clean bin directory, some files may be locked
    ) else (
        echo Bin directory cleaned
    )
) else (
    echo Bin directory does not exist, skipping
)
echo.

REM Step 3: Clean build
echo [3/5] Cleaning build artifacts...
dotnet clean .\src\CleanTools.UI\CleanTools.UI.csproj --verbosity quiet --nologo
echo Clean completed
echo.

REM Step 4: Rebuild (includes third-party plugins as dependencies)
echo [4/5] Rebuilding solution (includes third-party plugins)...
dotnet build .\src\CleanTools.UI\CleanTools.UI.csproj --configuration Debug --no-incremental
if errorlevel 1 (
    echo Build failed!
    pause
    exit /b 1
)
echo Build completed
echo.

REM Step 5: Run
echo ========================================
echo [5/5] Starting CleanTools UI...
echo ========================================
echo.

if exist ".\src\CleanTools.UI\bin\Debug\net8.0-windows\CleanTools.UI.exe" (
    ".\src\CleanTools.UI\bin\Debug\net8.0-windows\CleanTools.UI.exe"
    echo.
    echo Exit Code: %ERRORLEVEL%
) else (
    echo Executable not found!
)

echo.
pause
