@echo off
echo ============================================
echo XBT Thumbnail Cache Cleaner
echo ============================================
echo.
echo This will clear Windows thumbnail cache to refresh XBT previews.
echo.

REM Check for admin rights
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: This script must be run as Administrator!
    echo.
    echo Right-click on this file and select "Run as administrator"
    echo.
    pause
    exit /b 1
)

echo Stopping Windows Explorer...
taskkill /f /im explorer.exe >nul 2>&1

echo Clearing thumbnail cache...
del /f /s /q /a "%LocalAppData%\Microsoft\Windows\Explorer\thumbcache_*.db" >nul 2>&1

if %errorlevel% equ 0 (
    echo ✅ Thumbnail cache cleared successfully!
) else (
    echo ⚠️ Some cache files may not have been deleted (this is normal)
)

echo.
echo Starting Windows Explorer...
start explorer.exe

echo.
echo ============================================
echo Cache Cleared!
echo ============================================
echo.
echo Your XBT thumbnails should now refresh.
echo Navigate to a folder with .xbt files to see the new thumbnails.
echo.
pause
