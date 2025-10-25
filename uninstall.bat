@echo off
echo XBT Thumbnail Provider - Uninstallation Script
echo ==============================================
echo.

REM Check for admin rights
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: This script must be run as Administrator!
    echo Right-click on uninstall.bat and select "Run as administrator"
    pause
    exit /b 1
)

REM Detect architecture
if "%PROCESSOR_ARCHITECTURE%"=="AMD64" (
    set ARCH=x64
) else if "%PROCESSOR_ARCHITECTURE%"=="x86" (
    set ARCH=x86
) else (
    echo Unsupported architecture: %PROCESSOR_ARCHITECTURE%
    pause
    exit /b 1
)

echo Detected architecture: %ARCH%
echo.

REM Set paths
set DLL_PATH=%~dp0bin\%ARCH%\Release\net48\XbtThumbnailProvider.dll
set REGASM=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe

if "%ARCH%"=="x86" (
    set REGASM=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\RegAsm.exe
)

REM Check if DLL exists
if not exist "%DLL_PATH%" (
    echo WARNING: DLL not found at: %DLL_PATH%
    echo The handler may have already been removed or moved.
    echo.
    set /p CONTINUE="Continue anyway? (Y/N): "
    if /i not "%CONTINUE%"=="Y" exit /b 1
)

echo Uninstalling XBT Thumbnail Provider...
echo.

REM Unregister the DLL
"%REGASM%" /unregister "%DLL_PATH%"
if %errorlevel% neq 0 (
    echo Unregistration failed or handler was not registered.
    echo.
) else (
    echo Unregistration successful!
    echo.
)

echo Restarting Windows Explorer to apply changes...
taskkill /f /im explorer.exe
start explorer.exe

echo.
echo Uninstallation complete!
echo.
echo NOTE: You may want to clear your thumbnail cache:
echo 1. Open Disk Cleanup
echo 2. Check "Thumbnails" and clean
echo.
pause