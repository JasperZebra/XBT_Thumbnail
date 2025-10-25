@echo off
echo XBT Thumbnail Provider - Installation Script
echo ============================================
echo.

REM Check for admin rights
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: This script must be run as Administrator!
    echo Right-click on install.bat and select "Run as administrator"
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
    echo ERROR: DLL not found at: %DLL_PATH%
    echo Please build the project first by running build.bat
    pause
    exit /b 1
)

echo Installing XBT Thumbnail Provider...
echo DLL Path: %DLL_PATH%
echo RegAsm: %REGASM%
echo.

REM Register the DLL
"%REGASM%" /codebase "%DLL_PATH%"
if %errorlevel% neq 0 (
    echo Registration failed!
    pause
    exit /b %errorlevel%
)

echo.
echo Registration successful!
echo.
echo Restarting Windows Explorer to apply changes...
taskkill /f /im explorer.exe
start explorer.exe

echo.
echo Installation complete!
echo XBT files should now show thumbnails in Windows Explorer.
echo.
echo NOTE: You may need to:
echo 1. Clear your thumbnail cache if old icons persist
echo 2. Restart your computer if thumbnails don't appear immediately
echo.
pause