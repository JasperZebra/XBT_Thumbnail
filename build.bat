@echo off
echo Building XBT Thumbnail Provider for x86 and x64...
echo.

REM Build x64 version
echo Building x64 version...
dotnet build XbtThumbnailProvider.csproj -c Release -p:Platform=x64
if %errorlevel% neq 0 (
    echo x64 build failed!
    pause
    exit /b %errorlevel%
)
echo x64 build complete!
echo.

REM Build x86 version
echo Building x86 version...
dotnet build XbtThumbnailProvider.csproj -c Release -p:Platform=x86
if %errorlevel% neq 0 (
    echo x86 build failed!
    pause
    exit /b %errorlevel%
)
echo x86 build complete!
echo.

echo Both builds completed successfully!
echo.
echo Output files:
echo - x64: bin\Release\net48\x64\XbtThumbnailProvider.dll
echo - x86: bin\Release\net48\x86\XbtThumbnailProvider.dll
echo.
pause
