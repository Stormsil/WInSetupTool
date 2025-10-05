@echo off
REM ============================================
REM Windows Setup Tool - Bootstrap Script
REM ============================================
REM This script prepares the system and launches the setup tool

echo.
echo ============================================
echo   Windows Setup Tool - Bootstrap
echo ============================================
echo.

REM Check for admin privileges
net session >nul 2>&1
if %errorLevel% neq 0 (
    echo [ERROR] This script requires Administrator privileges.
    echo Please right-click and select "Run as administrator"
    pause
    exit /b 1
)

echo [INFO] Running with Administrator privileges...
echo.

REM Set base directory
set BASE_DIR=%~dp0
cd /d "%BASE_DIR%"

echo [INFO] Base directory: %BASE_DIR%
echo.

REM ============================================
REM Step 1: Install .NET 8 SDK if not present
REM ============================================
echo [STEP 1/4] Checking .NET 8 SDK...

dotnet --version >nul 2>&1
if %errorLevel% neq 0 (
    echo [INFO] .NET SDK not found. Installing...

    if exist "%BASE_DIR%Installers\dotnet-sdk-8.0-win-x64.exe" (
        echo [INFO] Installing .NET 8 SDK from local installer...
        start /wait "" "%BASE_DIR%Installers\dotnet-sdk-8.0-win-x64.exe" /install /quiet /norestart

        if %errorLevel% equ 0 (
            echo [SUCCESS] .NET 8 SDK installed successfully
        ) else (
            echo [ERROR] Failed to install .NET 8 SDK
            pause
            exit /b 1
        )
    ) else (
        echo [ERROR] .NET SDK installer not found at: %BASE_DIR%Installers\dotnet-sdk-8.0-win-x64.exe
        echo [INFO] Please download it from: https://dotnet.microsoft.com/download/dotnet/8.0
        pause
        exit /b 1
    )
) else (
    for /f "tokens=*" %%i in ('dotnet --version') do set DOTNET_VERSION=%%i
    echo [SUCCESS] .NET SDK is already installed (version: %DOTNET_VERSION%)
)
echo.

REM ============================================
REM Step 2: Check if application is built
REM ============================================
echo [STEP 2/4] Checking application build...

if exist "%BASE_DIR%bin\Release\net8.0-windows\WInSetupTool.exe" (
    echo [SUCCESS] Application is already built
    set APP_PATH=%BASE_DIR%bin\Release\net8.0-windows\WInSetupTool.exe
) else if exist "%BASE_DIR%bin\Debug\net8.0-windows\WInSetupTool.exe" (
    echo [SUCCESS] Application is already built (Debug)
    set APP_PATH=%BASE_DIR%bin\Debug\net8.0-windows\WInSetupTool.exe
) else (
    echo [INFO] Application not built. Building now...

    if exist "%BASE_DIR%WInSetupTool.csproj" (
        dotnet build "%BASE_DIR%WInSetupTool.csproj" -c Release

        if %errorLevel% equ 0 (
            echo [SUCCESS] Application built successfully
            set APP_PATH=%BASE_DIR%bin\Release\net8.0-windows\WInSetupTool.exe
        ) else (
            echo [ERROR] Failed to build application
            pause
            exit /b 1
        )
    ) else (
        echo [ERROR] Project file not found: %BASE_DIR%WInSetupTool.csproj
        pause
        exit /b 1
    )
)
echo.

REM ============================================
REM Step 3: Copy config to output directory
REM ============================================
echo [STEP 3/4] Checking configuration...

if exist "%BASE_DIR%Config\config.json" (
    echo [INFO] Copying config.json to output directory...
    copy /Y "%BASE_DIR%Config\config.json" "%BASE_DIR%bin\Release\net8.0-windows\config.json" >nul 2>&1
    if exist "%BASE_DIR%bin\Debug\net8.0-windows\" (
        copy /Y "%BASE_DIR%Config\config.json" "%BASE_DIR%bin\Debug\net8.0-windows\config.json" >nul 2>&1
    )
    echo [SUCCESS] Configuration file copied
) else (
    echo [WARNING] config.json not found in Config directory
)
echo.

REM ============================================
REM Step 4: Launch the application
REM ============================================
echo [STEP 4/4] Launching Windows Setup Tool...
echo.
echo ============================================
echo.

if exist "%APP_PATH%" (
    start "" "%APP_PATH%"
    echo [SUCCESS] Application launched successfully
    echo.
    echo The Windows Setup Tool is now running.
    echo You can close this window.
    timeout /t 3 >nul
) else (
    echo [ERROR] Application not found at: %APP_PATH%
    pause
    exit /b 1
)

exit /b 0
