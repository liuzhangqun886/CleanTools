@echo off
echo Starting CleanTools UI (Release)...
echo.

cd /d "%~dp0"
".\src\CleanTools.UI\bin\Debug\net8.0-windows\CleanTools.UI.exe"

echo.
echo Exit Code: %ERRORLEVEL%
echo.
pause
