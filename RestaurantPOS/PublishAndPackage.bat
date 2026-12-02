@echo off
setlocal
set "ROOT_DIR=%~dp0"
set "APP_DIR=%ROOT_DIR%RestaurantPOS"
set "PROJ_PATH=%APP_DIR%\RestaurantPOS.csproj"
set "PUBLISHED_EXE=%APP_DIR%\bin\Release\net10.0-windows\win-x64\publish\AlSaeedRestaurantPOS.exe"
set "ISS_PATH=%APP_DIR%\Setup.iss"
set "SETUP_OUT=%APP_DIR%\installer_output\SaeedRestaurant_Setup.exe"

cd /d "%APP_DIR%"
if errorlevel 1 goto :dir_error

echo ========================================================================
echo   AlSaeed Restaurant POS - Single-File Publish and Setup Packager
echo ========================================================================

where dotnet >nul 2>nul
if errorlevel 1 goto :no_dotnet

if not exist "%PROJ_PATH%" goto :missing_proj

echo [1/3] Restoring NuGet packages...
dotnet restore "%PROJ_PATH%"
if errorlevel 1 goto :restore_error

echo [2/3] Publishing self-contained single-file EXE (win-x64)...
dotnet publish "%PROJ_PATH%" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true
if errorlevel 1 goto :publish_error

if not exist "%PUBLISHED_EXE%" goto :missing_exe
echo [OK] Published EXE: "%PUBLISHED_EXE%"

echo [3/3] Searching for Inno Setup 6 Compiler (ISCC.exe)...
set "ISCC_EXE="
if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC_EXE=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if "%ISCC_EXE%"=="" if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC_EXE=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if "%ISCC_EXE%"=="" if exist "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe" set "ISCC_EXE=%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
if "%ISCC_EXE%"=="" goto :check_iscc_path
goto :run_iscc

:check_iscc_path
for /f "delims=" %%I in ('where iscc 2^>nul') do if "%ISCC_EXE%"=="" set "ISCC_EXE=%%~I"
if "%ISCC_EXE%"=="" goto :no_iscc

:run_iscc
if not exist "%ISS_PATH%" goto :missing_iss
"%ISCC_EXE%" "%ISS_PATH%"
if errorlevel 1 goto :iscc_error

echo ========================================================================
echo   Publish and packaging completed successfully!
echo   - Standalone EXE: "%PUBLISHED_EXE%"
echo   - Installer:      "%SETUP_OUT%"
echo ========================================================================
pause
endlocal
exit /b 0

:no_iscc
echo [INFO] Inno Setup 6 Compiler was not found on this machine.
echo Standalone EXE is ready at: "%PUBLISHED_EXE%"
echo To build the installer manually, open: "%ISS_PATH%"
pause
endlocal
exit /b 0

:dir_error
echo [ERROR] Could not change to directory: "%APP_DIR%"
pause
endlocal
exit /b 1

:no_dotnet
echo [ERROR] .NET SDK was not found on this machine.
echo Please install .NET 10.0 SDK from Microsoft and try again.
pause
endlocal
exit /b 1

:missing_proj
echo [ERROR] Project file not found: "%PROJ_PATH%"
pause
endlocal
exit /b 1

:restore_error
echo [ERROR] dotnet restore failed.
pause
endlocal
exit /b 1

:publish_error
echo [ERROR] dotnet publish failed.
pause
endlocal
exit /b 1

:missing_exe
echo [ERROR] Expected published EXE was not found: "%PUBLISHED_EXE%"
pause
endlocal
exit /b 1

:missing_iss
echo [ERROR] Setup script not found: "%ISS_PATH%"
pause
endlocal
exit /b 1

:iscc_error
echo [ERROR] Inno Setup compilation failed.
pause
endlocal
exit /b 1
